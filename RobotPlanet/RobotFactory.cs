using System;
using System.Collections.Generic;

namespace RobotPlanet.Core
{
    /// <summary>
    /// Loob roboti tüübi nime põhjal õige alamklassi objekti.
    /// Kasutatakse nii uue roboti lisamisel kui ka salvestusest taastamisel.
    /// </summary>
    public static class RobotFactory
    {
        public static IReadOnlyList<string> KnownTypes { get; } = new[]
        {
            nameof(CleanerBot),
            nameof(ExplorerBot),
            nameof(RepairBot),
            nameof(GuardBot),
            nameof(MedicBot),
            nameof(MinerBot),
            nameof(ChefBot)
        };

        public static bool IsKnownType(string? typeName)
        {
            return typeName != null &&
                   ((IList<string>)KnownTypes).Contains(typeName);
        }

        public static Robot Create(
            string typeName,
            Guid id,
            string name,
            int energy,
            RobotGroup group)
        {
            return typeName switch
            {
                nameof(CleanerBot) => new CleanerBot(id, name, energy, group),
                nameof(ExplorerBot) => new ExplorerBot(id, name, energy, group),
                nameof(RepairBot) => new RepairBot(id, name, energy, group),
                nameof(GuardBot) => new GuardBot(id, name, energy, group),
                nameof(MedicBot) => new MedicBot(id, name, energy, group),
                nameof(MinerBot) => new MinerBot(id, name, energy, group),
                nameof(ChefBot) => new ChefBot(id, name, energy, group),
                _ => throw new ArgumentException(
                    $"Tundmatu roboti tüüp: {typeName}.")
            };
        }
    }
}
