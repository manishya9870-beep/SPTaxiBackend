namespace TaxiBackend.Seed
{
    public record VehicleCatalogRow(
        string Key,
        string DisplayName,
        string Category,
        string UseCase,
        int SortOrder,
        decimal BaseFare,
        decimal RatePerKm,
        decimal RatePerMinute,
        decimal MinimumFare,
        decimal PlatformFee,
        decimal NightChargePercent,
        int PickupEtaMinutes,
        decimal CancellationFee);

    public static class VehicleCatalogDefinitions
    {
        public static readonly string[] RideTypes =
        {
            "local", "rental", "outstation", "airport", "parcel", "logistics", "warehouse"
        };

        public static readonly IReadOnlyList<VehicleCatalogRow> Vehicles = new[]
        {
            Row("bike", "Bike Delivery", "bike", "Parcel Delivery", 1, 40, 8, 0.8m, 60, 5, 12, 3, 40),
            Row("auto", "Auto Rickshaw", "auto", "Local Ride", 2, 50, 10, 1, 70, 8, 12, 4, 50),
            Row("hatchback", "Mini", "hatchback", "Budget Ride", 3, 80, 12, 1.5m, 99, 10, 12, 4, 50),
            Row("sedan", "Sedan Prime", "sedan", "Regular Cab", 4, 170, 18, 3, 200, 20, 15, 5, 75),
            Row("suv", "SUV", "suv", "Family Ride", 5, 240, 24, 4, 280, 30, 18, 6, 100),
            Row("luxury", "Luxury", "luxury", "Premium Ride", 6, 400, 35, 6, 500, 50, 20, 8, 150),
            Row("truck-tata-ace-open", "Tata Ace Open", "truck", "Small Goods", 7, 350, 28, 5, 450, 40, 18, 8, 120),
            Row("truck-tata-ace-closed", "Tata Ace Closed", "truck", "Secure Goods", 8, 380, 29, 5, 480, 42, 18, 8, 120),
            Row("truck-pickup-8ft", "Pickup 8ft", "truck", "Furniture", 9, 420, 26, 5, 520, 38, 18, 9, 130),
            Row("truck-pickup-14ft", "Pickup 14ft", "truck", "Business Delivery", 10, 550, 32, 6, 650, 50, 20, 10, 150),
            Row("truck-eicher-17ft", "Eicher 17ft", "truck", "Medium Load", 11, 700, 34, 6, 800, 55, 20, 12, 180),
            Row("truck-eicher-22ft", "Eicher 22ft", "truck", "Heavy Load", 12, 900, 36, 7, 1000, 60, 20, 14, 200),
            Row("truck-mini", "Mini Truck", "truck", "Local Transport", 13, 320, 26, 5, 380, 40, 18, 8, 120),
            Row("truck", "Truck (generic)", "truck", "Goods vehicle", 14, 320, 30, 5, 380, 40, 20, 10, 150),
            Row("container-20ft", "Container 20ft", "container", "Industrial Goods", 15, 1200, 42, 8, 1400, 80, 20, 15, 250),
            Row("container-40ft", "Container 40ft", "container", "Large Logistics", 16, 1800, 48, 9, 2200, 100, 20, 18, 300),
            Row("special", "Crane Vehicle", "special", "Heavy Machinery", 17, 1500, 45, 8, 1800, 90, 20, 20, 350),
            Row("coldchain", "Refrigerated Truck", "coldchain", "Cold Storage Delivery", 18, 600, 38, 7, 750, 55, 18, 12, 200),
        };

        private static VehicleCatalogRow Row(
            string key,
            string displayName,
            string category,
            string useCase,
            int sortOrder,
            decimal baseFare,
            decimal ratePerKm,
            decimal ratePerMinute,
            decimal minimumFare,
            decimal platformFee,
            decimal nightChargePercent,
            int pickupEtaMinutes,
            decimal cancellationFee) =>
            new(
                key,
                displayName,
                category,
                useCase,
                sortOrder,
                baseFare,
                ratePerKm,
                ratePerMinute,
                minimumFare,
                platformFee,
                nightChargePercent,
                pickupEtaMinutes,
                cancellationFee);

        public static decimal RideTypeMultiplier(string rideType) =>
            rideType.ToLowerInvariant() switch
            {
                "local" => 1.00m,
                "rental" => 1.15m,
                "outstation" => 1.35m,
                "airport" => 1.25m,
                "parcel" => 0.95m,
                "logistics" => 1.20m,
                "warehouse" => 1.18m,
                _ => 1.00m
            };

        public static string RideTypeLabel(string rideType) =>
            rideType.ToLowerInvariant() switch
            {
                "local" => "Local",
                "rental" => "Rental",
                "outstation" => "Outstation",
                "airport" => "Airport",
                "parcel" => "Parcel",
                "logistics" => "Logistics",
                "warehouse" => "Warehouse",
                _ => rideType
            };
    }
}
