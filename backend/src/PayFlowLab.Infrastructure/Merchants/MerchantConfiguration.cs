using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Merchants;

namespace PayFlowLab.Infrastructure.Merchants;

/// <summary>The Merchants module owns the "merchants" schema (ADR-001). No foreign keys to other modules.</summary>
internal sealed class MerchantConfiguration : IEntityTypeConfiguration<Merchant>
{
    public const string Schema = "merchants";
    public const string ConcurrencyTokenProperty = "Version";

    public void Configure(EntityTypeBuilder<Merchant> builder)
    {
        builder.ToTable("merchants", Schema);

        builder.HasKey(m => m.Id).HasName("pk_merchants");
        builder.Property(m => m.Id).HasColumnName("merchant_id").ValueGeneratedNever();

        builder.Property(m => m.Name).HasColumnName("name").HasMaxLength(Merchant.MaxNameLength);
        builder.Property(m => m.CountryCode).HasColumnName("country_code").HasMaxLength(2).IsFixedLength();
        builder.Property(m => m.DefaultCurrency).HasColumnName("default_currency")
            .HasConversion(c => c.Code, code => Currency.Create(code))
            .HasMaxLength(3).IsFixedLength();
        builder.Property(m => m.MerchantCategoryCode).HasColumnName("merchant_category_code")
            .HasMaxLength(4).IsFixedLength();
        builder.Property(m => m.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(16);
        builder.Property(m => m.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.Property(m => m.UpdatedAtUtc).HasColumnName("updated_at_utc");

        builder.Ignore(m => m.IsActive);

        // PostgreSQL's xmin system column as an optimistic concurrency token: concurrent updates of
        // the same merchant are detected instead of silently overwriting each other.
        builder.Property<uint>(ConcurrencyTokenProperty).HasColumnName("xmin").IsRowVersion();

        // Keyset paging, newest first.
        builder.HasIndex(m => new { m.CreatedAtUtc, m.Id }).HasDatabaseName("ix_merchants_created_at_utc_merchant_id");
        builder.HasIndex(m => m.Status).HasDatabaseName("ix_merchants_status");
    }
}
