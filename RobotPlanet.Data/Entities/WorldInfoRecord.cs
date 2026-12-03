namespace RobotPlanet.Data.Entities
{
    /// <summary>
    /// Maailma üldandmed. Tabelis on alati üks rida (Id = 1).
    /// RowVersion on SQL Serveri rowversion: optimistliku samaaegsuse kontroll.
    /// </summary>
    public class WorldInfoRecord
    {
        public const int SingleRowId = 1;

        public int Id { get; set; } = SingleRowId;

        public int Version { get; set; }

        public DateTime SavedAtUtc { get; set; }

        public byte[] RowVersion { get; set; } = [];
    }
}
