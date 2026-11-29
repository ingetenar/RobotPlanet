namespace RobotPlanet.WPF.Services
{
    /// <summary>
    /// Failitee valimine ja veateated. ViewModel ei loo ise aknaid,
    /// vaid kasutab seda teenust (DI kaudu).
    /// </summary>
    public interface IFileDialogService
    {
        string? ShowSaveFileDialog(
            string filter,
            string defaultExtension,
            string defaultFileName);

        string? ShowOpenFileDialog(string filter);

        void ShowError(string title, string message);
    }
}
