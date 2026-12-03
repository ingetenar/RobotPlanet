using System;

namespace RobotPlanet.Core.Storage
{
    /// <summary>
    /// Salvestatud maailm on vigane või ei sobi sellele rakendusele.
    /// Message on kasutajale arusaadav eestikeelne selgitus.
    /// </summary>
    public class WorldDataException : WorldStorageException
    {
        public WorldDataException(string message)
            : base(message)
        {
        }

        public WorldDataException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
