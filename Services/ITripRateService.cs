using TaxiBackend.DTOs;
using TaxiBackend.Models;

namespace TaxiBackend.Services
{
    public interface ITripRateService
    {
        Task<List<TripRateMaster>> ListAsync(bool activeOnly);
        Task<TripRateMaster?> GetByIdAsync(Guid id);
        Task<TripRateMaster> CreateAsync(TripRateUpsertRequest request);
        Task<TripRateMaster?> UpdateAsync(Guid id, TripRateUpsertRequest request);
        Task<TripRateMaster?> SetActiveStatusAsync(Guid id, bool isActive);
        Task<TripRatePreviewResponse?> BuildPreviewAsync(
            string pickupLocation,
            string dropoffLocation,
            string vehicleType,
            string? rideType,
            double? pickupLatitude = null,
            double? pickupLongitude = null,
            double? dropoffLatitude = null,
            double? dropoffLongitude = null,
            DateTime? tripDateTime = null);
    }
}
