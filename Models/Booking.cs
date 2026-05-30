using System.ComponentModel.DataAnnotations;

namespace TaxiBackend.Models
{
    public class Booking
    {
        public Guid Id { get; set; }
        [Required]
        public Guid CustomerId { get; set; }
        public Guid? DriverId { get; set; }
        public string? PickupLocation { get; set; }
        public string? DropoffLocation { get; set; }
        public double? PickupLatitude { get; set; }
        public double? PickupLongitude { get; set; }
        public double? DropoffLatitude { get; set; }
        public double? DropoffLongitude { get; set; }
        public string? VehicleType { get; set; }
        public Guid? AppliedTripRateId { get; set; }
        public int DistanceKm { get; set; }
        public int DurationMinutes { get; set; }
        public int PickupEtaMinutes { get; set; }
        public string? TripOtp { get; set; }
        public DateTime? DriverReachedAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? ScheduledAt { get; set; }
        public BookingStatus Status { get; set; } = BookingStatus.Pending;
        public decimal Fare { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public enum BookingStatus
    {
        Pending,
        Assigned,
        Enroute,
        DriverReached,
        InProgress,
        Completed,
        Cancelled
    }
}
