using Microsoft.EntityFrameworkCore;
using TaxiBackend.Data;
using TaxiBackend.DTOs;
using TaxiBackend.Models;

namespace TaxiBackend.Services
{
    public class TripRateService : ITripRateService
    {
        private readonly AppDbContext _db;

        public TripRateService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<TripRateMaster>> ListAsync(bool activeOnly)
        {
            var query = _db.TripRateMasters.AsQueryable();
            if (activeOnly)
            {
                query = query.Where(rate => rate.IsActive);
            }

            return await query
                .OrderBy(rate => rate.VehicleType)
                .ThenBy(rate => rate.RideType)
                .ThenByDescending(rate => rate.EffectiveFrom)
                .ToListAsync();
        }

        public Task<TripRateMaster?> GetByIdAsync(Guid id)
        {
            return _db.TripRateMasters.FirstOrDefaultAsync(rate => rate.Id == id);
        }

        public async Task<TripRateMaster> CreateAsync(TripRateUpsertRequest request)
        {
            var entity = new TripRateMaster
            {
                Id = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow
            };

            ApplyChanges(entity, request);
            _db.TripRateMasters.Add(entity);
            await _db.SaveChangesAsync();
            return entity;
        }

        public async Task<TripRateMaster?> UpdateAsync(Guid id, TripRateUpsertRequest request)
        {
            var entity = await _db.TripRateMasters.FirstOrDefaultAsync(rate => rate.Id == id);
            if (entity == null)
            {
                return null;
            }

            ApplyChanges(entity, request);
            await _db.SaveChangesAsync();
            return entity;
        }

        public async Task<TripRateMaster?> SetActiveStatusAsync(Guid id, bool isActive)
        {
            var entity = await _db.TripRateMasters.FirstOrDefaultAsync(rate => rate.Id == id);
            if (entity == null)
            {
                return null;
            }

            entity.IsActive = isActive;
            entity.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return entity;
        }

        public async Task<TripRatePreviewResponse?> BuildPreviewAsync(
            string pickupLocation,
            string dropoffLocation,
            string vehicleType,
            string? rideType,
            double? pickupLatitude = null,
            double? pickupLongitude = null,
            double? dropoffLatitude = null,
            double? dropoffLongitude = null,
            DateTime? tripDateTime = null)
        {
            if (string.IsNullOrWhiteSpace(pickupLocation) ||
                string.IsNullOrWhiteSpace(dropoffLocation) ||
                string.IsNullOrWhiteSpace(vehicleType))
            {
                return null;
            }

            var effectiveRideType = NormalizeOrDefault(rideType, "local");
            var normalizedVehicleType = NormalizeVehicleType(vehicleType);
            var rate = await ResolveRateAsync(normalizedVehicleType, effectiveRideType, tripDateTime ?? DateTime.UtcNow);
            if (rate == null)
            {
                return null;
            }

            var pickupPoint = GeoRouteHelper.ResolveCoordinate(pickupLocation, pickupLatitude, pickupLongitude);
            var dropoffPoint = GeoRouteHelper.ResolveCoordinate(dropoffLocation, dropoffLatitude, dropoffLongitude);
            var tripDistance = GeoRouteHelper.CalculateDistanceKm(
                pickupPoint.Lat,
                pickupPoint.Lng,
                dropoffPoint.Lat,
                dropoffPoint.Lng);

            var distanceKm = Math.Max(1, (int)Math.Round(tripDistance));
            var tripMinutes = Math.Max(1, GeoRouteHelper.EstimateDurationMinutes(tripDistance));
            var baseFare = rate.BaseFare;
            var distanceFare = distanceKm * rate.RatePerKm;
            var timeFare = tripMinutes * rate.RatePerMinute;
            var subtotal = baseFare + distanceFare + timeFare + rate.PlatformFee;
            var minimumAdjusted = Math.Max(rate.MinimumFare, subtotal);
            var isNight = IsNightTrip(tripDateTime ?? DateTime.UtcNow);
            var nightCharge = isNight
                ? Math.Round(minimumAdjusted * (rate.NightChargePercent / 100m), 2, MidpointRounding.AwayFromZero)
                : 0m;
            var totalFare = Math.Round(minimumAdjusted + nightCharge, 2, MidpointRounding.AwayFromZero);

            return new TripRatePreviewResponse(
                rate.Id,
                rate.Name,
                rate.VehicleType,
                rate.RideType,
                pickupLocation.Trim(),
                dropoffLocation.Trim(),
                pickupPoint.Lat,
                pickupPoint.Lng,
                dropoffPoint.Lat,
                dropoffPoint.Lng,
                distanceKm,
                tripMinutes + rate.PickupEtaMinutes,
                rate.PickupEtaMinutes,
                baseFare,
                distanceFare,
                timeFare,
                rate.PlatformFee,
                nightCharge,
                rate.MinimumFare,
                totalFare
            );
        }

        private async Task<TripRateMaster?> ResolveRateAsync(string vehicleType, string rideType, DateTime tripDateTime)
        {
            return await _db.TripRateMasters
                .Where(rate =>
                    rate.IsActive &&
                    rate.VehicleType == vehicleType &&
                    rate.RideType == rideType &&
                    rate.EffectiveFrom <= tripDateTime &&
                    (rate.EffectiveTo == null || rate.EffectiveTo >= tripDateTime))
                .OrderByDescending(rate => rate.EffectiveFrom)
                .FirstOrDefaultAsync();
        }

        private static void ApplyChanges(TripRateMaster entity, TripRateUpsertRequest request)
        {
            entity.Name = request.Name.Trim();
            entity.VehicleType = NormalizeVehicleType(request.VehicleType);
            entity.RideType = NormalizeOrDefault(request.RideType, "local");
            entity.BaseFare = request.BaseFare;
            entity.RatePerKm = request.RatePerKm;
            entity.RatePerMinute = request.RatePerMinute;
            entity.MinimumFare = request.MinimumFare;
            entity.WaitingPerMinute = request.WaitingPerMinute;
            entity.PlatformFee = request.PlatformFee;
            entity.CancellationFee = request.CancellationFee;
            entity.NightChargePercent = request.NightChargePercent;
            entity.PickupEtaMinutes = Math.Max(0, request.PickupEtaMinutes);
            entity.IsActive = request.IsActive;
            entity.EffectiveFrom = request.EffectiveFrom ?? DateTime.UtcNow;
            entity.EffectiveTo = request.EffectiveTo;
            entity.UpdatedAt = DateTime.UtcNow;
        }

        private static string NormalizeOrDefault(string? value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value)
                ? fallback
                : value.Trim().ToLowerInvariant();
        }

        public static string NormalizeVehicleTypeForRequest(string value)
        {
            return NormalizeVehicleType(value);
        }

        private static string NormalizeVehicleType(string value)
        {
            return TripRateCatalog.NormalizeVehicleKey(value);
        }

        private static bool IsNightTrip(DateTime tripDateTime)
        {
            var hour = tripDateTime.Hour;
            return hour >= 22 || hour < 6;
        }
    }
}
