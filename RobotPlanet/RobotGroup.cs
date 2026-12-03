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

        /// <summary>Vol.5: tavalisse rühma mahub kuni 5 robotit.</summary>
        public const int DefaultCapacity = 5;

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

        public bool IsUnassigned => Id == UnassignedId;

        /// <summary>
        /// Rühma mahutavus. Rühmal „Määramata” piirangut pole (null),
        /// sest sinna jäävad kõik veel jaotamata robotid.
        /// </summary>
        public int? Capacity => IsUnassigned ? null : DefaultCapacity;

        public override string ToString()
        {
            return Name;
        }
    }
}
