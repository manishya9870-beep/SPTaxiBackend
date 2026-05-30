using Microsoft.EntityFrameworkCore;
using TaxiBackend.Data;
using TaxiBackend.Models;

namespace TaxiBackend.Services
{
    public class BookingService : IBookingService
    {
        private readonly AppDbContext _db;

        public BookingService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<Booking?> AssignDriverAsync(Guid bookingId, Guid driverId)
        {
            // Use a transaction to ensure atomic update
            using var tx = await _db.Database.BeginTransactionAsync();
            var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId);
            if (booking == null) return null;
            if (booking.Status != BookingStatus.Pending) return null; // already assigned or not in pending

            var driver = await _db.Drivers.FirstOrDefaultAsync(d => d.Id == driverId);
            if (driver == null) return null;
            if (driver.Status == DriverStatus.Busy) return null;

            booking.DriverId = driverId;
            booking.Status = BookingStatus.Assigned;
            driver.Status = DriverStatus.Busy;

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return booking;
        }
    }
}
