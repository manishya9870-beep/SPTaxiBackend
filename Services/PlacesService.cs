using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using TaxiBackend.DTOs;

namespace TaxiBackend.Services
{
    public class PlacesService : IPlacesService
    {
        private const string NominatimBase = "https://nominatim.openstreetmap.org/";
        private readonly HttpClient _http;

        public PlacesService(HttpClient http)
        {
            _http = http;
            if (!_http.DefaultRequestHeaders.UserAgent.Any())
            {
                _http.DefaultRequestHeaders.UserAgent.Add(
                    new ProductInfoHeaderValue("TaxiBackend", "1.0"));
            }
            _http.DefaultRequestHeaders.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
        }

        public async Task<IReadOnlyList<PlaceSuggestionDto>> SearchAsync(
            string query,
            double? nearLatitude = null,
            double? nearLongitude = null,
            int limit = 8,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(query) || query.Trim().Length < 2)
            {
                return Array.Empty<PlaceSuggestionDto>();
            }

            var boundedLimit = Math.Clamp(limit, 1, 10);
            var url =
                $"{NominatimBase}search?format=json&addressdetails=1&limit={boundedLimit}" +
                $"&countrycodes=in&q={Uri.EscapeDataString(query.Trim())}";

            if (nearLatitude.HasValue && nearLongitude.HasValue)
            {
                var lat = nearLatitude.Value.ToString(CultureInfo.InvariantCulture);
                var lng = nearLongitude.Value.ToString(CultureInfo.InvariantCulture);
                url += $"&viewbox={lng},{lat},{lng},{lat}&bounded=0";
            }

            using var response = await _http.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return Array.Empty<PlaceSuggestionDto>();
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<PlaceSuggestionDto>();
            }

            var results = new List<PlaceSuggestionDto>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (!TryReadCoordinate(item, out var latitude, out var longitude))
                {
                    continue;
                }

                var displayName = item.TryGetProperty("display_name", out var displayProp)
                    ? displayProp.GetString() ?? string.Empty
                    : string.Empty;

                if (string.IsNullOrWhiteSpace(displayName))
                {
                    continue;
                }

                var label = BuildLabel(item, displayName);
                results.Add(new PlaceSuggestionDto(label, displayName, latitude, longitude));
            }

            return results;
        }

        public async Task<string?> ReverseGeocodeAsync(
            double latitude,
            double longitude,
            CancellationToken cancellationToken = default)
        {
            var lat = latitude.ToString(CultureInfo.InvariantCulture);
            var lng = longitude.ToString(CultureInfo.InvariantCulture);
            var url =
                $"{NominatimBase}reverse?format=json&addressdetails=1&lat={lat}&lon={lng}";

            using var response = await _http.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            var root = document.RootElement;
            var displayName = root.TryGetProperty("display_name", out var displayProp)
                ? displayProp.GetString()
                : null;

            if (root.TryGetProperty("address", out var address))
            {
                var shortLabel = BuildLabel(root, displayName ?? string.Empty);
                if (!string.IsNullOrWhiteSpace(shortLabel))
                {
                    return shortLabel;
                }
            }

            return string.IsNullOrWhiteSpace(displayName) ? null : displayName;
        }

        private static bool TryReadCoordinate(JsonElement item, out double latitude, out double longitude)
        {
            latitude = 0;
            longitude = 0;

            if (!item.TryGetProperty("lat", out var latProp) ||
                !item.TryGetProperty("lon", out var lonProp))
            {
                return false;
            }

            var latText = latProp.ValueKind == JsonValueKind.String
                ? latProp.GetString()
                : latProp.GetRawText();
            var lonText = lonProp.ValueKind == JsonValueKind.String
                ? lonProp.GetString()
                : lonProp.GetRawText();

            return double.TryParse(latText, NumberStyles.Float, CultureInfo.InvariantCulture, out latitude) &&
                   double.TryParse(lonText, NumberStyles.Float, CultureInfo.InvariantCulture, out longitude);
        }

        private static string BuildLabel(JsonElement item, string fallback)
        {
            if (!item.TryGetProperty("address", out var address))
            {
                return ShortenDisplayName(fallback);
            }

            var parts = new List<string>();
            foreach (var key in new[] { "neighbourhood", "suburb", "city_district", "town", "city", "state_district", "state" })
            {
                if (address.TryGetProperty(key, out var value))
                {
                    var text = value.GetString();
                    if (!string.IsNullOrWhiteSpace(text) && !parts.Contains(text, StringComparer.OrdinalIgnoreCase))
                    {
                        parts.Add(text);
                    }
                }
            }

            if (parts.Count > 0)
            {
                return string.Join(", ", parts.Take(3));
            }

            return ShortenDisplayName(fallback);
        }

        private static string ShortenDisplayName(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
            {
                return string.Empty;
            }

            var segments = displayName.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            return segments.Length <= 3
                ? displayName
                : string.Join(", ", segments.Take(3));
        }
    }
}
