using Bank.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Bank.Api.Data;

public class BankDbContext : DbContext
{
    public BankDbContext(DbContextOptions<BankDbContext> options) : base(options)
    {
    }

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Merchant> Merchants => Set<Merchant>();
    public DbSet<PaymentRequest> PaymentRequests => Set<PaymentRequest>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // All dates are saved in UTC. This marks them as UTC when they are read.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    private class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcDateTimeConverter()
            : base(toDb => toDb, fromDb => DateTime.SpecifyKind(fromDb, DateTimeKind.Utc))
        {
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(e =>
        {
            e.Property(x => x.Username).HasMaxLength(100);
            e.Property(x => x.AccountNumber).HasMaxLength(18);
            e.Property(x => x.Balance).HasPrecision(18, 2);
            e.Property(x => x.Reserved).HasPrecision(18, 2);
            e.HasIndex(x => x.Username).IsUnique();
            e.HasIndex(x => x.AccountNumber).IsUnique();
        });

        modelBuilder.Entity<AuditLog>(e =>
        {
            e.Property(x => x.Action).HasMaxLength(50);
            e.Property(x => x.Actor).HasMaxLength(100);
            e.Property(x => x.IpAddress).HasMaxLength(45);
            e.Property(x => x.Details).HasMaxLength(500);
        });

        modelBuilder.Entity<Card>(e =>
        {
            e.Property(x => x.PanHash).HasMaxLength(64);
            e.HasIndex(x => x.PanHash).IsUnique();
            e.HasOne(x => x.Account).WithMany(a => a.Cards).HasForeignKey(x => x.AccountId);
        });

        modelBuilder.Entity<Merchant>(e =>
        {
            e.Property(x => x.BankMerchantId).HasMaxLength(100);
            e.HasIndex(x => x.BankMerchantId).IsUnique();

            // One merchant per account.
            e.HasIndex(x => x.AccountId).IsUnique();
            e.HasOne(x => x.Account).WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentRequest>(e =>
        {
            e.HasKey(x => x.PaymentId);
            e.Property(x => x.Stan).HasMaxLength(20);
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Type).HasConversion<string>();
            e.Property(x => x.Status).HasConversion<string>();
            e.Property(x => x.GlobalTransactionId).HasMaxLength(100);
            e.Property(x => x.AmountRsd).HasPrecision(18, 2);
            e.Property(x => x.ExchangeRate).HasPrecision(18, 4);
            e.Property(x => x.QrReference).HasMaxLength(25);

            // The mobile app finds the QR payment by its reference.
            e.HasIndex(x => x.QrReference).IsUnique().HasFilter("[QrReference] IS NOT NULL");

            // The PSP finds a payment by MERCHANT_ID + STAN + PSP_TIMESTAMP.
            e.HasIndex(x => new { x.MerchantId, x.Stan, x.PspTimestamp }).IsUnique();

            // Unique only when it has a value, so many unpaid requests can exist.
            e.HasIndex(x => x.GlobalTransactionId).IsUnique().HasFilter("[GlobalTransactionId] IS NOT NULL");

            e.HasOne(x => x.Merchant).WithMany().HasForeignKey(x => x.MerchantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PayerAccount).WithMany().HasForeignKey(x => x.PayerAccountId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
