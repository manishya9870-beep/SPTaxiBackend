using System.ComponentModel.DataAnnotations;

namespace TaxiBackend.DTOs
{
    public class TripRateUpsertRequest
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string VehicleType { get; set; } = "mini";

        public string RideType { get; set; } = "local";
        public decimal BaseFare { get; set; }
        public decimal RatePerKm { get; set; }
        public decimal RatePerMinute { get; set; }
        public decimal MinimumFare { get; set; }
        public decimal WaitingPerMinute { get; set; }
        public decimal PlatformFee { get; set; }
        public decimal CancellationFee { get; set; }
        public decimal NightChargePercent { get; set; }
        public int PickupEtaMinutes { get; set; } = 4;
        public bool IsActive { get; set; } = true;
        public DateTime? EffectiveFrom { get; set; }
        public DateTime? EffectiveTo { get; set; }
    }

    public class TripRatePreviewRequest
    {
        [Required]
        public string PickupLocation { get; set; } = string.Empty;

        [Required]
        public string DropoffLocation { get; set; } = string.Empty;

        [Required]
        public string VehicleType { get; set; } = "mini";

        public string RideType { get; set; } = "local";
        public double? PickupLatitude { get; set; }
        public double? PickupLongitude { get; set; }
        public double? DropoffLatitude { get; set; }
        public double? DropoffLongitude { get; set; }
        public DateTime? TripDateTime { get; set; }
    }

    public record TripRateResponse(
        Guid Id,
        string Name,
        string VehicleType,
        string RideType,
        decimal BaseFare,
        decimal RatePerKm,
        decimal RatePerMinute,
        decimal MinimumFare,
        decimal WaitingPerMinute,
        decimal PlatformFee,
        decimal CancellationFee,
        decimal NightChargePercent,
        int PickupEtaMinutes,
        bool IsActive,
        DateTime EffectiveFrom,
        DateTime? EffectiveTo,
        DateTime CreatedAt,
        DateTime UpdatedAt
    );

    public record TripRatePreviewResponse(
        Guid TripRateId,
        string TripRateName,
        string VehicleType,
        string RideType,
        string PickupLocation,
        string DropoffLocation,
        double PickupLatitude,
        double PickupLongitude,
        double DropoffLatitude,
        double DropoffLongitude,
        int DistanceKm,
        int DurationMinutes,
        int PickupEtaMinutes,
        decimal BaseFare,
        decimal DistanceFare,
        decimal TimeFare,
        decimal PlatformFee,
        decimal NightCharge,
        decimal MinimumFare,
        decimal TotalFare
    );
}
