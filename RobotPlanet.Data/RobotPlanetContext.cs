using Microsoft.EntityFrameworkCore;
using RobotPlanet.Core;
using RobotPlanet.Data.Entities;

namespace RobotPlanet.Data
{
    /// <summary>
    /// EF Core'i kontekst. Kaardistus on Fluent API abil OnModelCreating sees,
    /// et salvestusmudeli klassid jääksid lihtsaks.
    /// </summary>
    public class RobotPlanetContext : DbContext
    {
        public RobotPlanetContext(DbContextOptions<RobotPlanetContext> options)
            : base(options)
        {
        }

        public DbSet<WorldInfoRecord> WorldInfo => Set<WorldInfoRecord>();

        public DbSet<GroupRecord> Groups => Set<GroupRecord>();

        public DbSet<RobotRecord> Robots => Set<RobotRecord>();

        protected override void OnModelCreating(ModelBuilder model)
        {
            // ---------- WorldInfo: üks rida + rowversion ----------
            var info = model.Entity<WorldInfoRecord>();
            info.ToTable("WorldInfo", table => table.HasCheckConstraint(
                "CK_WorldInfo_SingleRow", "[Id] = 1"));
            info.HasKey(x => x.Id);
            info.Property(x => x.Id).ValueGeneratedNever();
            info.Property(x => x.RowVersion).IsRowVersion();

            // ---------- Groups ----------
            var group = model.Entity<GroupRecord>();
            group.ToTable("Groups");
            group.HasKey(x => x.Id);
            group.Property(x => x.Id).ValueGeneratedNever();
            group.Property(x => x.Name).HasMaxLength(200).IsRequired();
            group.HasIndex(x => x.Name).IsUnique();

            // ---------- Robots: TPH (Table Per Hierarchy) ----------
            var robot = model.Entity<RobotRecord>();
            robot.ToTable("Robots", table => table.HasCheckConstraint(
                "CK_Robots_Energy", "[Energy] BETWEEN 0 AND 100"));
            robot.HasKey(x => x.Id);
            robot.Property(x => x.Id).ValueGeneratedNever();
            robot.Property(x => x.Name).HasMaxLength(200).IsRequired();

            // Alamtüübid tuleb mudelisse kaasata.
            model.Entity<CleanerBotRecord>();
            model.Entity<ExplorerBotRecord>();
            model.Entity<RepairBotRecord>();
            model.Entity<GuardBotRecord>();
            model.Entity<MedicBotRecord>();
            model.Entity<MinerBotRecord>();
            model.Entity<ChefBotRecord>();

            // Discriminator: veerg RobotType, väärtus = domeeniklassi nimi.
            robot.HasDiscriminator<string>("RobotType")
                .HasValue<CleanerBotRecord>(nameof(CleanerBot))
                .HasValue<ExplorerBotRecord>(nameof(ExplorerBot))
                .HasValue<RepairBotRecord>(nameof(RepairBot))
                .HasValue<GuardBotRecord>(nameof(GuardBot))
                .HasValue<MedicBotRecord>(nameof(MedicBot))
                .HasValue<MinerBotRecord>(nameof(MinerBot))
                .HasValue<ChefBotRecord>(nameof(ChefBot));

            robot.Property<string>("RobotType").HasMaxLength(50);

            // ---------- Seos: üks rühm – palju roboteid ----------
            // Restrict: rühma ei saa kustutada, kui sellele viitavad robotid.
            model.Entity<GroupRecord>()
                .HasMany(g => g.Robots)
                .WithOne(r => r.Group)
                .HasForeignKey(r => r.GroupId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
