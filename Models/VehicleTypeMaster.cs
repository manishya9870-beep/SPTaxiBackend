using System.ComponentModel.DataAnnotations;

namespace TaxiBackend.Models
{
    /// <summary>Vehicle catalog row (admin dropdown + customer labels).</summary>
    public class VehicleTypeMaster
    {
        public Guid Id { get; set; }

        [Required]
        [MaxLength(40)]
        public string Key { get; set; } = string.Empty;

        [Required]
        [MaxLength(120)]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>Grouping key: bike, auto, hatchback, truck, container, special, coldchain.</summary>
        [Required]
        [MaxLength(40)]
        public string Category { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string UseCase { get; set; } = string.Empty;

        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
