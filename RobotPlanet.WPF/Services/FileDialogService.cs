using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;

namespace RobotPlanet.WPF.Services
{
    public class FileDialogService : IFileDialogService
    {
        private static string GetSaveDirectory()
        {
            string directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "RobotPlanet");

            Directory.CreateDirectory(directory);
            return directory;
        }

        public string? ShowSaveFileDialog(
            string filter,
            string defaultExtension,
            string defaultFileName)
        {
            SaveFileDialog dialog = new()
            {
                Title = "Salvesta maailm",
                Filter = filter,
                DefaultExt = defaultExtension,
                AddExtension = true,
                OverwritePrompt = true,
                FileName = defaultFileName,
                InitialDirectory = GetSaveDirectory()
            };

            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        public string? ShowOpenFileDialog(string filter)
        {
            OpenFileDialog dialog = new()
            {
                Title = "Laadi maailm",
                // "Kõik failid" võimaldab demonstreerida sobimatu faili viga.
                Filter = filter + "|Kõik failid (*.*)|*.*",
                CheckFileExists = true,
                InitialDirectory = GetSaveDirectory()
            };

            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        public void ShowError(string title, string message)
        {
            MessageBox.Show(
                message,
                title,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
