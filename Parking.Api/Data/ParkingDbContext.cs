using Microsoft.EntityFrameworkCore;
using Parking.Api.Entities;

namespace Parking.Api.Data;

public class ParkingDbContext : DbContext
{
    public ParkingDbContext(DbContextOptions<ParkingDbContext> options) : base(options)
    {
    }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Zone> Zones => Set<Zone>();
    public DbSet<ParkingOrder> Orders => Set<ParkingOrder>();
    public DbSet<ParkingSession> Sessions => Set<ParkingSession>();
    public DbSet<SessionStatusHistory> SessionStatusHistory => Set<SessionStatusHistory>();

    // All dates are saved in UTC. This tells EF to mark them as UTC when reading,
    // so the API returns e.g. "2026-11-22T11:18:53Z" and the browser shows the right local time.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    private class UtcDateTimeConverter : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>
    {
        public UtcDateTimeConverter()
            : base(toDb => toDb, fromDb => DateTime.SpecifyKind(fromDb, DateTimeKind.Utc))
        {
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(e =>
        {
            e.ToTable("AppUsers");
            e.Property(x => x.Email).HasMaxLength(200);
            e.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Vehicle>(e =>
        {
            e.Property(x => x.PlateNumber).HasMaxLength(20);
            e.HasIndex(x => new { x.UserId, x.PlateNumber }).IsUnique();
            e.HasOne(x => x.User).WithMany(u => u.Vehicles).HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<Zone>(e =>
        {
            e.Property(x => x.PricePerHour).HasPrecision(18, 2);
            e.HasData(SeedZones());
        });

        modelBuilder.Entity<ParkingOrder>(e =>
        {
            e.ToTable("ParkingOrders");
            e.Property(x => x.Type).HasConversion<string>();

            // Concurrency token: UPDATE ... WHERE Id = @id AND Status = @oldStatus,
            // so two requests can't both change the same status.
            e.Property(x => x.Status).HasConversion<string>().IsConcurrencyToken();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.HasIndex(x => x.MerchantOrderId).IsUnique();

            // Only one extension in progress per session.
            e.HasIndex(x => x.SessionId)
                .IsUnique()
                .HasFilter("[Type] = 'EXTENSION' AND [Status] IN ('CREATED', 'PENDING')");

            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Zone).WithMany().HasForeignKey(x => x.ZoneId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Session).WithMany(s => s.Orders).HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ParkingSession>(e =>
        {
            e.ToTable("ParkingSessions");
            e.Property(x => x.Status).HasConversion<string>().IsConcurrencyToken();

            // A vehicle can have only one active session.
            e.HasIndex(x => x.VehicleId)
                .IsUnique()
                .HasFilter("[Status] = 'ACTIVE'");

            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Vehicle).WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Zone).WithMany().HasForeignKey(x => x.ZoneId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SessionStatusHistory>(e =>
        {
            e.ToTable("SessionStatusHistory");
            e.HasOne(x => x.Session).WithMany(s => s.History).HasForeignKey(x => x.SessionId);
        });
    }

    // Starting zones. There is no admin page, so zones are added here.
    private static Zone[] SeedZones() =>
    [
        new Zone
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Name = "Zona 0 - Centar",
            Address = "Trg slobode, Novi Sad",
            PricePerHour = 120, Currency = "RSD",
            MinMinutes = 15, MaxMinutes = 60,
            ChargeFrom = new TimeOnly(7, 0), ChargeTo = new TimeOnly(21, 0),
            ExtensionAllowed = false, MaxExtensions = 0
        },
        new Zone
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Name = "Zona 1",
            Address = "Bulevar oslobodjenja, Novi Sad",
            PricePerHour = 80, Currency = "RSD",
            MinMinutes = 30, MaxMinutes = 120,
            ChargeFrom = new TimeOnly(7, 0), ChargeTo = new TimeOnly(21, 0),
            ExtensionAllowed = true, MaxExtensions = 2
        },
        new Zone
        {
            Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
            Name = "Zona 2 - Liman",
            Address = "Liman, Novi Sad",
            PricePerHour = 50, Currency = "RSD",
            MinMinutes = 30, MaxMinutes = 180,
            ChargeFrom = new TimeOnly(7, 0), ChargeTo = new TimeOnly(19, 0),
            ExtensionAllowed = true, MaxExtensions = 3
        },
        new Zone
        {
            Id = Guid.Parse("44444444-4444-4444-4444-444444444444"),
            Name = "Garaza Spens",
            Address = "Sutjeska 2, Novi Sad",
            PricePerHour = 1, Currency = "EUR",
            MinMinutes = 30, MaxMinutes = 480,
            ChargeFrom = new TimeOnly(0, 0), ChargeTo = new TimeOnly(23, 59),
            ExtensionAllowed = true, MaxExtensions = 5
        }
    ];
}
