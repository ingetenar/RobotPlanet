using System;
using System.Collections.Generic;
using System.Linq;

namespace RobotPlanet.Core
{
    /// <summary>
    /// Kogu robotiplaneedi domeenimudel: iga robotitüübi oma
    /// Repository&lt;T&gt; hoidla ja robotite rühmad.
    /// Salvestamisel ja laadimisel vahetatakse välja terve RobotWorld objekt.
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
