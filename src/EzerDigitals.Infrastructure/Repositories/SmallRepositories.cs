using EzerDigitals.Core.Entities;
using EzerDigitals.Core.Interfaces;
using EzerDigitals.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EzerDigitals.Infrastructure.Repositories;

internal sealed class ShopSettingsRepository(ApplicationDbContext context) : IShopSettingsRepository
{
    public async Task<ShopSettings> GetAsync(CancellationToken cancellationToken)
    {
        var settings = await context.ShopSettings
            .FirstOrDefaultAsync(s => s.Id == ShopSettings.SingletonId, cancellationToken)
            .ConfigureAwait(false);

        if (settings is null)
        {
            // The row is seeded by the initial migration; recreate it if it was ever removed.
            settings = new ShopSettings { ShopName = "Ezer Digitals", DefaultTaxRate = 18m };
            context.ShopSettings.Add(settings);
        }

        return settings;
    }
}

internal sealed class NumberSequenceRepository(ApplicationDbContext context) : INumberSequenceRepository
{
    public async Task<long> NextValueAsync(string sequenceName, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sequenceName);

        var sequence = await context.NumberSequences
            .FindAsync([sequenceName], cancellationToken)
            .ConfigureAwait(false);

        if (sequence is null)
        {
            sequence = new NumberSequence { Name = sequenceName, NextValue = 1 };
            context.NumberSequences.Add(sequence);
        }

        var value = sequence.NextValue;
        sequence.NextValue = value + 1;
        return value;
    }
}
