using TaxiBackend.Models;

namespace TaxiBackend.Services
{
    public interface IDriverDocumentStorage
    {
        Task<DriverDocument> SaveAsync(Guid driverId, string documentType, IFormFile file, CancellationToken cancellationToken = default);
    }

    public class DriverDocumentStorage : IDriverDocumentStorage
    {
        private readonly IWebHostEnvironment _env;
        private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/jpeg",
            "image/jpg",
            "image/png",
            "image/webp",
            "application/pdf"
        };

        private const long MaxFileSizeBytes = 5 * 1024 * 1024;

        public DriverDocumentStorage(IWebHostEnvironment env)
        {
            _env = env;
        }

        public async Task<DriverDocument> SaveAsync(
            Guid driverId,
            string documentType,
            IFormFile file,
            CancellationToken cancellationToken = default)
        {
            if (file == null || file.Length == 0)
            {
                throw new InvalidOperationException($"{documentType} file is required");
            }

            if (file.Length > MaxFileSizeBytes)
            {
                throw new InvalidOperationException($"{documentType} must be 5 MB or smaller");
            }

            var contentType = ResolveContentType(file);
            if (contentType == null)
            {
                throw new InvalidOperationException($"{documentType} must be JPG, PNG, WEBP, or PDF");
            }

            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension))
            {
                extension = contentType.Contains("pdf", StringComparison.OrdinalIgnoreCase) ? ".pdf" : ".jpg";
            }

            var uploadsRoot = Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), "uploads", "drivers", driverId.ToString());
            Directory.CreateDirectory(uploadsRoot);

            var storedName = $"{documentType}_{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
            var fullPath = Path.Combine(uploadsRoot, storedName);

            await using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream, cancellationToken);
            }

            return new DriverDocument
            {
                Id = Guid.NewGuid(),
                DriverId = driverId,
                DocumentType = documentType,
                FileName = storedName,
                ContentType = contentType,
                FileSizeBytes = file.Length,
                UploadedAt = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Mobile clients often send application/octet-stream even for JPG uploads.
        /// Accept known MIME types, or infer from the file extension.
        /// </summary>
        private static string? ResolveContentType(IFormFile file)
        {
            var reported = (file.ContentType ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(reported) &&
                !reported.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase) &&
                AllowedContentTypes.Contains(reported))
            {
                return reported;
            }

            var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                ".pdf" => "application/pdf",
                _ => null
            };
        }
    }
}
