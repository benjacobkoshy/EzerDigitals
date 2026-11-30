namespace EzerDigitals.Core.Interfaces;

/// <summary>
/// One short-lived business transaction over the database. Create one per operation through
/// <see cref="IUnitOfWorkFactory"/> and dispose it when done.
/// </summary>
public interface IUnitOfWork : IAsyncDisposable
{
    ICustomerRepository Customers { get; }

    ITechnicianJobRepository Jobs { get; }

    IInvoiceRepository Invoices { get; }

    IShopSettingsRepository ShopSettings { get; }

    INumberSequenceRepository Sequences { get; }

    /// <summary>Starts an explicit database transaction for an operation that reads and then writes related records.</summary>
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken);

    /// <summary>Saves all changes. Unique-constraint violations surface as <see cref="Exceptions.DuplicateRecordException"/>.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    /// <summary>Commits the transaction. Disposing without committing rolls it back.</summary>
    Task CommitAsync(CancellationToken cancellationToken);
}

public interface IUnitOfWorkFactory
{
    IUnitOfWork Create();
}
