using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Wallet.API.Domain.Entities;

namespace Wallet.API.Infrastructure.Persistence.Configurations;

public class WalletConfiguration : IEntityTypeConfiguration<Domain.Entities.Wallet>
{
    public void Configure(EntityTypeBuilder<Domain.Entities.Wallet> builder)
    {
        builder.ToTable("wallets");
        builder.HasKey(w => w.Id);

        builder.HasIndex(w => w.UserId).IsUnique();
        builder.Property(w => w.Currency).HasMaxLength(3).IsRequired();
        builder.Property(w => w.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(w => w.AvailableBalance).HasPrecision(18, 2);
        builder.Property(w => w.HeldBalance).HasPrecision(18, 2);
        builder.Property(w => w.RowVersion).IsRowVersion();

        builder.HasMany(w => w.LedgerEntries)
               .WithOne()
               .HasForeignKey(e => e.WalletId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}