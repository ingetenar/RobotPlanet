using System;

namespace RobotPlanet.Core.Storage
{
    /// <summary>
    /// Salvestamine või laadimine ebaõnnestus (nt andmebaas pole kättesaadav).
    /// Message on kasutajale arusaadav eestikeelne selgitus.
    /// </summary>
    public class WorldStorageException : Exception
    {
        public WorldStorageException(string message)
            : base(message)
        {
        }

        public WorldStorageException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
