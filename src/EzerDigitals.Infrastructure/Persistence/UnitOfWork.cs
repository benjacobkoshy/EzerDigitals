using EzerDigitals.Core.Exceptions;
using EzerDigitals.Core.Interfaces;
using EzerDigitals.Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EzerDigitals.Infrastructure.Persistence;

/// <summary>
/// Wraps one short-lived <see cref="ApplicationDbContext"/>. Its repositories share the context, so their
/// changes are saved together.
/// </summary>
internal sealed class UnitOfWork(ApplicationDbContext context) : IUnitOfWork
{
    // SQLite result codes: SQLITE_CONSTRAINT with the UNIQUE / PRIMARYKEY extended codes.
    private const int SqliteConstraint = 19;
    private const int SqliteConstraintUnique = 2067;
    private const int SqliteConstraintPrimaryKey = 1555;

    private ICustomerRepository? _customers;
    private ITechnicianJobRepository? _jobs;
    private IInvoiceRepository? _invoices;
    private IShopSettingsRepository? _shopSettings;
    private INumberSequenceRepository? _sequences;

    public ICustomerRepository Customers => _customers ??= new CustomerRepository(context);

    public ITechnicianJobRepository Jobs => _jobs ??= new TechnicianJobRepository(context);

    public IInvoiceRepository Invoices => _invoices ??= new InvoiceRepository(context);

    public IShopSettingsRepository ShopSettings => _shopSettings ??= new ShopSettingsRepository(context);

    public INumberSequenceRepository Sequences => _sequences ??= new NumberSequenceRepository(context);

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        // Microsoft.Data.Sqlite starts IMMEDIATE transactions, so concurrent writers queue up instead of
        // reading the same sequence value.
        var transaction = await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        return new Transaction(transaction);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            throw new DuplicateRecordException(ex);
        }
    }

    public ValueTask DisposeAsync() => context.DisposeAsync();

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is SqliteException
        {
            SqliteErrorCode: SqliteConstraint,
            SqliteExtendedErrorCode: SqliteConstraintUnique or SqliteConstraintPrimaryKey,
        };

    private sealed class Transaction(IDbContextTransaction transaction) : IUnitOfWorkTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken) => transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}

internal sealed class UnitOfWorkFactory(IDbContextFactory<ApplicationDbContext> contextFactory) : IUnitOfWorkFactory
{
    public IUnitOfWork Create() => new UnitOfWork(contextFactory.CreateDbContext());
}
