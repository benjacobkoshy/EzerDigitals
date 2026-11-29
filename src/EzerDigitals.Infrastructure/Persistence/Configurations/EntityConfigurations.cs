using EzerDigitals.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EzerDigitals.Infrastructure.Persistence.Configurations;

// Money columns are configured as decimal(18,2). SQLite stores them as TEXT, which keeps them exact,
// so totals are summed in .NET rather than in SQL. Enums are stored by name so the data stays readable.

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");
        builder.Property(c => c.CustomerCode).HasMaxLength(FieldLengths.Code).IsRequired();
        builder.Property(c => c.Name).HasMaxLength(FieldLengths.Name).IsRequired();
        builder.Property(c => c.MobileNumber).HasMaxLength(FieldLengths.MobileNumber).IsRequired();
        builder.Property(c => c.AlternateMobileNumber).HasMaxLength(FieldLengths.MobileNumber);
        builder.Property(c => c.Address).HasMaxLength(FieldLengths.Address);

        builder.HasIndex(c => c.CustomerCode).IsUnique();
        builder.HasIndex(c => c.MobileNumber).IsUnique();
        builder.HasIndex(c => c.Name);
    }
}

internal sealed class TechnicianJobConfiguration : IEntityTypeConfiguration<TechnicianJob>
{
    public void Configure(EntityTypeBuilder<TechnicianJob> builder)
    {
        builder.ToTable("TechnicianJobs");
        builder.Property(j => j.JobNumber).HasMaxLength(FieldLengths.Code).IsRequired();
        builder.Property(j => j.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(j => j.DeviceCategory).HasMaxLength(FieldLengths.DeviceField);
        builder.Property(j => j.Brand).HasMaxLength(FieldLengths.DeviceField);
        builder.Property(j => j.Model).HasMaxLength(FieldLengths.DeviceField);
        builder.Property(j => j.SerialNumber).HasMaxLength(FieldLengths.SerialNumber);
        builder.Property(j => j.ProblemReported).HasMaxLength(FieldLengths.ProblemReported).IsRequired();
        builder.Property(j => j.ServiceNotes).HasMaxLength(FieldLengths.ServiceNotes);
        builder.Ignore(j => j.PartsTotal);

        builder.HasOne(j => j.Customer)
            .WithMany(c => c.Jobs)
            .HasForeignKey(j => j.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(j => j.Parts)
            .WithOne()
            .HasForeignKey(p => p.TechnicianJobId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(j => j.JobNumber).IsUnique();
        builder.HasIndex(j => j.JobDate);
        builder.HasIndex(j => j.Status);
    }
}

internal sealed class JobPartConfiguration : IEntityTypeConfiguration<JobPart>
{
    public void Configure(EntityTypeBuilder<JobPart> builder)
    {
        builder.ToTable("JobParts");
        builder.Property(p => p.PartCode).HasMaxLength(FieldLengths.Code);
        builder.Property(p => p.PartName).HasMaxLength(FieldLengths.Name).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(FieldLengths.PartDescription);
        builder.Property(p => p.UnitPrice).HasPrecision(18, 2);
        builder.Ignore(p => p.LineTotal);
        builder.ToTable(t => t.HasCheckConstraint("CK_JobParts_Quantity", "\"Quantity\" > 0"));
    }
}

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");
        builder.Property(i => i.InvoiceNumber).HasMaxLength(FieldLengths.Code);
        builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(i => i.PaymentStatus).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(i => i.LabourCharge).HasPrecision(18, 2);
        builder.Property(i => i.SubTotal).HasPrecision(18, 2);
        builder.Property(i => i.Discount).HasPrecision(18, 2);
        builder.Property(i => i.TaxRate).HasPrecision(5, 2);
        builder.Property(i => i.TaxAmount).HasPrecision(18, 2);
        builder.Property(i => i.GrandTotal).HasPrecision(18, 2);
        builder.Property(i => i.AmountPaid).HasPrecision(18, 2);
        builder.Ignore(i => i.BalanceDue);
        builder.HasIndex(i => i.PaymentStatus);

        builder.HasOne(i => i.Customer)
            .WithMany()
            .HasForeignKey(i => i.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.TechnicianJob)
            .WithMany()
            .HasForeignKey(i => i.TechnicianJobId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(i => i.Lines)
            .WithOne()
            .HasForeignKey(l => l.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(i => i.Payments)
            .WithOne()
            .HasForeignKey(p => p.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // SQLite unique indexes allow many NULLs, so drafts (no number yet) and counter sales (no job) are fine.
        builder.HasIndex(i => i.InvoiceNumber).IsUnique();
        builder.HasIndex(i => i.TechnicianJobId).IsUnique();
        builder.HasIndex(i => i.InvoiceDate);
        builder.HasIndex(i => i.Status);
    }
}

internal sealed class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.ToTable("InvoiceLines");
        builder.Property(l => l.LineType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(l => l.ItemCode).HasMaxLength(FieldLengths.Code);
        builder.Property(l => l.Description).HasMaxLength(FieldLengths.Name).IsRequired();
        builder.Property(l => l.UnitPrice).HasPrecision(18, 2);
        builder.Ignore(l => l.LineTotal);
    }
}

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.Property(p => p.Amount).HasPrecision(18, 2);
        builder.Property(p => p.PaymentMethod).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(p => p.ReferenceNumber).HasMaxLength(FieldLengths.ReferenceNumber);
        builder.HasIndex(p => p.PaymentDate);
    }
}

internal sealed class ShopSettingsConfiguration : IEntityTypeConfiguration<ShopSettings>
{
    public void Configure(EntityTypeBuilder<ShopSettings> builder)
    {
        builder.ToTable("ShopSettings");
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.ShopName).HasMaxLength(FieldLengths.Name).IsRequired();
        builder.Property(s => s.Address).HasMaxLength(FieldLengths.Address);
        builder.Property(s => s.Phone).HasMaxLength(FieldLengths.Phone);
        builder.Property(s => s.Email).HasMaxLength(FieldLengths.Email);
        builder.Property(s => s.Gstin).HasMaxLength(FieldLengths.Gstin);
        builder.Property(s => s.DefaultTaxRate).HasPrecision(5, 2);
        builder.Property(s => s.InvoiceFooter).HasMaxLength(FieldLengths.InvoiceFooter);

        builder.HasData(new ShopSettings
        {
            Id = ShopSettings.SingletonId,
            ShopName = "Ezer Digitals",
            DefaultTaxRate = 18m,
            InvoiceFooter = "Thank you for your business!",
            UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        });
    }
}

internal sealed class NumberSequenceConfiguration : IEntityTypeConfiguration<NumberSequence>
{
    public void Configure(EntityTypeBuilder<NumberSequence> builder)
    {
        builder.ToTable("NumberSequences");
        builder.HasKey(s => s.Name);
        builder.Property(s => s.Name).HasMaxLength(50);
    }
}
