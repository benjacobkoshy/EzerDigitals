using EzerDigitals.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace EzerDigitals.Infrastructure.Persistence;

/// <summary>
/// EF Core unit of work over the SQLite database. Entity mappings live in
/// <c>Persistence/Configurations</c> as <see cref="IEntityTypeConfiguration{TEntity}"/> classes and
/// are discovered automatically.
/// </summary>
public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<TechnicianJob> TechnicianJobs => Set<TechnicianJob>();

    public DbSet<JobPart> JobParts => Set<JobPart>();

    public DbSet<Invoice> Invoices => Set<Invoice>();

    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();

    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<ShopSettings> ShopSettings => Set<ShopSettings>();

    public DbSet<NumberSequence> NumberSequences => Set<NumberSequence>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
