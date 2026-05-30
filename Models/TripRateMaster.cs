using System.ComponentModel.DataAnnotations;

namespace TaxiBackend.Models
{
    public class TripRateMaster
    {
        public Guid Id { get; set; }

        [Required]
        [MaxLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(40)]
        public string VehicleType { get; set; } = "mini";

        [Required]
        [MaxLength(40)]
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
        public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;
        public DateTime? EffectiveTo { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
