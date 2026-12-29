using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.Infrastructure.Persistence.Configurations;

internal sealed class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public const string IdempotencyIndexName = "ux_transactions_merchant_idempotency_key";

    private const int EnumMaxLength = 32;

    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("transactions");

        builder.HasKey(t => t.Id).HasName("pk_transactions");
        builder.Property(t => t.Id).HasColumnName("id").ValueGeneratedNever();

        builder.Property(t => t.Type).HasColumnName("type")
            .HasConversion<string>().HasMaxLength(EnumMaxLength);
        builder.Property(t => t.Status).HasColumnName("status")
            .HasConversion<string>().HasMaxLength(EnumMaxLength);
        builder.Property(t => t.ProcessingOutcome).HasColumnName("processing_outcome")
            .HasConversion<string>().HasMaxLength(EnumMaxLength);

        builder.ComplexProperty(t => t.Amount, money =>
        {
            money.Property(m => m.Amount).HasColumnName("amount").HasPrecision(9, 2);
            money.Property(m => m.Currency).HasColumnName("currency")
                .HasConversion(c => c.Code, code => Currency.Create(code))
                .HasMaxLength(3).IsFixedLength();
        });

        builder.Property(t => t.MerchantId).HasColumnName("merchant_id").HasMaxLength(36);
        builder.Property(t => t.TerminalId).HasColumnName("terminal_id").HasMaxLength(36);

        // Only the masked form is ever stored; FromMasked rejects anything else on read.
        builder.Property(t => t.MaskedPan).HasColumnName("masked_pan")
            .HasConversion(p => p.Value, value => MaskedPan.FromMasked(value))
            .HasMaxLength(MaskedPan.MaxPanLength);

        builder.Property(t => t.MerchantReference).HasColumnName("merchant_reference").HasMaxLength(64);
        builder.Property(t => t.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(64);
        builder.Property(t => t.RequestFingerprint).HasColumnName("request_fingerprint")
            .HasMaxLength(64).IsFixedLength();

        builder.Property<bool>("_authorizationRequested").HasColumnName("authorization_requested");

        builder.ComplexProperty(t => t.AcquirerResponse, response =>
        {
            response.Property(r => r.ResponseCode).HasColumnName("acquirer_response_code").HasMaxLength(8);
            response.Property(r => r.Message).HasColumnName("acquirer_response_message").HasMaxLength(256);
            response.Property(r => r.AuthorizationCode).HasColumnName("acquirer_authorization_code")
                .HasMaxLength(16);
        });

        builder.Property(t => t.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.Property(t => t.CompletedAtUtc).HasColumnName("completed_at_utc");

        // Maps to the PostgreSQL xmin system column (optimistic concurrency).
        builder.Property<uint>("Version").IsRowVersion();

        builder.HasIndex(t => new { t.MerchantId, t.IdempotencyKey })
            .IsUnique()
            .HasFilter("idempotency_key IS NOT NULL")
            .HasDatabaseName(IdempotencyIndexName);

        builder.HasIndex(t => t.CreatedAtUtc).HasDatabaseName("ix_transactions_created_at_utc");

        // Transaction history: one merchant's transactions by date, with the ID for keyset paging (Task 004).
        builder.HasIndex(t => new { t.MerchantId, t.CreatedAtUtc, t.Id })
            .HasDatabaseName("ix_transactions_merchant_id_created_at_utc_id");

        builder.OwnsMany(t => t.Events, events =>
        {
            events.ToTable("transaction_events");
            events.WithOwner().HasForeignKey("TransactionId").HasConstraintName("fk_transaction_events_transactions");
            events.Property<Guid>("TransactionId").HasColumnName("transaction_id");
            events.HasKey("TransactionId", nameof(TransactionEvent.Sequence)).HasName("pk_transaction_events");

            events.Property(e => e.Sequence).HasColumnName("sequence").ValueGeneratedNever();
            events.Property(e => e.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(48);
            events.Property(e => e.OccurredAtUtc).HasColumnName("occurred_at_utc");
            events.Property(e => e.Description).HasColumnName("description").HasMaxLength(512);
        });

        // Events returns a snapshot; EF must read and write the backing list directly.
        builder.Navigation(t => t.Events).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
