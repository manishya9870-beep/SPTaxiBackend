using System.Security.Cryptography;
using System.Text;

namespace TaxiBackend.Services
{
    public static class GeoRouteHelper
    {
        private static readonly (string Name, double Lat, double Lng)[] KnownLocations =
        [
            ("airport terminal 2", 19.0990, 72.8740),
            ("andheri west", 19.1364, 72.8270),
            ("andheri east", 19.1136, 72.8697),
            ("bandra west", 19.0596, 72.8295),
            ("bandra east", 19.0607, 72.8407),
            ("powai", 19.1197, 72.9050),
            ("bkc", 19.0679, 72.8695),
            ("thane", 19.2183, 72.9781),
            ("navi mumbai", 19.0330, 73.0297),
            ("lokhandwala", 19.1364, 72.8270),
            ("bandra kurla", 19.0679, 72.8695),
            ("midc", 19.1136, 72.8697),
            ("kalyan", 19.2437, 73.1355),
            ("dombivli", 19.2183, 73.0869),
            ("vashi", 19.0770, 72.9980),
        ];

        public static (double Lat, double Lng) ResolveCoordinate(string location, double? lat = null, double? lng = null)
        {
            if (lat.HasValue && lng.HasValue)
            {
                return (lat.Value, lng.Value);
            }

            var normalized = location.Trim().ToLowerInvariant();
            foreach (var known in KnownLocations)
            {
                if (normalized.Contains(known.Name))
                {
                    return (known.Lat, known.Lng);
                }
            }

            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(normalized));
            var latSeed = BitConverter.ToUInt32(hash, 0) / (double)uint.MaxValue;
            var lngSeed = BitConverter.ToUInt32(hash, 4) / (double)uint.MaxValue;

            var latValue = 19.0000 + (latSeed * 0.2200);
            var lngValue = 72.7800 + (lngSeed * 0.2400);
            return (Math.Round(latValue, 6), Math.Round(lngValue, 6));
        }

        public static double CalculateDistanceKm(double startLat, double startLng, double endLat, double endLng)
        {
            const double earthRadiusKm = 6371;
            var dLat = DegreesToRadians(endLat - startLat);
            var dLng = DegreesToRadians(endLng - startLng);

            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(DegreesToRadians(startLat)) *
                    Math.Cos(DegreesToRadians(endLat)) *
                    Math.Sin(dLng / 2) *
                    Math.Sin(dLng / 2);
            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return earthRadiusKm * c;
        }

        public static int EstimateDurationMinutes(double distanceKm, double kmPerMinute = 0.45)
        {
            return Math.Max(2, (int)Math.Ceiling(distanceKm / kmPerMinute));
        }

        private static double DegreesToRadians(double degree)
        {
            return degree * Math.PI / 180.0;
        }
    }
}
