using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Wallet.API.Domain.Entities;

namespace Wallet.API.Infrastructure.Persistence;

public class WalletDbContext(DbContextOptions<WalletDbContext> options) : DbContext(options)
{
    public DbSet<Domain.Entities.Wallet> Wallets => Set<Domain.Entities.Wallet>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Tự động quét tất cả các file IEntityTypeConfiguration trong assembly
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}