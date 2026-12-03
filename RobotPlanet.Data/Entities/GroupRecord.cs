namespace RobotPlanet.Data.Entities
{
    /// <summary>
    /// Rühma rida tabelis Groups (põhikirje ehk principal).
    /// </summary>
    public class GroupRecord
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = "";

        // Navigeerimiskogum: rühma robotid (sõltuvad kirjed).
        public List<RobotRecord> Robots { get; set; } = [];
    }
}
