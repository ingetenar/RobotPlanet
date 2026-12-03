using System;
using System.Collections.Generic;
using System.Linq;

namespace RobotPlanet.Core
{
    /// <summary>
    /// Kogu robotiplaneedi domeenimudel: iga robotitüübi oma
    /// Repository&lt;T&gt; hoidla ja robotite rühmad.
    /// Salvestamisel ja laadimisel vahetatakse välja terve RobotWorld objekt.
    ///
    /// Vol.5 (DDD): RobotWorld on agregaadi juur (Aggregate Root).
    /// Robotite lisamine, taastamine ja rühma vahetamine käivad ainult
    /// tema meetodite kaudu, seega kehtivad invariandid kõigile kutsujatele:
    ///  - roboti ID on maailmas unikaalne;
    ///  - rühma nimi on unikaalne;
    ///  - rühmas on kõige rohkem nii palju roboteid, kui mahutavus lubab.
    /// </summary>
    public class RobotWorld
    {
        private readonly Repository<CleanerBot> cleanerRepository = new();
        private readonly Repository<ExplorerBot> explorerRepository = new();
        private readonly Repository<RepairBot> repairRepository = new();
        private readonly Repository<GuardBot> guardRepository = new();
        private readonly Repository<MedicBot> medicRepository = new();
        private readonly Repository<MinerBot> minerRepository = new();
        private readonly Repository<ChefBot> chefRepository = new();

        private readonly List<RobotGroup> groups = new();

        public IReadOnlyList<RobotGroup> Groups => groups;

        public static RobotWorld CreateDefault()
        {
            RobotWorld world = new();

            world.AddGroup("Alfa meeskond");
            world.AddGroup("Beeta meeskond");
            world.AddGroup("Gamma meeskond");

            return world;
        }

        public RobotGroup AddGroup(string name)
        {
            return AddGroup(new RobotGroup(name));
        }

        public RobotGroup AddGroup(RobotGroup group)
        {
            ArgumentNullException.ThrowIfNull(group);

            if (groups.Any(existing => existing.Id == group.Id))
            {
                throw new ArgumentException(
                    $"Rühm ID-ga {group.Id} on juba olemas.");
            }

            if (groups.Any(existing => string.Equals(
                    existing.Name,
                    group.Name,
                    StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException(
                    $"Rühm nimega {group.Name} on juba olemas.");
            }

            groups.Add(group);
            return group;
        }

        public RobotGroup? FindGroup(Guid id)
        {
            return groups.FirstOrDefault(group => group.Id == id);
        }

        /// <summary>Lisab uue roboti: teised sama hoidla robotid tervitavad teda.</summary>
        public void Add(Robot robot)
        {
            ArgumentNullException.ThrowIfNull(robot);
            EnsureGroupBelongsToWorld(robot);
            EnsureIdIsUnique(robot);
            EnsureGroupHasRoom(robot.Group);

            switch (robot)
            {
                case CleanerBot bot: cleanerRepository.Add(bot); break;
                case ExplorerBot bot: explorerRepository.Add(bot); break;
                case RepairBot bot: repairRepository.Add(bot); break;
                case GuardBot bot: guardRepository.Add(bot); break;
                case MedicBot bot: medicRepository.Add(bot); break;
                case MinerBot bot: minerRepository.Add(bot); break;
                case ChefBot bot: chefRepository.Add(bot); break;
                default: throw UnknownType(robot);
            }
        }

        /// <summary>Lisab salvestusest taastatud roboti ja tema reaktsioonid.</summary>
        public void Restore(Robot robot)
        {
            ArgumentNullException.ThrowIfNull(robot);
            EnsureGroupBelongsToWorld(robot);
            EnsureIdIsUnique(robot);
            EnsureGroupHasRoom(robot.Group);

            switch (robot)
            {
                case CleanerBot bot: cleanerRepository.Restore(bot); break;
                case ExplorerBot bot: explorerRepository.Restore(bot); break;
                case RepairBot bot: repairRepository.Restore(bot); break;
                case GuardBot bot: guardRepository.Restore(bot); break;
                case MedicBot bot: medicRepository.Restore(bot); break;
                case MinerBot bot: minerRepository.Restore(bot); break;
                case ChefBot bot: chefRepository.Restore(bot); break;
                default: throw UnknownType(robot);
            }
        }

        public void Remove(Robot robot)
        {
            ArgumentNullException.ThrowIfNull(robot);

            switch (robot)
            {
                case CleanerBot bot: cleanerRepository.Remove(bot); break;
                case ExplorerBot bot: explorerRepository.Remove(bot); break;
                case RepairBot bot: repairRepository.Remove(bot); break;
                case GuardBot bot: guardRepository.Remove(bot); break;
                case MedicBot bot: medicRepository.Remove(bot); break;
                case MinerBot bot: minerRepository.Remove(bot); break;
                case ChefBot bot: chefRepository.Remove(bot); break;
                default: throw UnknownType(robot);
            }
        }

        /// <summary>
        /// Vol.5: ainus koht, kus robot saab rühma vahetada.
        /// Kõigepealt kontrollid, alles siis muudatus (vt loeng 07, AddVehicle).
        /// </summary>
        public string MoveRobotToGroup(Robot robot, RobotGroup targetGroup)
        {
            ArgumentNullException.ThrowIfNull(robot);
            ArgumentNullException.ThrowIfNull(targetGroup);

            if (!GetAll().Any(existing => ReferenceEquals(existing, robot)))
            {
                throw new InvalidOperationException(
                    $"Robot {robot.Name} ei kuulu sellesse maailma.");
            }

            RobotGroup group = FindGroup(targetGroup.Id)
                ?? throw new InvalidOperationException(
                    $"Rühma {targetGroup.Name} selles maailmas pole.");

            if (group.Id == robot.Group.Id)
            {
                return $"{robot.Name} on juba rühmas {group.Name}.";
            }

            EnsureGroupHasRoom(group);

            return robot.ChangeGroup(group);
        }

        public int CountRobotsInGroup(Guid groupId)
        {
            return GetAll().Count(robot => robot.Group.Id == groupId);
        }

        public string TriggerCrazyAction(Robot robot)
        {
            ArgumentNullException.ThrowIfNull(robot);

            return robot switch
            {
                CleanerBot bot => cleanerRepository.TriggerCrazyAction(bot),
                ExplorerBot bot => explorerRepository.TriggerCrazyAction(bot),
                RepairBot bot => repairRepository.TriggerCrazyAction(bot),
                GuardBot bot => guardRepository.TriggerCrazyAction(bot),
                MedicBot bot => medicRepository.TriggerCrazyAction(bot),
                MinerBot bot => minerRepository.TriggerCrazyAction(bot),
                ChefBot bot => chefRepository.TriggerCrazyAction(bot),
                _ => throw UnknownType(robot)
            };
        }

        public IEnumerable<Robot> GetByType(string typeName)
        {
            return typeName switch
            {
                nameof(CleanerBot) => cleanerRepository.GetAll(),
                nameof(ExplorerBot) => explorerRepository.GetAll(),
                nameof(RepairBot) => repairRepository.GetAll(),
                nameof(GuardBot) => guardRepository.GetAll(),
                nameof(MedicBot) => medicRepository.GetAll(),
                nameof(MinerBot) => minerRepository.GetAll(),
                nameof(ChefBot) => chefRepository.GetAll(),
                _ => Enumerable.Empty<Robot>()
            };
        }

        public IEnumerable<Robot> GetAll()
        {
            return cleanerRepository.GetAll().Cast<Robot>()
                .Concat(explorerRepository.GetAll())
                .Concat(repairRepository.GetAll())
                .Concat(guardRepository.GetAll())
                .Concat(medicRepository.GetAll())
                .Concat(minerRepository.GetAll())
                .Concat(chefRepository.GetAll());
        }

        private void EnsureGroupBelongsToWorld(Robot robot)
        {
            if (FindGroup(robot.Group.Id) == null)
            {
                AddGroup(robot.Group);
            }
        }

        private void EnsureGroupHasRoom(RobotGroup group)
        {
            if (group.Capacity is int capacity &&
                CountRobotsInGroup(group.Id) >= capacity)
            {
                throw new InvalidOperationException(
                    $"Rühm {group.Name} on täis ({capacity} robotit).");
            }
        }

        private void EnsureIdIsUnique(Robot robot)
        {
            if (GetAll().Any(existing =>
                    existing.Id == robot.Id &&
                    !ReferenceEquals(existing, robot)))
            {
                throw new ArgumentException(
                    $"Robot ID-ga {robot.Id} on juba olemas.");
            }
        }

        private static InvalidOperationException UnknownType(Robot robot)
        {
            return new InvalidOperationException(
                $"Robotitüübil {robot.GetType().Name} pole hoidlat.");
        }
    }
}
