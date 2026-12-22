using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Psp.Api.Entities;

namespace Psp.Api.Data;

public class PspDbContext : DbContext
{
    public PspDbContext(DbContextOptions<PspDbContext> options) : base(options)
    {
    }

    public DbSet<Client> Clients => Set<Client>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<ClientPaymentMethod> ClientPaymentMethods => Set<ClientPaymentMethod>();
    public DbSet<PaymentTransaction> Transactions => Set<PaymentTransaction>();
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
        modelBuilder.Entity<Client>(e =>
        {
            e.Property(x => x.MerchantId).HasMaxLength(100);
            e.HasIndex(x => x.MerchantId).IsUnique();
        });

        modelBuilder.Entity<PaymentMethod>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.HasIndex(x => x.Code).IsUnique();
            e.HasData(
                new PaymentMethod { Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001"), Code = "CARD", Name = "Payment card" },
                new PaymentMethod { Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002"), Code = "QR", Name = "QR code" });
        });

        modelBuilder.Entity<ClientPaymentMethod>(e =>
        {
            e.HasKey(x => new { x.ClientId, x.PaymentMethodId });
            e.HasOne(x => x.Client).WithMany(c => c.PaymentMethods).HasForeignKey(x => x.ClientId);
            e.HasOne(x => x.PaymentMethod).WithMany().HasForeignKey(x => x.PaymentMethodId);
        });

        modelBuilder.Entity<PaymentTransaction>(e =>
        {
            e.ToTable("PaymentTransactions");
            e.Property(x => x.Amount).HasPrecision(18, 2);
            // Concurrency token: UPDATE ... WHERE Id = @id AND Status = @oldStatus,
            // so two requests can't both change the same status.
            e.Property(x => x.Status).HasConversion<string>().IsConcurrencyToken();

            // The same order can't create two transactions (e.g. double click on Pay).
            e.HasIndex(x => new { x.ClientId, x.MerchantOrderId }).IsUnique();

            e.HasOne(x => x.Client).WithMany().HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PaymentMethod).WithMany().HasForeignKey(x => x.PaymentMethodId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
