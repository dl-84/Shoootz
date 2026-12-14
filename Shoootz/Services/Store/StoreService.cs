using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Result;
using Result.Types;
using SettingsStore;
using Shoootz.Common.Constants;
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
    private readonly SemaphoreSlim _saveLock = new(1, 1);

    public event EventHandler? ConnectionChanged;

    public string DbVersion { get; private set; } = PlaceholderTexts.NotAvailable;

    public bool IsConnected { get; private set; } = true;

    public Task<Result<Unit, StoreSaveErrorModel>> AssignClubAsync(
        IReadOnlyCollection<string> shooterIds,
        string clubName
    ) =>
        SaveAsync(async context =>
        {
            ClubEntity? club = await FindOrCreateClubAsync(context, clubName).ConfigureAwait(false);

            List<ShooterEntity> entities = await context
                .Shooters.Where(shooter => shooterIds.Contains(shooter.Id))
                .ToListAsync()
                .ConfigureAwait(false);

            foreach (ShooterEntity entity in entities)
            {
                entity.Club = club;
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
            return Unit.Value;
        });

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

    public Task<Result<Unit, StoreSaveErrorModel>> DeleteClubsAsync(IReadOnlyCollection<int> ids) =>
        SaveAsync(async context =>
        {
            List<ClubEntity> entities = await context
                .Clubs.Where(club => ids.Contains(club.Id))
                .ToListAsync()
                .ConfigureAwait(false);

            context.Clubs.RemoveRange(entities);
            await context.SaveChangesAsync().ConfigureAwait(false);

            return Unit.Value;
        });

    public Task<Result<Unit, StoreSaveErrorModel>> DeleteDatabaseAsync() =>
        SaveAsync(async context =>
        {
            await context.Database.EnsureDeletedAsync().ConfigureAwait(false);
            SqliteConnection.ClearAllPools();

            return Unit.Value;
        });

    public Task<Result<Unit, StoreSaveErrorModel>> DeleteShootersAsync(
        IReadOnlyCollection<string> ids,
        bool deleteShots
    ) =>
        SaveAsync(async context =>
        {
            await using (
                IDbContextTransaction transaction = await context.Database.BeginTransactionAsync().ConfigureAwait(false)
            )
            {
                IQueryable<ShotEntity> shots = context.Shots.Where(shot =>
                    shot.ShooterId != null && ids.Contains(shot.ShooterId)
                );

                if (deleteShots)
                {
                    await RemoveShotsAsync(context, shots).ConfigureAwait(false);
                }
                else
                {
                    List<ShotEntity> verifiedShots = [];

                    foreach (string id in ids)
                    {
                        verifiedShots.AddRange(
                            await shotChecksumService.LoadVerifiedShotsAsync(context, id).ConfigureAwait(false)
                        );
                    }

                    foreach (ShotEntity shot in await shots.ToListAsync().ConfigureAwait(false))
                    {
                        shot.ShooterId = null;
                        shot.Shooter = null;
                    }

                    await StoreChecksumsAsync(context, verifiedShots).ConfigureAwait(false);
                    await context.SaveChangesAsync().ConfigureAwait(false);
                }

                await context
                    .Shooters.Where(shooter => ids.Contains(shooter.Id))
                    .ExecuteDeleteAsync()
                    .ConfigureAwait(false);

                await transaction.CommitAsync().ConfigureAwait(false);
            }

            return Unit.Value;
        });

    public Task<Result<Unit, StoreSaveErrorModel>> DeleteShotsAsync(IReadOnlyCollection<int> ids) =>
        SaveAsync(async context =>
        {
            await using (
                IDbContextTransaction transaction = await context.Database.BeginTransactionAsync().ConfigureAwait(false)
            )
            {
                // EF.Parameter sends one parameter, one per id exceeds the SQLite limit.
                await RemoveShotsAsync(context, context.Shots.Where(shot => EF.Parameter(ids).Contains(shot.Id)))
                    .ConfigureAwait(false);

                await transaction.CommitAsync().ConfigureAwait(false);
            }

            return Unit.Value;
        });

    public Task<Result<Unit, StoreSaveErrorModel>> EditShotsAsync(IReadOnlyCollection<ShotModel> shots) =>
        SaveAsync(async context =>
        {
            foreach (ShotModel shot in shots)
            {
                ShotEntity? entity = await context
                    .Shots.Include(shotEntity => shotEntity.Competition)
                    .Include(shotEntity => shotEntity.Shooter)
                    .FirstOrDefaultAsync(shotEntity => shotEntity.Id == shot.Id)
                    .ConfigureAwait(false);

                if (entity is null)
                {
                    return new Error<StoreSaveErrorModel>(
                        new StoreSaveErrorModel
                        {
                            Message = string.Format(
                                LocalizationService.Instance[nameof(Messages.ShotNotFound)],
                                shot.Id
                            ),
                        }
                    );
                }

                entity.Competition = await FindOrCreateCompetitionAsync(context, shot.Competition)
                    .ConfigureAwait(false);
                entity.DecValue = shot.DecValue;
                entity.Distance = shot.Distance;
                entity.IsEdited = true;
                entity.ShotDateTime = shot.ShotDateTime;
                entity.Shooter = shot.Shooter is null
                    ? null
                    : await context.Shooters.FindAsync(shot.Shooter.Id).ConfigureAwait(false);
                entity.WeaponType = shot.WeaponType;

                await shotChecksumService.StoreAsync(context, entity).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);

            return Unit.Value;
        });

    public Task<Result<List<ClubModel>, StoreReadErrorModel>> GetClubsAsync() =>
        ReadAsync<List<ClubModel>>(async context =>
        {
            List<ClubModel> clubs = await context
                .Clubs.OrderBy(club => club.Id)
                .Select(club => new ClubModel
                {
                    Id = club.Id,
                    Name = club.Name,
                    Number = club.Number,
                    ShooterCount = club.Shooters.Count,
                    ShotCount = club.Shooters.Sum(shooter => shooter.Shots.Count),
                })
                .ToListAsync()
                .ConfigureAwait(false);

            return clubs;
        });

    public Task<Result<List<CompetitionModel>, StoreReadErrorModel>> GetCompetitionsAsync() =>
        ReadAsync<List<CompetitionModel>>(async context =>
        {
            List<CompetitionModel> competitions = await context
                .Competitions.OrderBy(competition => competition.Competition)
                .ThenBy(competition => competition.Discipline)
                .Select(competition => new CompetitionModel
                {
                    Competition = competition.Competition,
                    Discipline = competition.Discipline,
                })
                .ToListAsync()
                .ConfigureAwait(false);

            return competitions;
        });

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

    public Task<Result<List<ShooterModel>, StoreReadErrorModel>> GetShootersAsync() =>
        ReadAsync<List<ShooterModel>>(async context =>
        {
            List<ShooterModel> shooters = await context
                .Shooters.OrderBy(shooter => shooter.Lastname)
                .ThenBy(shooter => shooter.Firstname)
                .Select(shooter => new ShooterModel
                {
                    Birthyear = shooter.Birthyear,
                    Club = shooter.Club!.Name,
                    Firstname = shooter.Firstname,
                    Gender = MapToGenderModel(shooter.Gender),
                    Id = shooter.Id,
                    Lastname = shooter.Lastname,
                    ShotCount = shooter.Shots.Count,
                    Startnumber = shooter.Startnumber,
                    Team = shooter.Team,
                })
                .ToListAsync()
                .ConfigureAwait(false);

            return shooters;
        });

    public Task<Result<List<ShotModel>, StoreReadErrorModel>> GetShotsAsync() =>
        ReadAsync<List<ShotModel>>(async context =>
        {
            List<ShotEntity> entities = await context
                .Shots.AsNoTracking()
                .Include(shot => shot.Shooter)
                .Include(shot => shot.Competition)
                .ToListAsync()
                .ConfigureAwait(false);

            return entities.Select(MapToShotModel).ToList();
        });

    public Task<Result<List<ShotModel>, StoreReadErrorModel>> GetShotsForClubAsync(int clubId) =>
        ReadAsync<List<ShotModel>>(async context =>
        {
            List<ShotEntity> entities = await context
                .Shots.AsNoTracking()
                .Include(shot => shot.Shooter)
                .Include(shot => shot.Competition)
                .Where(shot => shot.Shooter!.ClubId == clubId)
                .OrderBy(shot => shot.ShotDateTime)
                .ToListAsync()
                .ConfigureAwait(false);

            return entities.Select(MapToShotModel).ToList();
        });

    public Task<Result<List<ShotModel>, StoreReadErrorModel>> GetShotsForShooterAsync(string shooterId) =>
        ReadAsync<List<ShotModel>>(async context =>
        {
            List<ShotEntity> entities = await context
                .Shots.AsNoTracking()
                .Include(shot => shot.Shooter)
                .Include(shot => shot.Competition)
                .Where(shot => shot.ShooterId == shooterId)
                .OrderBy(shot => shot.ShotDateTime)
                .ToListAsync()
                .ConfigureAwait(false);

            return entities.Select(MapToShotModel).ToList();
        });

    public Task<Result<VerifiedShotsModel, StoreReadErrorModel>> GetVerifiedShotsAsync() =>
        ReadAsync<VerifiedShotsModel>(async context =>
        {
            List<ShotEntity> entities = await context
                .Shots.AsNoTracking()
                .Include(shot => shot.Shooter)
                .Include(shot => shot.Competition)
                .ToListAsync()
                .ConfigureAwait(false);

            return new VerifiedShotsModel
            {
                Issues = await shotChecksumService.VerifyAsync(context, entities).ConfigureAwait(false),
                Shots = entities.Select(MapToShotModel).ToList(),
            };
        });

    public async Task<string?> InitializeAndConnectAsync()
    {
        try
        {
            SqliteConnection.ClearAllPools();

            await Task.Run(async () =>
            {
                await using (AppDbContext context = await contextFactory.CreateDbContextAsync())
                {
                    await context.Database.MigrateAsync();
                }
            });

            if (await GetDbStatusAsync() is DbStatusType.NotInitialized or DbStatusType.Unreachable)
            {
                return LocalizationService.Instance[nameof(Messages.ConnectionFailed)];
            }

            Connect();
            return null;
        }
        catch (Exception exception)
        {
            return exception.Message;
        }
    }

    public Task<Result<Unit, StoreSaveErrorModel>> SaveClubAsync(ClubModel club) =>
        SaveAsync(async context =>
        {
            if (club.Id == 0)
            {
                context.Clubs.Add(new ClubEntity { Name = club.Name, Number = club.Number });
            }
            else
            {
                ClubEntity? entity = await context.Clubs.FindAsync(club.Id).ConfigureAwait(false);

                if (entity is null)
                {
                    return new Error<StoreSaveErrorModel>(
                        new StoreSaveErrorModel
                        {
                            Message = string.Format(
                                LocalizationService.Instance[nameof(Messages.ClubNotFound)],
                                club.Id
                            ),
                        }
                    );
                }

                entity.Name = club.Name;
                entity.Number = club.Number;
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
            return Unit.Value;
        });

    public Task<Result<Unit, StoreSaveErrorModel>> SaveManualShotsAsync(IReadOnlyCollection<ShotModel> shots) =>
        AddShotsAsync(shots, Shoootz.Store.Types.ShotSourceType.Manual);

    public Task<Result<Unit, StoreSaveErrorModel>> SaveShooterAsync(ShooterModel shooter, bool isNew)
    {
        return SaveAsync(async context =>
        {
            ClubEntity? club = await FindOrCreateClubAsync(context, shooter.Club).ConfigureAwait(false);
            ShooterEntity? entity = isNew ? null : await context.Shooters.FindAsync(shooter.Id).ConfigureAwait(false);

            bool isDuplicate = await context
                .Shooters.AnyAsync(other =>
                    other.Firstname == shooter.Firstname
                    && other.Lastname == shooter.Lastname
                    && other.Birthyear == shooter.Birthyear
                    && other.Id != shooter.Id
                )
                .ConfigureAwait(false);

            if (isDuplicate)
            {
                return new Error<StoreSaveErrorModel>(
                    new StoreSaveErrorModel
                    {
                        Message = LocalizationService.Instance[nameof(Messages.ShooterAlreadyExists)],
                    }
                );
            }

            if (entity is null)
            {
                entity = new ShooterEntity { Id = await GenerateShooterIdAsync(context).ConfigureAwait(false) };
                context.Shooters.Add(entity);
            }

            bool isNameChanged = entity.Firstname != shooter.Firstname || entity.Lastname != shooter.Lastname;

            List<ShotEntity> verifiedShots = isNameChanged
                ? await shotChecksumService.LoadVerifiedShotsAsync(context, entity.Id).ConfigureAwait(false)
                : [];

            entity.Birthyear = shooter.Birthyear;
            entity.Club = club;
            entity.Firstname = shooter.Firstname;
            entity.Gender = MapToGenderStore(shooter.Gender);
            entity.Lastname = shooter.Lastname;

            await StoreChecksumsAsync(context, verifiedShots).ConfigureAwait(false);
            await context.SaveChangesAsync().ConfigureAwait(false);
            return Unit.Value;
        });
    }

    public Task<Result<Unit, StoreSaveErrorModel>> SaveShotAsync(ShotModel shot) =>
        AddShotsAsync([shot], Shoootz.Store.Types.ShotSourceType.Receiver);

    private static async Task<ClubEntity?> FindOrCreateClubAsync(AppDbContext context, string? clubName)
    {
        if (string.IsNullOrWhiteSpace(clubName))
        {
            return null;
        }

        // Local first: a club added earlier in the same unsaved batch is not in the database yet.
        ClubEntity? entity = context.Clubs.Local.FirstOrDefault(club => club.Name == clubName)
            ?? await context.Clubs.FirstOrDefaultAsync(club => club.Name == clubName).ConfigureAwait(false);

        if (entity is null)
        {
            entity = new ClubEntity { Name = clubName };
            context.Clubs.Add(entity);
        }

        return entity;
    }

    private static async Task<CompetitionEntity?> FindOrCreateCompetitionAsync(
        AppDbContext context,
        CompetitionModel? competition
    )
    {
        if (competition is null)
        {
            return null;
        }

        CompetitionEntity? entity = await context
            .Competitions.FirstOrDefaultAsync(other =>
                other.Competition == competition.Competition && other.Discipline == competition.Discipline
            )
            .ConfigureAwait(false);

        if (entity is null)
        {
            entity = new CompetitionEntity
            {
                Competition = competition.Competition,
                Discipline = competition.Discipline,
            };

            context.Competitions.Add(entity);
        }

        return entity;
    }

    private static async Task<string> GenerateShooterIdAsync(AppDbContext context)
    {
        List<string> existingIds = await context
            .Shooters.Select(shooter => shooter.Id)
            .ToListAsync()
            .ConfigureAwait(false);

        int nextNumber =
            existingIds.Select(id => int.TryParse(id, out int number) ? number : 0).DefaultIfEmpty(0).Max() + 1;

        return nextNumber.ToString(CultureInfo.InvariantCulture);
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
            return PlaceholderTexts.NotAvailable;
        }

        return DateTime.TryParseExact(
            migrationName[..14],
            "yyyyMMddHHmmss",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateTime timestamp
        )
            ? timestamp.ToString("yyMMdd", CultureInfo.InvariantCulture)
            : PlaceholderTexts.NotAvailable;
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

    private static ShotEntity MapToShotEntity(
        ShotModel shot,
        ShooterEntity? shooter,
        CompetitionEntity? competition,
        Shoootz.Store.Types.ShotSourceType source
    )
    {
        return new ShotEntity
        {
            Competition = competition,
            Count = shot.Count,
            DecValue = shot.DecValue,
            Distance = shot.Distance,
            IsHot = shot.IsHot,
            IsValid = shot.IsValid,
            ShotDateTime = shot.ShotDateTime,
            Shooter = shooter,
            ShooterId = shooter?.Id,
            Source = source,
            WeaponType = shot.WeaponType,
            X = shot.X,
            Y = shot.Y,
        };
    }

    private static ShotModel MapToShotModel(ShotEntity entity)
    {
        return new ShotModel
        {
            Competition = entity.Competition is null
                ? null
                : new CompetitionModel
                {
                    Competition = entity.Competition.Competition,
                    Discipline = entity.Competition.Discipline,
                },
            Count = entity.Count,
            DecValue = entity.DecValue,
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
            Source = MapToShotSourceModel(entity.Source),
            WeaponType = entity.WeaponType,
            X = entity.X,
            Y = entity.Y,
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

    private static async Task RemoveShotsAsync(AppDbContext context, IQueryable<ShotEntity> shots)
    {
        await context
            .ShotChecksums.Where(checksum => shots.Any(shot => shot.Id == checksum.ShotId))
            .ExecuteDeleteAsync()
            .ConfigureAwait(false);

        await shots.ExecuteDeleteAsync().ConfigureAwait(false);
    }

    private Task<Result<Unit, StoreSaveErrorModel>> AddShotsAsync(
        IReadOnlyCollection<ShotModel> shots,
        Shoootz.Store.Types.ShotSourceType source
    ) =>
        SaveAsync(async context =>
        {
            // Shots and checksums are saved together or not at all.
            await using (
                IDbContextTransaction transaction = await context.Database.BeginTransactionAsync().ConfigureAwait(false)
            )
            {
                List<ShotEntity> entities = [];

                foreach (ShotModel shot in shots)
                {
                    ShooterEntity? shooterEntity = await FindOrCreateShooterAsync(context, shot.Shooter)
                        .ConfigureAwait(false);

                    CompetitionEntity? competitionEntity = await FindOrCreateCompetitionAsync(context, shot.Competition)
                        .ConfigureAwait(false);

                    ShotEntity entity = MapToShotEntity(shot, shooterEntity, competitionEntity, source);

                    context.Shots.Add(entity);
                    entities.Add(entity);
                }

                await context.SaveChangesAsync().ConfigureAwait(false);

                foreach (ShotEntity entity in entities)
                {
                    shotChecksumService.Add(context, entity);
                }

                await context.SaveChangesAsync().ConfigureAwait(false);

                await transaction.CommitAsync().ConfigureAwait(false);
            }

            return Unit.Value;
        });

    private async Task<ShooterEntity?> FindOrCreateShooterAsync(AppDbContext context, ShooterModel? shooter)
    {
        if (shooter is null)
        {
            return null;
        }

        // shortcut: matched by name only, until DISAG delivers a stable identification.
        ShooterEntity? entity = shooter.Id is null
            ? await context
                .Shooters.Where(other => other.Firstname == shooter.Firstname && other.Lastname == shooter.Lastname)
                .OrderByDescending(other => other.Birthyear == shooter.Birthyear)
                .FirstOrDefaultAsync()
                .ConfigureAwait(false)
            : await context.Shooters.FindAsync(shooter.Id).ConfigureAwait(false);
        ClubEntity? club = await FindOrCreateClubAsync(context, shooter.Club).ConfigureAwait(false);

        if (entity is null)
        {
            entity = new ShooterEntity
            {
                Gender = MapToGenderStore(shooter.Gender),
                Id = shooter.Id ?? await GenerateShooterIdAsync(context).ConfigureAwait(false),
            };
            context.Shooters.Add(entity);
        }

        bool isNameChanged = entity.Firstname != shooter.Firstname || entity.Lastname != shooter.Lastname;

        List<ShotEntity> verifiedShots = isNameChanged
            ? await shotChecksumService.LoadVerifiedShotsAsync(context, entity.Id).ConfigureAwait(false)
            : [];

        entity.Firstname = shooter.Firstname;
        entity.Lastname = shooter.Lastname;

        if (ShooterModel.IsValidBirthyear(shooter.Birthyear))
        {
            entity.Birthyear = shooter.Birthyear;
        }

        if (club is not null)
        {
            entity.Club = club;
        }

        if (shooter.Gender is not null)
        {
            entity.Gender = MapToGenderStore(shooter.Gender);
        }

        if (shooter.Startnumber > 0)
        {
            entity.Startnumber = shooter.Startnumber;
        }

        if (!string.IsNullOrWhiteSpace(shooter.Team))
        {
            entity.Team = shooter.Team;
        }

        await StoreChecksumsAsync(context, verifiedShots).ConfigureAwait(false);

        return entity;
    }

    private Task<Result<TValue, StoreReadErrorModel>> ReadAsync<TValue>(
        Func<AppDbContext, Task<Result<TValue, StoreReadErrorModel>>> query
    ) =>
        Task.Run<Result<TValue, StoreReadErrorModel>>(async () =>
        {
            try
            {
                await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
                {
                    return await query(context).ConfigureAwait(false);
                }
            }
            catch (Exception exception)
            {
                return new Error<StoreReadErrorModel>(new StoreReadErrorModel { Message = GetFullMessage(exception) });
            }
        });

    private Task<Result<Unit, StoreSaveErrorModel>> SaveAsync(
        Func<AppDbContext, Task<Result<Unit, StoreSaveErrorModel>>> operation
    ) =>
        Task.Run<Result<Unit, StoreSaveErrorModel>>(async () =>
        {
            await _saveLock.WaitAsync().ConfigureAwait(false);

            try
            {
                await using (AppDbContext context = await contextFactory.CreateDbContextAsync().ConfigureAwait(false))
                {
                    return await operation(context).ConfigureAwait(false);
                }
            }
            catch (Exception exception)
            {
                return new Error<StoreSaveErrorModel>(new StoreSaveErrorModel { Message = GetFullMessage(exception) });
            }
            finally
            {
                _saveLock.Release();
            }
        });

    private async Task StoreChecksumsAsync(AppDbContext context, IEnumerable<ShotEntity> shots)
    {
        foreach (ShotEntity shot in shots)
        {
            await shotChecksumService.StoreAsync(context, shot).ConfigureAwait(false);
        }
    }
}
