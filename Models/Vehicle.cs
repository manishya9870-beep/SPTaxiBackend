using System.ComponentModel.DataAnnotations;

namespace TaxiBackend.Models
{
    public class Vehicle
    {
        public Guid Id { get; set; }
        [Required]
        public string PlateNumber { get; set; } = null!;
        public string? Model { get; set; }
        public int Capacity { get; set; }
        public string? Status { get; set; }
    }
}