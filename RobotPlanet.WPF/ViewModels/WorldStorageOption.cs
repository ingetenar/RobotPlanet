using RobotPlanet.Core.Storage;
using System;

namespace RobotPlanet.WPF.ViewModels
{
    /// <summary>
    /// Üks DI-s registreeritud salvestusviis (JSON, XML või LocalDB).
    /// </summary>
    public class WorldStorageOption
    {
        public WorldStorageOption(
            string name,
            IWorldStorage storage,
            string? fileFilter = null,
            string? fileExtension = null)
        {
            Name = name;
            Storage = storage ?? throw new ArgumentNullException(nameof(storage));
            FileFilter = fileFilter;
            FileExtension = fileExtension;
        }

        public string Name { get; }

        public IWorldStorage Storage { get; }

        public string? FileFilter { get; }

        public string? FileExtension { get; }

        public bool RequiresFile => FileFilter != null;

        public string DisplayName => $"{Name} ({Storage.GetType().Name})";

        public override string ToString()
        {
            return DisplayName;
        }
    }
}
