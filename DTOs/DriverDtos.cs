using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using TaxiBackend.Models;

namespace TaxiBackend.DTOs
{
    public class DriverRegisterFormRequest
    {
        [Required]
        public string Name { get; set; } = null!;

        [Required]
        public string Phone { get; set; } = null!;

        [Required]
        public string LicenseNumber { get; set; } = null!;

        [Required]
        public string VehicleNumber { get; set; } = null!;

        [Required]
        public string VehicleType { get; set; } = null!;

        [Required]
        public string Password { get; set; } = null!;

        public IFormFile? Aadhaar { get; set; }
        public IFormFile? DrivingLicense { get; set; }
        public IFormFile? RcBook { get; set; }
        public IFormFile? Insurance { get; set; }
    }

    public class DriverRegisterRequest
    {
        [Required]
        public string Name { get; set; } = null!;

        [Required]
        public string Phone { get; set; } = null!;

        [Required]
        public string LicenseNumber { get; set; } = null!;

        [Required]
        public string VehicleNumber { get; set; } = null!;

        [Required]
        public string VehicleType { get; set; } = null!;
    }

    public class DriverLoginRequest
    {
        [Required]
        public string Phone { get; set; } = null!;

        [Required]
        public string Password { get; set; } = null!;
    }

    public record DriverAuthResponse(
        Guid DriverId,
        string Name,
        string Phone,
        string? VehicleNumber,
        string? VehicleType,
        DriverRegistrationStatus RegistrationStatus,
        string Message,
        string? AccessToken = null,
        string? RefreshToken = null,
        DateTime? ExpiresAt = null,
        decimal? Earnings = null
    );
}
