using TaxiBackend.Models;

namespace TaxiBackend.Services
{
    public interface IBookingService
    {
        Task<Booking?> AssignDriverAsync(Guid bookingId, Guid driverId);
    }
}
