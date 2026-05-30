using Microsoft.EntityFrameworkCore;
using TaxiBackend.Data;
using TaxiBackend.Models;
using TaxiBackend.Seed;
using TaxiBackend.Services;

namespace TaxiBackend
{
    public class SeedData
    {
        private readonly AppDbContext _db;

        public SeedData(AppDbContext db)
        {
            _db = db;
        }

        public async Task InitializeAsync()
        {
            await _db.Database.MigrateAsync();

            if (!await _db.Users.AnyAsync(u => u.Email == "admin@example.com"))
            {
                CreatePasswordHash("P@ssw0rd!", out byte[] hash, out byte[] salt);
                var admin = new User
                {
                    Id = Guid.NewGuid(),
                    Email = "admin@example.com",
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    Role = "Admin"
                };
                _db.Users.Add(admin);
                await _db.SaveChangesAsync();
            }

            await EnsureVehicleTypeMastersAsync();
            await EnsureTripRatesAsync();

            if (!await _db.Drivers.AnyAsync())
            {
                PasswordHasher.CreateHash("Driver@123", out byte[] hash, out byte[] salt);
                var drivers = new List<Driver>
                {
                    new Driver { Id = Guid.NewGuid(), Name = "Suresh Kumar", Phone = "8433612129", LicenseNumber = "MH-01-2023-001", Status = DriverStatus.Available, RegistrationStatus = DriverRegistrationStatus.Approved, Earnings = 0, CreatedAt = DateTime.UtcNow, PasswordHash = hash, PasswordSalt = salt },
                    new Driver { Id = Guid.NewGuid(), Name = "Amit Singh", Phone = "9876543210", LicenseNumber = "MH-01-2023-002", Status = DriverStatus.Available, RegistrationStatus = DriverRegistrationStatus.Approved, Earnings = 0, CreatedAt = DateTime.UtcNow, PasswordHash = hash, PasswordSalt = salt }
                };
                _db.Drivers.AddRange(drivers);
                await _db.SaveChangesAsync();
            }

            var driversWithoutPassword = await _db.Drivers
                .Where(d => d.PasswordHash == null || d.PasswordSalt == null)
                .ToListAsync();
            if (driversWithoutPassword.Count > 0)
            {
                PasswordHasher.CreateHash("Driver@123", out byte[] hash, out byte[] salt);
                foreach (var driver in driversWithoutPassword)
                {
                    driver.PasswordHash = hash;
                    driver.PasswordSalt = salt;
                }
                await _db.SaveChangesAsync();
            }
        }

        private async Task EnsureVehicleTypeMastersAsync()
        {
            var now = DateTime.UtcNow;
            var templates = TripRateSeedTemplates.BuildVehicleMasters(now);
            var existingKeys = await _db.VehicleTypeMasters
                .Select(v => v.Key)
                .ToListAsync();
            var existingSet = existingKeys.ToHashSet(StringComparer.OrdinalIgnoreCase);

            var missing = templates
                .Where(v => !existingSet.Contains(v.Key))
                .ToList();

            if (missing.Count == 0)
            {
                return;
            }

            _db.VehicleTypeMasters.AddRange(missing);
            await _db.SaveChangesAsync();
        }

        private async Task EnsureTripRatesAsync()
        {
            var now = DateTime.UtcNow;
            var templates = TripRateSeedTemplates.BuildAll(now);
            var existingKeys = await _db.TripRateMasters
                .Select(rate => rate.VehicleType + "|" + rate.RideType)
                .ToListAsync();
            var existingSet = existingKeys.ToHashSet(StringComparer.OrdinalIgnoreCase);

            var missing = templates
                .Where(rate => !existingSet.Contains(rate.VehicleType + "|" + rate.RideType))
                .ToList();

            if (missing.Count == 0)
            {
                return;
            }

            _db.TripRateMasters.AddRange(missing);
            await _db.SaveChangesAsync();
        }

        private static void CreatePasswordHash(string password, out byte[] passwordHash, out byte[] passwordSalt)
        {
            PasswordHasher.CreateHash(password, out passwordHash, out passwordSalt);
        }
    }
}
