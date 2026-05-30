using Microsoft.EntityFrameworkCore;
using TaxiBackend.Models;

namespace TaxiBackend.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Driver> Drivers { get; set; }
        public DbSet<Vehicle> Vehicles { get; set; }
        public DbSet<Booking> Bookings { get; set; }
        public DbSet<TripRateMaster> TripRateMasters { get; set; }
        public DbSet<VehicleTypeMaster> VehicleTypeMasters { get; set; }
        public DbSet<DriverDocument> DriverDocuments { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
            modelBuilder.Entity<Customer>().HasIndex(c => c.Phone).IsUnique();
            modelBuilder.Entity<Driver>().HasIndex(d => d.LicenseNumber).IsUnique();
            modelBuilder.Entity<Vehicle>().HasIndex(v => v.PlateNumber).IsUnique();
            modelBuilder.Entity<TripRateMaster>().HasIndex(r => new { r.VehicleType, r.RideType, r.EffectiveFrom });
            modelBuilder.Entity<VehicleTypeMaster>().HasIndex(v => v.Key).IsUnique();

            modelBuilder.Entity<Booking>().Property(b => b.Status).HasConversion<string>();
            modelBuilder.Entity<Driver>().Property(d => d.Status).HasConversion<string>();
            modelBuilder.Entity<Driver>().Property(d => d.RegistrationStatus).HasConversion<string>();
            modelBuilder.Entity<DriverDocument>().HasIndex(d => new { d.DriverId, d.DocumentType }).IsUnique();
            modelBuilder.Entity<RefreshToken>().HasIndex(r => r.TokenHash).IsUnique();
        }
    }
}
