using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RobotPlanet.Core.Storage;
using RobotPlanet.WPF.Services;
using RobotPlanet.WPF.ViewModels;
using System;
using System.Linq;
using System.Windows;

namespace RobotPlanet.WPF
{
    public partial class App : Application
    {
        private ServiceProvider? serviceProvider;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            IConfiguration configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .Build();

            ServiceCollection services = new();
            ConfigureServices(services, configuration);

            serviceProvider = services.BuildServiceProvider();

            MainWindow window =
                serviceProvider.GetRequiredService<MainWindow>();

            window.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            serviceProvider?.Dispose();
            base.OnExit(e);
        }

        private static void ConfigureServices(
            IServiceCollection services,
            IConfiguration configuration)
        {
            string connectionString =
                configuration.GetConnectionString("RobotPlanetDb")
                ?? throw new InvalidOperationException(
                    "appsettings.json failis puudub ühendusstring RobotPlanetDb.");

            // Kõik salvestusteostused järgivad sama IWorldStorage lepingut.
            services.AddSingleton<JsonWorldStorage>();
            services.AddSingleton<XmlWorldStorage>();
            services.AddSingleton(_ => new SqlWorldStorage(connectionString));

            services.AddSingleton(provider => new WorldStorageOption(
                "JSON",
                provider.GetRequiredService<JsonWorldStorage>(),
                "JSON-fail (*.json)|*.json",
                ".json"));

            services.AddSingleton(provider => new WorldStorageOption(
                "XML",
                provider.GetRequiredService<XmlWorldStorage>(),
                "XML-fail (*.xml)|*.xml",
                ".xml"));

            services.AddSingleton(provider => new WorldStorageOption(
                "LocalDB",
                provider.GetRequiredService<SqlWorldStorage>()));

            // Vaikimisi teostus valitakse käivitamisel appsettings.json failist
            // (Storage:Default = JSON | XML | LocalDB).
            string defaultStorageName =
                configuration["Storage:Default"] ?? "JSON";

            services.AddSingleton<IWorldStorage>(provider =>
            {
                WorldStorageOption? option = provider
                    .GetServices<WorldStorageOption>()
                    .FirstOrDefault(candidate => string.Equals(
                        candidate.Name,
                        defaultStorageName,
                        StringComparison.OrdinalIgnoreCase));

                return option?.Storage
                    ?? throw new InvalidOperationException(
                        $"Tundmatu salvestusviis: {defaultStorageName}.");
            });

            services.AddSingleton<IFileDialogService, FileDialogService>();
            services.AddSingleton<MainViewModel>();
            services.AddSingleton<MainWindow>();
        }
    }
}
