using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using RobotPlanet.Core.Storage;
using RobotPlanet.Data.Entities;

namespace RobotPlanet.Data
{
    /// <summary>
    /// Vol.5: EF Core'i teostus samale IWorldStorage lepingule,
    /// mida kasutavad ka JSON-, XML- ja ADO.NET-teostus.
    ///
    /// Iga Save/Load on oma tööühik: uus kontekst factory'st,
    /// päring, muudatused ja SaveChanges, siis kontekst vabastatakse.
    /// Andmebaasis hoitakse üht maailma, seetõttu path-parameetrit ei kasutata.
    /// </summary>
    public class EfWorldStorage : IWorldStorage
    {
        private readonly IDbContextFactory<RobotPlanetContext> factory;

        // Viimati loetud/salvestatud maailma rowversion. Kui keegi teine
        // (nt teine rakenduse aken) salvestab vahepeal, annab järgmine
        // salvestus konflikti, mitte ei kirjuta tema tööd vaikselt üle.
        private byte[]? knownRowVersion;

        public EfWorldStorage(IDbContextFactory<RobotPlanetContext> factory)
        {
            this.factory = factory
                ?? throw new ArgumentNullException(nameof(factory));
        }

        public async Task SaveAsync(
            WorldDto world,
            string path,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(world);

            try
            {
                await using RobotPlanetContext db =
                    await factory.CreateDbContextAsync(token);

                // Rühmad, robotid ja maailma info salvestatakse
                // ühe tervikliku tehinguna.
                await using var transaction =
                    await db.Database.BeginTransactionAsync(token);

                WorldInfoRecord info = await UpdateWorldInfoAsync(db, world, token);
                await SyncGroupsAsync(db, world.Groups, token);
                await SyncRobotsAsync(db, world.Robots, token);

                await db.SaveChangesAsync(token);
                await transaction.CommitAsync(token);

                knownRowVersion = info.RowVersion;
            }
            catch (DbUpdateConcurrencyException exception)
            {
                throw new WorldStorageException(
                    "Andmebaasis olevat maailma muudeti vahepeal mujal " +
                    "(nt teises rakenduse aknas). Laadi maailm uuesti ja " +
                    "tee muudatused siis.",
                    exception);
            }
            catch (DbUpdateException exception)
            {
                throw new WorldStorageException(
                    "EF Core: salvestamine ebaõnnestus: " +
                    (exception.InnerException?.Message ?? exception.Message),
                    exception);
            }
            catch (SqlException exception)
            {
                throw ToStorageException("salvestamine", exception);
            }
        }

        public async Task<WorldDto> LoadAsync(
            string path,
            CancellationToken token = default)
        {
            try
            {
                await using RobotPlanetContext db =
                    await factory.CreateDbContextAsync(token);

                // Ainult lugemine: muudatuste jälgimist pole vaja.
                WorldInfoRecord info = await db.WorldInfo
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        x => x.Id == WorldInfoRecord.SingleRowId,
                        token)
                    ?? throw new WorldDataException(
                        "EF andmebaasis pole veel salvestatud maailma.");

                List<GroupDto> groups = await db.Groups
                    .AsNoTracking()
                    .OrderBy(g => g.Name)
                    .Select(g => new GroupDto { Id = g.Id, Name = g.Name })
                    .ToListAsync(token);

                // TPH: EF loeb RobotType veeru ja loob õige alamklassi
                // (CleanerBotRecord, MinerBotRecord, ...).
                List<RobotRecord> robots = await db.Robots
                    .AsNoTracking()
                    .OrderBy(r => r.Name)
                    .ThenBy(r => r.Id)
                    .ToListAsync(token);

                knownRowVersion = info.RowVersion;

                return new WorldDto
                {
                    Version = info.Version,
                    SavedAtUtc = info.SavedAtUtc,
                    Groups = groups,
                    Robots = robots
                        .Select(r => new RobotDto
                        {
                            Id = r.Id,
                            Type = RobotRecordMap.TypeNameOf(r),
                            Name = r.Name,
                            Energy = r.Energy,
                            GroupId = r.GroupId
                        })
                        .ToList()
                };
            }
            catch (SqlException exception)
            {
                throw ToStorageException("lugemine", exception);
            }
        }

        private async Task<WorldInfoRecord> UpdateWorldInfoAsync(
            RobotPlanetContext db,
            WorldDto world,
            CancellationToken token)
        {
            WorldInfoRecord? info = await db.WorldInfo.SingleOrDefaultAsync(
                x => x.Id == WorldInfoRecord.SingleRowId,
                token);

            if (info is null)
            {
                info = new WorldInfoRecord();
                db.WorldInfo.Add(info);
            }
            else if (knownRowVersion is not null)
            {
                // UPDATE ... WHERE RowVersion = <meie teadaolev versioon>.
                db.Entry(info).Property(x => x.RowVersion).OriginalValue =
                    knownRowVersion;
            }

            info.Version = world.Version;
            info.SavedAtUtc = world.SavedAtUtc;

            return info;
        }

        /// <summary>
        /// ChangeTracker: olemasolevaid ridu muudetakse, uued lisatakse,
        /// puuduvad kustutatakse. EF koostab ise INSERT/UPDATE/DELETE käsud.
        /// </summary>
        private static async Task SyncGroupsAsync(
            RobotPlanetContext db,
            IReadOnlyCollection<GroupDto> groups,
            CancellationToken token)
        {
            Dictionary<Guid, GroupRecord> existing =
                await db.Groups.ToDictionaryAsync(g => g.Id, token);

            foreach (GroupDto dto in groups)
            {
                if (existing.Remove(dto.Id, out GroupRecord? record))
                {
                    record.Name = dto.Name;
                }
                else
                {
                    db.Groups.Add(new GroupRecord { Id = dto.Id, Name = dto.Name });
                }
            }

            // Järele jäänud rühmi maailmas enam pole.
            db.Groups.RemoveRange(existing.Values);
        }

        private static async Task SyncRobotsAsync(
            RobotPlanetContext db,
            IReadOnlyCollection<RobotDto> robots,
            CancellationToken token)
        {
            Dictionary<Guid, RobotRecord> existing =
                await db.Robots.ToDictionaryAsync(r => r.Id, token);

            foreach (RobotDto dto in robots)
            {
                if (existing.Remove(dto.Id, out RobotRecord? record))
                {
                    if (RobotRecordMap.TypeNameOf(record) != dto.Type)
                    {
                        throw new WorldDataException(
                            $"Roboti {dto.Id} tüüp ei saa muutuda " +
                            $"({RobotRecordMap.TypeNameOf(record)} → {dto.Type}).");
                    }

                    // Muutuvad väljad: nimi, energia, rühmakuuluvus.
                    record.Name = dto.Name;
                    record.Energy = dto.Energy;
                    record.GroupId = dto.GroupId;
                }
                else
                {
                    RobotRecord created = RobotRecordMap.Create(dto.Type);
                    created.Id = dto.Id;
                    created.Name = dto.Name;
                    created.Energy = dto.Energy;
                    created.GroupId = dto.GroupId;

                    db.Robots.Add(created);
                }
            }

            db.Robots.RemoveRange(existing.Values);
        }

        private static WorldStorageException ToStorageException(
            string operation,
            SqlException exception)
        {
            // 208 = tabelit pole, 4060 = andmebaasi pole.
            if (exception.Number is 208 or 4060)
            {
                return new WorldStorageException(
                    $"EF Core: {operation} ebaõnnestus, sest andmebaasi skeem " +
                    "puudub või on vana. Rakenda migratsioonid käsuga " +
                    "„dotnet ef database update --project RobotPlanet.Data” " +
                    "(vt README).",
                    exception);
            }

            return new WorldStorageException(
                $"EF Core: {operation} ebaõnnestus: {exception.Message}",
                exception);
        }
    }
}
