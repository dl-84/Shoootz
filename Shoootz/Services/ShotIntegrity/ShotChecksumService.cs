using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Shoootz.Models.Error;
using Shoootz.Store;
using Shoootz.Store.Entities;

namespace Shoootz.Services.ShotIntegrity;

internal class ShotChecksumService : IShotChecksumService
{
    private static readonly byte[] SecretBytes = Encoding.UTF8.GetBytes(ShotHashSecret.Value);

    public void Add(AppDbContext context, ShotEntity shot)
    {
        context.ShotChecksums.Add(new ShotChecksumEntity { Hash = ComputeHash(shot), ShotId = shot.Id });
    }

    public async Task<List<ShotEntity>> LoadVerifiedShotsAsync(AppDbContext context, string shooterId)
    {
        List<ShotEntity> shots = await context
            .Shots.Include(shot => shot.Competition)
            .Include(shot => shot.Shooter)
            .Where(shot => shot.ShooterId == shooterId)
            .ToListAsync()
            .ConfigureAwait(false);

        List<int> shotIds = shots.Select(shot => shot.Id).ToList();

        Dictionary<int, string> hashByShotId = await context
            .ShotChecksums.Where(checksum => EF.Parameter(shotIds).Contains(checksum.ShotId))
            .ToDictionaryAsync(checksum => checksum.ShotId, checksum => checksum.Hash)
            .ConfigureAwait(false);

        return shots
            .Where(shot => hashByShotId.TryGetValue(shot.Id, out string? hash) && hash == ComputeHash(shot))
            .ToList();
    }

    public async Task StoreAsync(AppDbContext context, ShotEntity shot)
    {
        ShotChecksumEntity? entity = await context.ShotChecksums.FindAsync(shot.Id).ConfigureAwait(false);

        if (entity is null)
        {
            Add(context, shot);
        }
        else
        {
            entity.Hash = ComputeHash(shot);
        }
    }

    public async Task<List<ShotIntegrityError>> VerifyAsync(AppDbContext context, IReadOnlyCollection<ShotEntity> shots)
    {
        List<ShotChecksumEntity> checksums = await context
            .ShotChecksums.AsNoTracking()
            .ToListAsync()
            .ConfigureAwait(false);

        Dictionary<int, string> hashByShotId = checksums.ToDictionary(
            checksum => checksum.ShotId,
            checksum => checksum.Hash
        );

        HashSet<int> existingShotIds = shots.Select(shot => shot.Id).ToHashSet();

        List<ShotIntegrityError> issues = [];

        foreach (ShotEntity shot in shots)
        {
            if (!hashByShotId.TryGetValue(shot.Id, out string? storedHash))
            {
                issues.Add(
                    new ShotIntegrityError { ErrorType = ShotIntegrityErrorType.ChecksumMissing, ShotId = shot.Id }
                );
                continue;
            }

            if (!string.Equals(ComputeHash(shot), storedHash, StringComparison.Ordinal))
            {
                issues.Add(
                    new ShotIntegrityError { ErrorType = ShotIntegrityErrorType.ChecksumMismatch, ShotId = shot.Id }
                );
            }
        }

        foreach (ShotChecksumEntity checksum in checksums)
        {
            if (!existingShotIds.Contains(checksum.ShotId))
            {
                issues.Add(
                    new ShotIntegrityError
                    {
                        ErrorType = ShotIntegrityErrorType.OrphanedChecksum,
                        ShotId = checksum.ShotId,
                    }
                );
            }
        }

        return issues;
    }

    private static string ComputeHash(ShotEntity shot)
    {
        string content = string.Join(
            '|',
            shot.Competition?.Competition,
            shot.Competition?.Discipline,
            shot.Count.ToString(CultureInfo.InvariantCulture),
            shot.DecValue.ToString(CultureInfo.InvariantCulture),
            shot.WeaponType,
            shot.Distance?.ToString(CultureInfo.InvariantCulture),
            shot.IsEdited,
            shot.IsHot,
            shot.IsValid,
            shot.Shooter?.Firstname,
            shot.Shooter?.Lastname,
            shot.ShotDateTime.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture),
            shot.Source,
            shot.X.ToString(CultureInfo.InvariantCulture),
            shot.Y.ToString(CultureInfo.InvariantCulture)
        );

        byte[] hashBytes = HMACSHA256.HashData(SecretBytes, Encoding.UTF8.GetBytes(content));

        return Convert.ToHexString(hashBytes);
    }
}
