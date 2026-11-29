using System;

namespace RobotPlanet.Core.Storage
{
    /// <summary>
    /// Ühe roboti salvestatavad andmed: ID, tüüp, nimi,
    /// muutuv olek (energia) ja rühmakuuluvus (GroupId).
    /// </summary>
    public class RobotDto
    {
        public Guid Id { get; set; }

        public string Type { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public int Energy { get; set; }

        public Guid GroupId { get; set; }
    }
}
