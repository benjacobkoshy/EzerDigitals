using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;
using EzerDigitals.Core.Exceptions;
using EzerDigitals.Core.Interfaces;
using EzerDigitals.Core.Validation;

namespace EzerDigitals.Core.Services;

/// <summary>Reads and updates the shop details printed on invoices.</summary>
public sealed class ShopSettingsService(IUnitOfWorkFactory unitOfWorkFactory, TimeProvider timeProvider)
{
    public async Task<ShopProfile> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var unitOfWork = unitOfWorkFactory.Create();
        var settings = await unitOfWork.ShopSettings.GetAsync(cancellationToken).ConfigureAwait(false);
        return ToProfile(settings);
    }

    public async Task SaveAsync(ShopProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var errors = ShopProfileValidator.Validate(profile);
        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        await using var unitOfWork = unitOfWorkFactory.Create();
        var settings = await unitOfWork.ShopSettings.GetAsync(cancellationToken).ConfigureAwait(false);

        settings.ShopName = TextInput.Required(profile.ShopName);
        settings.Address = TextInput.Clean(profile.Address);
        settings.Phone = TextInput.Clean(profile.Phone);
        settings.Email = TextInput.Clean(profile.Email);
        settings.Gstin = TextInput.Clean(profile.Gstin)?.ToUpperInvariant();
        settings.DefaultTaxRate = profile.DefaultTaxRate;
        settings.InvoiceFooter = TextInput.Clean(profile.InvoiceFooter);
        settings.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;

        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    internal static ShopProfile ToProfile(ShopSettings settings) => new(
        settings.ShopName,
        settings.Address,
        settings.Phone,
        settings.Email,
        settings.Gstin,
        settings.DefaultTaxRate,
        settings.InvoiceFooter);
}
