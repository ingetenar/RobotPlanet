using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace RobotPlanet.Core.Storage
{
    /// <summary>
    /// Kogu maailma salvestatav olek. Sisaldab ainult andmeid:
    /// mitte aknaid, käske ega sündmuste tellimusi.
    /// </summary>
    [XmlRoot("RobotWorld")]
    public class WorldDto
    {
        public const int CurrentVersion = 1;

        public int Version { get; set; } = CurrentVersion;

        public DateTime SavedAtUtc { get; set; }

        [XmlArray("Groups")]
        [XmlArrayItem("Group")]
        public List<GroupDto> Groups { get; set; } = new();

        [XmlArray("Robots")]
        [XmlArrayItem("Robot")]
        public List<RobotDto> Robots { get; set; } = new();
    }
}
