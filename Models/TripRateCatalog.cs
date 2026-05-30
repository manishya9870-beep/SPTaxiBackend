using TaxiBackend.Seed;

namespace TaxiBackend.Models
{
    public record TripRateCatalogItem(string Key, string DisplayName, string UseCase, string Category);

    public static class TripRateCatalog
    {
        public static IReadOnlyList<TripRateCatalogItem> VehicleTypes =>
            VehicleCatalogDefinitions.Vehicles
                .Select(v => new TripRateCatalogItem(v.Key, v.DisplayName, v.UseCase, v.Category))
                .ToList();

        public static readonly IReadOnlyList<TripRateCatalogItem> RideTypes = new[]
        {
            new TripRateCatalogItem("local", "Local", "City pickup & drop", "ride"),
            new TripRateCatalogItem("rental", "Rental", "Hourly / package hire", "ride"),
            new TripRateCatalogItem("outstation", "Outstation", "Inter-city", "ride"),
            new TripRateCatalogItem("airport", "Airport", "Airport transfer", "ride"),
            new TripRateCatalogItem("parcel", "Parcel", "Small parcel delivery", "ride"),
            new TripRateCatalogItem("logistics", "Logistics", "B2B logistics lane", "ride"),
            new TripRateCatalogItem("warehouse", "Warehouse", "Warehouse ↔ hub moves", "ride"),
        };

        public static TripRateCatalogItem? FindVehicle(string key)
        {
            var n = NormalizeVehicleKey(key);
            return VehicleTypes.FirstOrDefault(v => v.Key == n)
                ?? VehicleTypes.FirstOrDefault(v => v.Category == n);
        }

        public static string NormalizeVehicleKey(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "sedan";
            var normalized = value.Trim().ToLowerInvariant().Replace(' ', '-');

            return normalized switch
            {
                "goods" or "cargo" or "lorry" or "tempo" or "pickup" => "truck",
                "mini" => "hatchback",
                "3-wheeler" or "3wheeler" => "auto",
                "coldchain" or "refrigerated" => "coldchain",
                "special" or "crane" => "special",
                "container" => "container-20ft",
                "truck-ace-open" or "tata-ace-open" => "truck-tata-ace-open",
                "truck-ace-closed" or "tata-ace-closed" => "truck-tata-ace-closed",
                "truck-pickup-8ft" => "truck-pickup-8ft",
                "truck-pickup-14ft" => "truck-pickup-14ft",
                "truck-eicher-17ft" => "truck-eicher-17ft",
                "truck-eicher-22ft" => "truck-eicher-22ft",
                "truck-mini" => "truck-mini",
                _ => normalized
            };
        }
    }
}
