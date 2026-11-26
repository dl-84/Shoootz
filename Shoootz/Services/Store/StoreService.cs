using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Result;
using Result.Types;
using SettingsStore;
using Shoootz.Common.Resources.Lang;
using Shoootz.Common.Services.Localization;
using Shoootz.Models.Club;
using Shoootz.Models.Database;
using Shoootz.Models.Error;
using Shoootz.Models.Settings;
using Shoootz.Models.Settings.Database;
using Shoootz.Models.Shooter;
using Shoootz.Models.Shot;
using Shoootz.Services.ShotIntegrity;
using Shoootz.Store;
using Shoootz.Store.Entities;
using Shoootz.Store.Types;

namespace Shoootz.Services.Store;

internal class StoreService(
    IDbContextFactory<AppDbContext> contextFactory,
    ISettingsStore<SettingsModel> settings,
    IShotChecksumService shotChecksumService
) : IStoreService
{
    public event EventHandler? ConnectionChanged;

    public string DbVersion { get; private set; } = "N/A";

    public bool IsConnected { get; private set; } = true;

    public async Task<Result<bool, StoreReadErrorModel>> ClubHasShootersAsync(int id)
    {
        try
        {
            await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
            {
                bool hasShooters = await context
                    .Shooters.AnyAsync(shooter => shooter.ClubId == id)
                    .ConfigureAwait(false);

                return hasShooters;
            }
        }
        catch (Exception exception)
        {
            return new Error<StoreReadErrorModel>(new StoreReadErrorModel(GetFullMessage(exception)));
        }
    }

    public void Connect()
    {
        IsConnected = true;
        ConnectionChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Disconnect()
    {
        IsConnected = false;
        ConnectionChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task<Result<Unit, StoreSaveErrorModel>> DeleteClubAsync(int id)
    {
        try
        {
            await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
            {
                ClubEntity? entity = await context.Clubs.FindAsync(id).ConfigureAwait(false);

                if (entity is not null)
                {
                    context.Clubs.Remove(entity);
                    await context.SaveChangesAsync().ConfigureAwait(false);
                }

                return Unit.Value;
            }
        }
        catch (Exception exception)
        {
            return new Error<StoreSaveErrorModel>(new StoreSaveErrorModel(GetFullMessage(exception)));
        }
    }

    public async Task<Result<Unit, StoreSaveErrorModel>> DeleteDatabaseAsync()
    {
        try
        {
            await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
            {
                bool deleted = await context.Database.EnsureDeletedAsync().ConfigureAwait(false);

                if (!deleted)
                {
                    return new Error<StoreSaveErrorModel>(new StoreSaveErrorModel("Database not found."));
                }

                SqliteConnection.ClearAllPools();

                return Unit.Value;
            }
        }
        catch (Exception exception)
        {
            return new Error<StoreSaveErrorModel>(new StoreSaveErrorModel(GetFullMessage(exception)));
        }
    }

    public async Task<Result<Unit, StoreSaveErrorModel>> DeleteShooterAsync(string id, bool deleteShots)
    {
        try
        {
            await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
            {
                ShooterEntity? entity = await context.Shooters.FindAsync(id).ConfigureAwait(false);

                if (entity is not null)
                {
                    List<ShotEntity> shots = await context
                        .Shots.Where(shot => shot.ShooterId == id)
                        .ToListAsync()
                        .ConfigureAwait(false);

                    if (deleteShots)
                    {
                        context.Shots.RemoveRange(shots);
                    }
                    else
                    {
                        foreach (ShotEntity shot in shots)
                        {
                            shot.ShooterId = null;
                        }
                    }

                    context.Shooters.Remove(entity);
                    await context.SaveChangesAsync().ConfigureAwait(false);
                }

                return Unit.Value;
            }
        }
        catch (Exception exception)
        {
            return new Error<StoreSaveErrorModel>(new StoreSaveErrorModel(GetFullMessage(exception)));
        }
    }

    public async Task<Result<Unit, StoreSaveErrorModel>> DeleteShotsAsync(IReadOnlyCollection<int> ids)
    {
        try
        {
            await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
            {
                List<ShotEntity> entities = await context
                    .Shots.Where(shot => ids.Contains(shot.Id))
                    .ToListAsync()
                    .ConfigureAwait(false);

                List<ShotChecksumEntity> checksums = await context
                    .ShotChecksums.Where(checksum => ids.Contains(checksum.ShotId))
                    .ToListAsync()
                    .ConfigureAwait(false);

                context.Shots.RemoveRange(entities);
                context.ShotChecksums.RemoveRange(checksums);
                await context.SaveChangesAsync().ConfigureAwait(false);

                return Unit.Value;
            }
        }
        catch (Exception exception)
        {
            return new Error<StoreSaveErrorModel>(new StoreSaveErrorModel(GetFullMessage(exception)));
        }
    }

    public async Task<Result<Unit, StoreSaveErrorModel>> EditShotAsync(ShotModel shot)
    {
        try
        {
            await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
            {
                ShotEntity? entity = await context
                    .Shots.Include(s => s.Shooter)
                    .FirstOrDefaultAsync(s => s.Id == shot.Id)
                    .ConfigureAwait(false);

                if (entity is null)
                {
                    return new Error<StoreSaveErrorModel>(new StoreSaveErrorModel($"Shot {shot.Id} not found."));
                }

                entity.DecValue = shot.DecValue;
                entity.Distance = shot.Distance;
                entity.IsEdited = true;

                await shotChecksumService.StoreAsync(context, entity).ConfigureAwait(false);
                await context.SaveChangesAsync().ConfigureAwait(false);

                return Unit.Value;
            }
        }
        catch (Exception exception)
        {
            return new Error<StoreSaveErrorModel>(new StoreSaveErrorModel(GetFullMessage(exception)));
        }
    }

    public async Task<string> GenerateShooterIdAsync()
    {
        await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
        {
            List<string> existingIds = await context
                .Shooters.Where(shooter => shooter.Id.StartsWith("M"))
                .Select(shooter => shooter.Id)
                .ToListAsync()
                .ConfigureAwait(false);

            int nextNumber =
                existingIds
                    .Select(id => int.TryParse(id.AsSpan(1), out int number) ? number : (int?)null)
                    .Where(number => number is not null)
                    .Select(number => number!.Value)
                    .DefaultIfEmpty(0)
                    .Max() + 1;

            return $"M{nextNumber}";
        }
    }

    public async Task<Result<List<ClubModel>, StoreReadErrorModel>> GetClubsAsync()
    {
        try
        {
            await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
            {
                List<ClubModel> clubs = await context
                    .Clubs.OrderBy(club => club.Id)
                    .Select(club => new ClubModel
                    {
                        Id = club.Id,
                        Name = club.Name,
                        ShooterCount = club.Shooters.Count,
                    })
                    .ToListAsync()
                    .ConfigureAwait(false);

                return clubs;
            }
        }
        catch (Exception exception)
        {
            return new Error<StoreReadErrorModel>(new StoreReadErrorModel(GetFullMessage(exception)));
        }
    }

    public async Task<DbStatusType> GetDbStatusAsync()
    {
        DatabaseConnection databaseConnection = settings.Current.DatabaseConnection;

        if (databaseConnection is { Provider: ProviderType.Sqlite })
        {
            string dataSource = new SqliteConnectionStringBuilder(databaseConnection.ConnectionString).DataSource;

            if (!File.Exists(dataSource))
            {
                return DbStatusType.NotInitialized;
            }
        }

        try
        {
            await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
            {
                bool canConnect = await context.Database.CanConnectAsync().ConfigureAwait(false);
                if (!canConnect)
                {
                    return DbStatusType.NotInitialized;
                }

                List<string> applied = (
                    await context.Database.GetAppliedMigrationsAsync().ConfigureAwait(false)
                ).ToList();

                if (applied.Count == 0)
                {
                    return DbStatusType.NotInitialized;
                }

                DbVersion = GetSchemaDate(applied.LastOrDefault());

                List<string> pending = (
                    await context.Database.GetPendingMigrationsAsync().ConfigureAwait(false)
                ).ToList();

                return pending.Count > 0 ? DbStatusType.UpdateAvailable : DbStatusType.UpToDate;
            }
        }
        catch (Exception)
        {
            // CanConnectAsync returns false without exception for a missing database, so an exception
            // means the database exists but cannot be reached (credentials, timeout, access denied).
            return DbStatusType.Unreachable;
        }
    }

    public async Task<Result<List<ShooterModel>, StoreReadErrorModel>> GetShootersAsync()
    {
        try
        {
            await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
            {
                List<ShooterModel> shooters = await context
                    .Shooters.Include(shooter => shooter.Club)
                    .OrderBy(shooter => shooter.Lastname)
                    .ThenBy(shooter => shooter.Firstname)
                    .Select(shooter => new ShooterModel
                    {
                        Birthyear = shooter.Birthyear,
                        Club = shooter.Club!.Name,
                        Firstname = shooter.Firstname,
                        Gender = MapToGenderModel(shooter.Gender),
                        Id = shooter.Id,
                        Lastname = shooter.Lastname,
                        Startnumber = shooter.Startnumber,
                        Team = shooter.Team,
                    })
                    .ToListAsync()
                    .ConfigureAwait(false);

                return shooters;
            }
        }
        catch (Exception exception)
        {
            return new Error<StoreReadErrorModel>(new StoreReadErrorModel(GetFullMessage(exception)));
        }
    }

    public async Task<Result<List<ShotModel>, StoreReadErrorModel>> GetShotsAsync()
    {
        try
        {
            await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
            {
                List<ShotEntity> entities = await context
                    .Shots.Include(s => s.Shooter)
                    .Include(s => s.ShotInfo)
                    .ToListAsync()
                    .ConfigureAwait(false);

                return entities.Select(MapToShotModel).ToList();
            }
        }
        catch (Exception exception)
        {
            return new Error<StoreReadErrorModel>(new StoreReadErrorModel(GetFullMessage(exception)));
        }
    }

    public async Task<string?> InitializeAndConnectAsync()
    {
        try
        {
            SqliteConnection.ClearAllPools();

            await using (AppDbContext context = await contextFactory.CreateDbContextAsync())
            {
                await context.Database.MigrateAsync();
            }

            if (await GetDbStatusAsync() is DbStatusType.NotInitialized or DbStatusType.Unreachable)
            {
                return LocalizationService.Instance[Messages.ConnectionFailed];
            }

            Connect();
            return null;
        }
        catch (Exception exception)
        {
            return exception.Message;
        }
    }

    public async Task<Result<Unit, StoreSaveErrorModel>> SaveClubAsync(ClubModel club)
    {
        try
        {
            await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
            {
                if (club.Id == 0)
                {
                    context.Clubs.Add(new ClubEntity { Name = club.Name });
                }
                else
                {
                    ClubEntity? entity = await context.Clubs.FindAsync(club.Id).ConfigureAwait(false);

                    if (entity is null)
                    {
                        return new Error<StoreSaveErrorModel>(new StoreSaveErrorModel($"Club {club.Id} not found."));
                    }

                    entity.Name = club.Name;
                }

                await context.SaveChangesAsync().ConfigureAwait(false);
                return Unit.Value;
            }
        }
        catch (Exception exception)
        {
            return new Error<StoreSaveErrorModel>(new StoreSaveErrorModel(GetFullMessage(exception)));
        }
    }

    public async Task<Result<Unit, StoreSaveErrorModel>> SaveManualShotsAsync(IReadOnlyCollection<ShotModel> shots)
    {
        try
        {
            await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
            {
                foreach (ShotModel shot in shots)
                {
                    ShooterEntity? shooterEntity = await FindOrCreateShooterAsync(context, shot.Shooter)
                        .ConfigureAwait(false);

                    ShotEntity entity = MapToShotEntity(shot, shooterEntity, shotInfo: null);
                    entity.Source = Shoootz.Store.Types.ShotSourceType.Manual;

                    context.Shots.Add(entity);
                    await context.SaveChangesAsync().ConfigureAwait(false);

                    await shotChecksumService.StoreAsync(context, entity).ConfigureAwait(false);
                    await context.SaveChangesAsync().ConfigureAwait(false);
                }

                return Unit.Value;
            }
        }
        catch (Exception exception)
        {
            return new Error<StoreSaveErrorModel>(new StoreSaveErrorModel(GetFullMessage(exception)));
        }
    }

    public async Task<Result<Unit, StoreSaveErrorModel>> SaveShooterAsync(ShooterModel shooter, bool isNew)
    {
        try
        {
            await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
            {
                ClubEntity? club = await FindOrCreateClubAsync(context, shooter.Club).ConfigureAwait(false);
                ShooterEntity? entity = await context.Shooters.FindAsync(shooter.Id).ConfigureAwait(false);

                if (isNew && entity is not null)
                {
                    return new Error<StoreSaveErrorModel>(
                        new StoreSaveErrorModel($"Shooter {shooter.Id} already exists.")
                    );
                }

                if (entity is null)
                {
                    entity = new ShooterEntity { Id = shooter.Id! };
                    context.Shooters.Add(entity);
                }

                entity.Birthyear = shooter.Birthyear;
                entity.Club = club;
                entity.Firstname = shooter.Firstname;
                entity.Gender = MapToGenderStore(shooter.Gender);
                entity.Lastname = shooter.Lastname;

                await context.SaveChangesAsync().ConfigureAwait(false);
                return Unit.Value;
            }
        }
        catch (Exception exception)
        {
            return new Error<StoreSaveErrorModel>(new StoreSaveErrorModel(GetFullMessage(exception)));
        }
    }

    public async Task<Result<Unit, StoreSaveErrorModel>> SaveShotAsync(ShotModel shot)
    {
        try
        {
            await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
            {
                ShooterEntity? shooterEntity = await FindOrCreateShooterAsync(context, shot.Shooter)
                    .ConfigureAwait(false);

                ShotInfoEntity? shotInfoEntity = await FindOrCreateShotInfoAsync(context, shot.ShotInfo)
                    .ConfigureAwait(false);

                ShotEntity entity = MapToShotEntity(shot, shooterEntity, shotInfoEntity);
                context.Shots.Add(entity);
                await context.SaveChangesAsync().ConfigureAwait(false);

                await shotChecksumService.StoreAsync(context, entity).ConfigureAwait(false);
                await context.SaveChangesAsync().ConfigureAwait(false);

                return Unit.Value;
            }
        }
        catch (Exception exception)
        {
            return new Error<StoreSaveErrorModel>(new StoreSaveErrorModel(GetFullMessage(exception)));
        }
    }

    public async Task<List<ShotIntegrityError>> VerifyShotIntegrityAsync()
    {
        await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
        {
            return await shotChecksumService.VerifyAsync(context).ConfigureAwait(false);
        }
    }

    private static async Task<ClubEntity?> FindOrCreateClubAsync(AppDbContext context, string? clubName)
    {
        if (string.IsNullOrWhiteSpace(clubName))
        {
            return null;
        }

        ClubEntity? entity = await context
            .Clubs.FirstOrDefaultAsync(club => club.Name == clubName)
            .ConfigureAwait(false);

        if (entity is null)
        {
            entity = new ClubEntity { Name = clubName };
            context.Clubs.Add(entity);
        }

        return entity;
    }

    private static async Task<ShooterEntity?> FindOrCreateShooterAsync(AppDbContext context, ShooterModel? shooter)
    {
        if (shooter?.Id is null)
        {
            return null;
        }

        ShooterEntity? entity = await context.Shooters.FindAsync(shooter.Id).ConfigureAwait(false);
        ClubEntity? club = await FindOrCreateClubAsync(context, shooter.Club).ConfigureAwait(false);

        if (entity is null)
        {
            entity = new ShooterEntity { Gender = MapToGenderStore(shooter.Gender), Id = shooter.Id };
            context.Shooters.Add(entity);
        }

        entity.Birthyear = shooter.Birthyear;
        entity.Club = club;
        entity.Firstname = shooter.Firstname;
        entity.Lastname = shooter.Lastname;
        entity.Startnumber = shooter.Startnumber;
        entity.Team = shooter.Team;

        return entity;
    }

    private static async Task<ShotInfoEntity?> FindOrCreateShotInfoAsync(AppDbContext context, ShotInfoModel? shotInfo)
    {
        if (shotInfo?.MenuId is null)
        {
            return null;
        }

        ShotInfoEntity? entity = await context.ShotInfos.FindAsync(shotInfo.MenuId).ConfigureAwait(false);

        if (entity is null)
        {
            entity = new ShotInfoEntity
            {
                MenuId = shotInfo.MenuId,
                MenuItemName = shotInfo.MenuItemName,
                MenuPointName = shotInfo.MenuPointName,
            };

            context.ShotInfos.Add(entity);
        }

        return entity;
    }

    private static string GetFullMessage(Exception exception)
    {
        List<string> messages = [];
        Exception? current = exception;

        while (current is not null)
        {
            messages.Add(current.Message);
            current = current.InnerException;
        }

        return string.Join(" -> ", messages);
    }

    private static string GetSchemaDate(string? migrationName)
    {
        if (migrationName is null || migrationName.Length < 14)
        {
            return "N/A";
        }

        return DateTime.TryParseExact(
            migrationName[..14],
            "yyyyMMddHHmmss",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateTime timestamp
        )
            ? timestamp.ToString("yyMMdd", CultureInfo.InvariantCulture)
            : "N/A";
    }

    private static Models.Shooter.GenderType MapToGenderModel(Shoootz.Store.Types.GenderType? gender)
    {
        return gender switch
        {
            Shoootz.Store.Types.GenderType.Diverse => Models.Shooter.GenderType.Diverse,
            Shoootz.Store.Types.GenderType.Female => Models.Shooter.GenderType.Female,
            _ => Models.Shooter.GenderType.Male,
        };
    }

    private static Shoootz.Store.Types.GenderType MapToGenderStore(Models.Shooter.GenderType? gender)
    {
        return gender switch
        {
            Models.Shooter.GenderType.Diverse => Shoootz.Store.Types.GenderType.Diverse,
            Models.Shooter.GenderType.Female => Shoootz.Store.Types.GenderType.Female,
            _ => Shoootz.Store.Types.GenderType.Male,
        };
    }

    private static ShotEntity MapToShotEntity(ShotModel shot, ShooterEntity? shooter, ShotInfoEntity? shotInfo)
    {
        return new ShotEntity
        {
            Count = shot.Count,
            DecValue = shot.DecValue,
            DiscType = shot.DiscType,
            Distance = shot.Distance,
            IsHot = shot.IsHot,
            IsValid = shot.IsValid,
            ShotDateTime = shot.ShotDateTime,
            Shooter = shooter,
            ShooterId = shooter?.Id,
            ShotInfoMenuId = shotInfo?.MenuId,
            Source = Shoootz.Store.Types.ShotSourceType.Receiver,
        };
    }

    private static ShotModel MapToShotModel(ShotEntity entity)
    {
        return new ShotModel
        {
            Count = entity.Count,
            DecValue = entity.DecValue,
            DiscType = entity.DiscType,
            Distance = entity.Distance,
            Id = entity.Id,
            IsEdited = entity.IsEdited,
            IsHot = entity.IsHot,
            IsValid = entity.IsValid,
            ShotDateTime = entity.ShotDateTime,
            Shooter = entity.Shooter is null
                ? null
                : new ShooterModel
                {
                    Birthyear = entity.Shooter.Birthyear,
                    Club = entity.Shooter.Club?.Name,
                    Firstname = entity.Shooter.Firstname,
                    Id = entity.Shooter.Id,
                    Lastname = entity.Shooter.Lastname,
                    Startnumber = entity.Shooter.Startnumber,
                    Team = entity.Shooter.Team,
                },
            ShotInfo = entity.ShotInfo is null
                ? null
                : new ShotInfoModel
                {
                    MenuId = entity.ShotInfo.MenuId,
                    MenuItemName = entity.ShotInfo.MenuItemName,
                    MenuPointName = entity.ShotInfo.MenuPointName,
                },
            Source = MapToShotSourceModel(entity.Source),
        };
    }

    private static Models.Shot.ShotSourceType MapToShotSourceModel(Shoootz.Store.Types.ShotSourceType source)
    {
        return source switch
        {
            Shoootz.Store.Types.ShotSourceType.Manual => Models.Shot.ShotSourceType.Manual,
            _ => Models.Shot.ShotSourceType.Receiver,
        };
    }
}
