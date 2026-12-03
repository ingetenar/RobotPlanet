using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace RobotPlanet.Core.Storage
{
    internal static class FileStorageHelper
    {
        /// <summary>
        /// Kirjutab sisu kõigepealt ajutisse faili ja asendab siis sihtfaili.
        /// Nii ei jää katkenud salvestamise korral poolikut faili.
        /// </summary>
        public static async Task WriteAtomicallyAsync(
            string path,
            byte[] content,
            CancellationToken token)
        {
            ValidatePath(path);

            string fullPath = Path.GetFullPath(path);
            string? directory = Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = fullPath + ".tmp";

            await File.WriteAllBytesAsync(tempPath, content, token);
            File.Move(tempPath, fullPath, overwrite: true);
        }

        public static async Task<byte[]> ReadAsync(
            string path,
            CancellationToken token)
        {
            ValidatePath(path);

            if (!File.Exists(path))
            {
                throw new WorldDataException($"Faili ei leitud: {path}");
            }

            byte[] content = await File.ReadAllBytesAsync(path, token);

            if (content.Length == 0)
            {
                throw new WorldDataException("Fail on tühi.");
            }

            return content;
        }

        private static void ValidatePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("Failitee ei tohi olla tühi.");
            }
        }
    }
}
