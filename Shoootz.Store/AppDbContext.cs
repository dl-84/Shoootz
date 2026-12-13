using Microsoft.EntityFrameworkCore;
using Shoootz.Store.Entities;
using Shoootz.Store.Types;

namespace Shoootz.Store;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ClubEntity> Clubs { get; set; }

    public DbSet<CompetitionEntity> Competitions { get; set; }

    public DbSet<ShooterEntity> Shooters { get; set; }

    public DbSet<ShotChecksumEntity> ShotChecksums { get; set; }

    public DbSet<ShotEntity> Shots { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ClubEntity>(entity =>
        {
            entity.HasKey(club => club.Id);
            entity.HasIndex(club => club.Name).IsUnique();
            entity
                .HasMany(club => club.Shooters)
                .WithOne(shooter => shooter.Club)
                .HasForeignKey(shooter => shooter.ClubId);
        });

        modelBuilder.Entity<ShooterEntity>(entity =>
        {
            entity.HasKey(shooter => shooter.Id);
            entity
                .HasIndex(shooter => new
                {
                    shooter.Firstname,
                    shooter.Lastname,
                    shooter.Birthyear,
                })
                .IsUnique();
            entity
                .HasMany(shooter => shooter.Shots)
                .WithOne(shot => shot.Shooter)
                .HasForeignKey(shot => shot.ShooterId);
        });

        modelBuilder.Entity<CompetitionEntity>(entity =>
        {
            entity.HasKey(competition => competition.Id);
            entity.HasIndex(competition => new { competition.Competition, competition.Discipline }).IsUnique();
            entity
                .HasMany(competition => competition.Shots)
                .WithOne(shot => shot.Competition)
                .HasForeignKey(shot => shot.CompetitionId);
        });

        modelBuilder.Entity<ShotEntity>(entity =>
        {
            entity.HasKey(shot => shot.Id);
            entity.Property(shot => shot.Source).HasDefaultValue(ShotSourceType.Receiver).ValueGeneratedNever();

            // Shots carry local time like in SQLite; Npgsql only accepts UTC for "timestamp with time zone".
            if (Database.IsNpgsql())
            {
                entity.Property(shot => shot.ShotDateTime).HasColumnType("timestamp without time zone");
            }
        });

        modelBuilder.Entity<ShotChecksumEntity>(entity =>
        {
            entity.HasKey(checksum => checksum.ShotId);
            entity.Property(checksum => checksum.ShotId).ValueGeneratedNever();
        });
    }
}
