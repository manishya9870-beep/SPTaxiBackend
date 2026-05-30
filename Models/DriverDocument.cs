using System.ComponentModel.DataAnnotations;

namespace TaxiBackend.Models
{
    public class DriverDocument
    {
        public Guid Id { get; set; }

        public Guid DriverId { get; set; }

        [Required]
        public string DocumentType { get; set; } = null!;

        [Required]
        public string FileName { get; set; } = null!;

        public string? ContentType { get; set; }

        public long FileSizeBytes { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    }
}
