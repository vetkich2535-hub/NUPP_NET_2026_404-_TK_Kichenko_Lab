using ComputerClub.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace ComputerClub.Infrastructure;

public class ComputerClubContext : DbContext
{
    public ComputerClubContext(DbContextOptions<ComputerClubContext> options) : base(options) { }

    public DbSet<DeviceModel> Devices => Set<DeviceModel>();
    public DbSet<GamingPcModel> GamingPcs => Set<GamingPcModel>();
    public DbSet<GamingConsoleModel> GamingConsoles => Set<GamingConsoleModel>();
    public DbSet<ClientModel> Clients => Set<ClientModel>();
    public DbSet<ClientProfileModel> ClientProfiles => Set<ClientProfileModel>();
    public DbSet<SessionModel> Sessions => Set<SessionModel>();
    public DbSet<TournamentModel> Tournaments => Set<TournamentModel>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Наслідування: Table-per-Type
        b.Entity<DeviceModel>(e =>
        {
            e.UseTptMappingStrategy();
            e.ToTable("Devices");
            e.HasIndex(x => x.PublicId).IsUnique();
            e.Property(x => x.Name).IsRequired().HasMaxLength(100);
        });
        b.Entity<GamingPcModel>(e =>
        {
            e.ToTable("GamingPcs");
            e.Property(x => x.Processor).IsRequired().HasMaxLength(100);
            e.Property(x => x.VideoCard).IsRequired().HasMaxLength(100);
        });
        b.Entity<GamingConsoleModel>(e =>
        {
            e.ToTable("GamingConsoles");
            e.Property(x => x.Model).IsRequired().HasMaxLength(100);
        });

        b.Entity<ClientModel>(e =>
        {
            e.ToTable("Clients");
            e.HasIndex(x => x.PublicId).IsUnique();
            e.Property(x => x.Nickname).IsRequired().HasMaxLength(50);
            e.Property(x => x.Phone).HasMaxLength(20);

            // один-до-одного: Client - ClientProfile
            e.HasOne(x => x.Profile)
             .WithOne(p => p.Client)
             .HasForeignKey<ClientProfileModel>(p => p.ClientId)
             .OnDelete(DeleteBehavior.Cascade);

            // багато-до-багатьох: Client - Tournament (таблиця ClientTournament)
            e.HasMany(x => x.Tournaments)
             .WithMany(t => t.Clients)
             .UsingEntity(j => j.ToTable("ClientTournament"));
        });

        b.Entity<ClientProfileModel>(e =>
        {
            e.ToTable("ClientProfiles");
            e.HasIndex(x => x.PublicId).IsUnique();
            e.Property(x => x.Email).IsRequired().HasMaxLength(100);
        });

        // один-до-багатьох: Client -> Sessions, Device -> Sessions
        b.Entity<SessionModel>(e =>
        {
            e.ToTable("Sessions");
            e.HasIndex(x => x.PublicId).IsUnique();
            e.HasOne(x => x.Client).WithMany(c => c.Sessions)
             .HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Device).WithMany(d => d.Sessions)
             .HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<TournamentModel>(e =>
        {
            e.ToTable("Tournaments");
            e.HasIndex(x => x.PublicId).IsUnique();
            e.Property(x => x.Title).IsRequired().HasMaxLength(100);
        });
    }
}
