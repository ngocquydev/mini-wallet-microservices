using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Wallet.API.Infrastructure.Persistence;

public sealed class WalletCreationRecord
{
    public string Scope { get; set; } = "CreateWallet";
    public string Key { get; set; } = string.Empty;
    public string RequestHash { get; set; } = string.Empty;
    public Guid WalletId { get; set; }
    public string ResponseJson { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public sealed class WalletCreationRecordConfiguration : IEntityTypeConfiguration<WalletCreationRecord>
{
    public void Configure(EntityTypeBuilder<WalletCreationRecord> builder)
    {
        builder.ToTable("wallet_creation_requests");
        builder.HasKey(x => new { x.Scope, x.Key }).HasName("PK_wallet_creation_requests");
        builder.Property(x => x.Scope).HasMaxLength(50);
        builder.Property(x => x.Key).HasMaxLength(128);
        builder.Property(x => x.RequestHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.ResponseJson).IsRequired();
        builder.HasOne<Domain.Entities.Wallet>().WithMany().HasForeignKey(x => x.WalletId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
