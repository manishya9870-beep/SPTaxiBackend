using System.ComponentModel.DataAnnotations;

namespace TaxiBackend.Models
{
    public class Driver
    {
        public Guid Id { get; set; }
        [Required]
        public string Name { get; set; } = null!;
        [Required]
        public string Phone { get; set; } = null!;
        [Required]
        public string LicenseNumber { get; set; } = null!;
        public Guid? VehicleId { get; set; }
        public DriverStatus Status { get; set; } = DriverStatus.Offline;
        public decimal Earnings { get; set; } = 0;
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public DateTime? LastLocationUpdate { get; set; }
        public DriverRegistrationStatus RegistrationStatus { get; set; } = DriverRegistrationStatus.Approved;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public byte[]? PasswordHash { get; set; }
        public byte[]? PasswordSalt { get; set; }
    }

    public enum DriverStatus
    {
        Available,
        Busy,
        Offline
    }

    public enum DriverRegistrationStatus
    {
        UnderReview,
        Approved,
        Rejected
    }
}