using System;

namespace RobotPlanet.Core
{
    /// <summary>
    /// Robotite rühm (meeskond). Robot kuulub alati täpselt ühte rühma.
    /// Rühma identiteet on Id, nimi on kasutajale kuvamiseks.
    /// </summary>
    public sealed class RobotGroup
    {
        public static readonly Guid UnassignedId =
            Guid.Parse("00000000-0000-0000-0000-000000000001");

        public static RobotGroup CreateUnassigned()
        {
            return new RobotGroup(UnassignedId, "Määramata");
        }

        public RobotGroup(string name)
            : this(Guid.NewGuid(), name)
        {
        }

        public RobotGroup(Guid id, string name)
        {
            if (id == Guid.Empty)
            {
                throw new ArgumentException("Rühma ID ei tohi olla tühi.");
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Rühma nimi ei tohi olla tühi.");
            }

            Id = id;
            Name = name.Trim();
        }

        public Guid Id { get; }

        public string Name { get; }

        public override string ToString()
        {
            return Name;
        }
    }
}
