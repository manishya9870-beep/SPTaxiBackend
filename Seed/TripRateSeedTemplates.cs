using TaxiBackend.Models;

namespace TaxiBackend.Seed
{
    internal static class TripRateSeedTemplates
    {
        internal static List<TripRateMaster> BuildAll(DateTime now)
        {
            var rates = new List<TripRateMaster>();

            foreach (var vehicle in VehicleCatalogDefinitions.Vehicles)
            {
                foreach (var rideType in VehicleCatalogDefinitions.RideTypes)
                {
                    var multiplier = VehicleCatalogDefinitions.RideTypeMultiplier(rideType);
                    var rideLabel = VehicleCatalogDefinitions.RideTypeLabel(rideType);

                    rates.Add(new TripRateMaster
                    {
                        Id = Guid.NewGuid(),
                        Name = $"{vehicle.DisplayName} — {rideLabel}",
                        VehicleType = vehicle.Key,
                        RideType = rideType,
                        BaseFare = Scale(vehicle.BaseFare, multiplier),
                        RatePerKm = Scale(vehicle.RatePerKm, multiplier),
                        RatePerMinute = Scale(vehicle.RatePerMinute, multiplier),
                        MinimumFare = Scale(vehicle.MinimumFare, multiplier),
                        WaitingPerMinute = 2,
                        PlatformFee = Scale(vehicle.PlatformFee, multiplier),
                        CancellationFee = vehicle.CancellationFee,
                        NightChargePercent = vehicle.NightChargePercent,
                        PickupEtaMinutes = vehicle.PickupEtaMinutes,
                        EffectiveFrom = now,
                        CreatedAt = now,
                        UpdatedAt = now,
                        IsActive = true
                    });
                }
            }

            return rates;
        }

        internal static List<VehicleTypeMaster> BuildVehicleMasters(DateTime now)
        {
            return VehicleCatalogDefinitions.Vehicles
                .Select(vehicle => new VehicleTypeMaster
                {
                    Id = Guid.NewGuid(),
                    Key = vehicle.Key,
                    DisplayName = vehicle.DisplayName,
                    Category = vehicle.Category,
                    UseCase = vehicle.UseCase,
                    SortOrder = vehicle.SortOrder,
                    IsActive = true,
                    CreatedAt = now,
                    UpdatedAt = now
                })
                .ToList();
        }

        private static decimal Scale(decimal value, decimal multiplier) =>
            Math.Round(value * multiplier, 2, MidpointRounding.AwayFromZero);
    }
}
