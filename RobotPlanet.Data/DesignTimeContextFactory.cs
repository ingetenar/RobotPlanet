using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RobotPlanet.Data
{
    /// <summary>
    /// Design-time factory: dotnet-ef tööriist loob selle abil konteksti
    /// migratsioonide jaoks ilma WPF-akent käivitamata.
    /// Runtime'is kasutab rakendus IDbContextFactory&lt;RobotPlanetContext&gt;-i
    /// (registreeritud App.xaml.cs failis).
    /// </summary>
    public class DesignTimeContextFactory
        : IDesignTimeDbContextFactory<RobotPlanetContext>
    {
        // Sama väärtus nagu appsettings.json → ConnectionStrings:RobotPlanetEfDb.
        public const string DefaultConnectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=RobotPlanetEfDb;" +
            "Trusted_Connection=True;TrustServerCertificate=True";

        public RobotPlanetContext CreateDbContext(string[] args)
        {
            var options = new DbContextOptionsBuilder<RobotPlanetContext>()
                .UseSqlServer(DefaultConnectionString)
                .Options;

            return new RobotPlanetContext(options);
        }
    }
}
