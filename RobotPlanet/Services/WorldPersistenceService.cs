using RobotPlanet.Core.Storage;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace RobotPlanet.Core.Services
{
    /// <summary>
    /// Vol.5: rakendusteenus (Application Service).
    /// Korraldab salvestamise ja laadimise sammud:
    ///   salvestamine: domeen → DTO → valitud IWorldStorage;
    ///   laadimine:    IWorldStorage → DTO → kontrollitud uus RobotWorld.
    /// Ta ei tea, kas taga on JSON, XML, ADO.NET või EF Core (DIP),
    /// ja ei tea midagi WPF-ist ega dialoogiakendest (SRP).
    /// </summary>
    public class WorldPersistenceService
    {
        public async Task<WorldSaveResult> SaveAsync(
            RobotWorld world,
            IWorldStorage storage,
            string path,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(world);
            ArgumentNullException.ThrowIfNull(storage);

            WorldDto dto = WorldMapper.ToDto(world);

            await storage.SaveAsync(dto, path, token);

            return new WorldSaveResult(dto.Robots.Count, dto.Groups.Count);
        }

        /// <summary>
        /// Uus maailm luuakse ja kontrollitakse täielikult enne tagastamist.
        /// Vea korral visatakse erind ja kutsuja senine maailm jääb alles.
        /// </summary>
        public async Task<RobotWorld> LoadAsync(
            IWorldStorage storage,
            string path,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(storage);

            WorldDto dto = await storage.LoadAsync(path, token);

            return WorldMapper.FromDto(dto);
        }
    }

    public record WorldSaveResult(int RobotCount, int GroupCount);
}
