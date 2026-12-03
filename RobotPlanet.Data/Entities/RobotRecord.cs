using RobotPlanet.Core;

namespace RobotPlanet.Data.Entities
{
    /// <summary>
    /// Roboti salvestusmudel EF Core'i jaoks.
    /// Pärilushierarhia kaardistatakse TPH-strateegiaga: kõik robotid on
    /// ühes tabelis Robots ja veerg RobotType (discriminator) määrab,
    /// millise alamklassi objekt laadimisel luuakse.
    ///
    /// Domeeniklassid (CleanerBot jt) jäävad EF-ist sõltumatuks:
    /// neil on validatsioon konstruktoris, sündmused ja privaatsed setterid.
    /// </summary>
    public abstract class RobotRecord
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = "";

        public int Energy { get; set; }

        // Välisvõti ja navigeerimisomadus.
        public Guid GroupId { get; set; }

        public GroupRecord? Group { get; set; }
    }

    public class CleanerBotRecord : RobotRecord { }

    public class ExplorerBotRecord : RobotRecord { }

    public class RepairBotRecord : RobotRecord { }

    public class GuardBotRecord : RobotRecord { }

    public class MedicBotRecord : RobotRecord { }

    public class MinerBotRecord : RobotRecord { }

    public class ChefBotRecord : RobotRecord { }

    /// <summary>
    /// Seob domeeni tüübinime (RobotDto.Type) ja EF-i alamklassi.
    /// </summary>
    public static class RobotRecordMap
    {
        public static RobotRecord Create(string typeName)
        {
            return typeName switch
            {
                nameof(CleanerBot) => new CleanerBotRecord(),
                nameof(ExplorerBot) => new ExplorerBotRecord(),
                nameof(RepairBot) => new RepairBotRecord(),
                nameof(GuardBot) => new GuardBotRecord(),
                nameof(MedicBot) => new MedicBotRecord(),
                nameof(MinerBot) => new MinerBotRecord(),
                nameof(ChefBot) => new ChefBotRecord(),
                _ => throw new ArgumentException(
                    $"Tundmatu roboti tüüp: {typeName}.")
            };
        }

        public static string TypeNameOf(RobotRecord record)
        {
            return record switch
            {
                CleanerBotRecord => nameof(CleanerBot),
                ExplorerBotRecord => nameof(ExplorerBot),
                RepairBotRecord => nameof(RepairBot),
                GuardBotRecord => nameof(GuardBot),
                MedicBotRecord => nameof(MedicBot),
                MinerBotRecord => nameof(MinerBot),
                ChefBotRecord => nameof(ChefBot),
                _ => throw new ArgumentException(
                    $"Tundmatu salvestustüüp: {record.GetType().Name}.")
            };
        }
    }
}
