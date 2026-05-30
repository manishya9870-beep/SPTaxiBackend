using TaxiBackend.DTOs;

namespace TaxiBackend.Services
{
    public interface IPlacesService
    {
        Task<IReadOnlyList<PlaceSuggestionDto>> SearchAsync(
            string query,
            double? nearLatitude = null,
            double? nearLongitude = null,
            int limit = 8,
            CancellationToken cancellationToken = default);

        Task<string?> ReverseGeocodeAsync(
            double latitude,
            double longitude,
            CancellationToken cancellationToken = default);
    }
}
