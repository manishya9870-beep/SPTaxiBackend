using System.ComponentModel.DataAnnotations;

namespace TaxiBackend.DTOs
{
    public class BookingCreateRequest
    {
        [Required]
        public Guid CustomerId { get; set; }

        public string? PickupLocation { get; set; }

        public string? DropoffLocation { get; set; }

        public string? VehicleType { get; set; }

        public string? RideType { get; set; }

        public double? PickupLatitude { get; set; }
        public double? PickupLongitude { get; set; }
        public double? DropoffLatitude { get; set; }
        public double? DropoffLongitude { get; set; }

        public DateTime? ScheduledAt { get; set; }
    }

    public class BookingEstimateRequest
    {
        [Required]
        public string PickupLocation { get; set; } = null!;

        [Required]
        public string DropoffLocation { get; set; } = null!;

        [Required]
        public string VehicleType { get; set; } = null!;

        public double? PickupLatitude { get; set; }
        public double? PickupLongitude { get; set; }
        public double? DropoffLatitude { get; set; }
        public double? DropoffLongitude { get; set; }
    }

    public class CustomerBookingRequest
    {
        [Required]
        public string PickupLocation { get; set; } = null!;

        [Required]
        public string DropoffLocation { get; set; } = null!;

        [Required]
        public string VehicleType { get; set; } = null!;

        public double? PickupLatitude { get; set; }
        public double? PickupLongitude { get; set; }
        public double? DropoffLatitude { get; set; }
        public double? DropoffLongitude { get; set; }
    }

    public record BookingEstimateResponse(
        string PickupLocation,
        string DropoffLocation,
        string VehicleType,
        double PickupLatitude,
        double PickupLongitude,
        double DropoffLatitude,
        double DropoffLongitude,
        int DistanceKm,
        int DurationMinutes,
        int PickupEtaMinutes,
        decimal Fare
    );

    public record CustomerBookingHistoryItemResponse(
        Guid Id,
        string? PickupLocation,
        string? DropoffLocation,
        string? VehicleType,
        decimal Fare,
        string Status,
        DateTime CreatedAt,
        bool IsActive
    );

    public record CustomerBookingHistoryResponse(
        CustomerBookingHistoryItemResponse? ActiveBooking,
        List<CustomerBookingHistoryItemResponse> Items
    );

    public record BookingLiveResponse(
        Guid Id,
        string? PickupLocation,
        string? DropoffLocation,
        string? VehicleType,
        Guid? AppliedTripRateId,
        int DistanceKm,
        int DurationMinutes,
        int PickupEtaMinutes,
        decimal Fare,
        string Status,
        double PickupLatitude,
        double PickupLongitude,
        double DropoffLatitude,
        double DropoffLongitude,
        Guid? DriverId,
        string? DriverName,
        double? DriverLatitude,
        double? DriverLongitude,
        double? DriverToPickupDistanceKm,
        int? DriverToPickupMinutes,
        double? DriverToDropDistanceKm,
        int? DriverToDropMinutes,
        string? TripOtp,
        bool ShowTripOtp,
        bool DriverReachedCustomer,
        bool TripStarted,
        bool TripCompleted,
        DateTime CreatedAt
    );
}
