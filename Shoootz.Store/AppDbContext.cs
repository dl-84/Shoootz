using Microsoft.EntityFrameworkCore;
using Shoootz.Store.Entities;
using Shoootz.Store.Types;

namespace Shoootz.Store;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<ClubEntity> Clubs { get; set; }

    public DbSet<ShooterEntity> Shooters { get; set; }

    public DbSet<ShotChecksumEntity> ShotChecksums { get; set; }

    public DbSet<ShotEntity> Shots { get; set; }

    public DbSet<ShotInfoEntity> ShotInfos { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ClubEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Name).IsUnique();
            entity.HasMany(e => e.Shooters).WithOne(e => e.Club).HasForeignKey(e => e.ClubId);
        });

        modelBuilder.Entity<ShooterEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasMany(e => e.Shots).WithOne(e => e.Shooter).HasForeignKey(e => e.ShooterId);
        });

        modelBuilder.Entity<ShotInfoEntity>(entity =>
        {
            entity.HasKey(e => e.MenuId);
            entity.HasMany(e => e.Shots).WithOne(e => e.ShotInfo).HasForeignKey(e => e.ShotInfoMenuId);
        });

        modelBuilder.Entity<ShotEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Source).HasDefaultValue(ShotSourceType.Receiver).ValueGeneratedNever();

            // Shots carry local time like in SQLite; Npgsql only accepts UTC for "timestamp with time zone".
            if (Database.IsNpgsql())
            {
                entity.Property(e => e.ShotDateTime).HasColumnType("timestamp without time zone");
            }
        });

        modelBuilder.Entity<ShotChecksumEntity>(entity =>
        {
            entity.HasKey(e => e.ShotId);
            entity.Property(e => e.ShotId).ValueGeneratedNever();
        });
    }
}
