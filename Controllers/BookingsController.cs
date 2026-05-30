using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaxiBackend.Data;
using TaxiBackend.DTOs;
using TaxiBackend.Helpers;
using TaxiBackend.Models;
using TaxiBackend.Services;

namespace TaxiBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class BookingsController : ControllerBase
    {
        private readonly IBookingService _bookingService;
        private readonly ITripRateService _tripRateService;

        public BookingsController(IBookingService bookingService, ITripRateService tripRateService)
        {
            _bookingService = bookingService;
            _tripRateService = tripRateService;
        }

        [AllowAnonymous]
        [HttpPost("estimate")]
        public async Task<IActionResult> Estimate([FromBody] BookingEstimateRequest req)
        {
            if (req == null ||
                string.IsNullOrWhiteSpace(req.PickupLocation) ||
                string.IsNullOrWhiteSpace(req.DropoffLocation) ||
                string.IsNullOrWhiteSpace(req.VehicleType))
            {
                return BadRequest(new { error = "pickupLocation, dropoffLocation, and vehicleType are required" });
            }

            var estimate = await _tripRateService.BuildPreviewAsync(
                req.PickupLocation,
                req.DropoffLocation,
                req.VehicleType,
                "local",
                req.PickupLatitude,
                req.PickupLongitude,
                req.DropoffLatitude,
                req.DropoffLongitude,
                DateTime.UtcNow
            );
            if (estimate == null)
            {
                return NotFound(new { error = "No active trip rate configured for the selected vehicle type" });
            }
            return Ok(estimate);
        }

        [Authorize(Roles = "Customer")]
        [HttpPost("customer")]
        public async Task<IActionResult> CreateCustomerBooking([FromBody] CustomerBookingRequest req)
        {
            if (req == null ||
                string.IsNullOrWhiteSpace(req.PickupLocation) ||
                string.IsNullOrWhiteSpace(req.DropoffLocation) ||
                string.IsNullOrWhiteSpace(req.VehicleType))
            {
                return BadRequest(new { error = "pickupLocation, dropoffLocation, and vehicleType are required" });
            }

            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var estimate = await _tripRateService.BuildPreviewAsync(
                req.PickupLocation,
                req.DropoffLocation,
                req.VehicleType,
                "local",
                req.PickupLatitude,
                req.PickupLongitude,
                req.DropoffLatitude,
                req.DropoffLongitude,
                DateTime.UtcNow
            );
            if (estimate == null)
            {
                return BadRequest(new { error = "No active trip rate configured for the selected vehicle type" });
            }
            var customerId = GetAuthenticatedCustomerId();
            if (customerId == null) return Unauthorized(new { error = "Login required" });

            var booking = new Booking
            {
                Id = Guid.NewGuid(),
                CustomerId = customerId.Value,
                PickupLocation = estimate.PickupLocation,
                DropoffLocation = estimate.DropoffLocation,
                PickupLatitude = estimate.PickupLatitude,
                PickupLongitude = estimate.PickupLongitude,
                DropoffLatitude = estimate.DropoffLatitude,
                DropoffLongitude = estimate.DropoffLongitude,
                VehicleType = estimate.VehicleType,
                AppliedTripRateId = estimate.TripRateId,
                DistanceKm = estimate.DistanceKm,
                DurationMinutes = estimate.DurationMinutes,
                PickupEtaMinutes = estimate.PickupEtaMinutes,
                TripOtp = GenerateTripOtp(),
                Fare = estimate.TotalFare,
                Status = BookingStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };

            db.Bookings.Add(booking);
            await db.SaveChangesAsync();

            return CreatedAtAction(nameof(Get), new { id = booking.Id }, await BuildLiveResponseAsync(db, booking));
        }

        [Authorize(Roles = "Customer")]
        [HttpGet("customer")]
        public async Task<IActionResult> GetCustomerBookings()
        {
            var customerId = GetAuthenticatedCustomerId();
            if (customerId == null) return Unauthorized(new { error = "Login required" });

            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();

            var items = await db.Bookings
                .Where(b => b.CustomerId == customerId.Value)
                .OrderByDescending(b => b.CreatedAt)
                .Select(b => new CustomerBookingHistoryItemResponse(
                    b.Id,
                    b.PickupLocation,
                    b.DropoffLocation,
                    b.VehicleType,
                    b.Fare,
                    b.Status.ToString(),
                    b.CreatedAt,
                    b.Status == BookingStatus.Pending ||
                    b.Status == BookingStatus.Assigned ||
                    b.Status == BookingStatus.Enroute ||
                    b.Status == BookingStatus.DriverReached ||
                    b.Status == BookingStatus.InProgress
                ))
                .ToListAsync();

            var activeBooking = items.FirstOrDefault(item => item.IsActive);
            return Ok(new CustomerBookingHistoryResponse(activeBooking, items));
        }

        [Authorize(Roles = "Customer")]
        [HttpGet("customer/active-live")]
        public async Task<IActionResult> GetCustomerActiveLiveBooking()
        {
            var customerId = GetAuthenticatedCustomerId();
            if (customerId == null) return Unauthorized(new { error = "Login required" });

            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();

            var booking = await db.Bookings
                .Where(b => b.CustomerId == customerId.Value &&
                            b.Status != BookingStatus.Completed &&
                            b.Status != BookingStatus.Cancelled)
                .OrderByDescending(b => b.CreatedAt)
                .FirstOrDefaultAsync();

            if (booking == null)
            {
                return Ok(null);
            }

            return Ok(await BuildLiveResponseAsync(db, booking));
        }

        [HttpPost("{id}/assign")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Assign(Guid id, [FromBody] AssignRequest req)
        {
            if (req == null || req.DriverId == Guid.Empty) return BadRequest(new { error = "driverId required" });
            var booking = await _bookingService.AssignDriverAsync(id, req.DriverId);
            if (booking == null) return NotFound(new { error = "Booking or Driver not found or invalid state" });
            return Ok(booking);
        }

        [Authorize(Roles = "Admin,Driver")]
        [HttpGet("pending")]
        public async Task<IActionResult> ListPending(int limit = 20)
        {
            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var q = db.Bookings.Where(b => b.Status == BookingStatus.Pending);
            if (User.IsInRole("Driver"))
            {
                var driverId = User.GetSubjectId();
                if (driverId == null) return Forbid();
                var driver = await db.Drivers.FindAsync(driverId.Value);
                if (driver?.Status != DriverStatus.Available && driver?.Status != DriverStatus.Offline)
                {
                    return Ok(new { total = 0, items = Array.Empty<object>() });
                }
            }

            var items = await q.OrderByDescending(b => b.CreatedAt).Take(limit).ToListAsync();
            return Ok(new { total = items.Count, items });
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> List(
            int page = 1,
            int limit = 20,
            string? status = null,
            DateTime? from = null,
            DateTime? to = null)
        {
            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var q = db.Bookings.AsQueryable();
            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BookingStatus>(status, true, out var st))
            {
                q = q.Where(b => b.Status == st);
            }
            if (from.HasValue)
            {
                var fromUtc = from.Value.ToUniversalTime();
                q = q.Where(b => b.CreatedAt >= fromUtc);
            }
            if (to.HasValue)
            {
                var toUtc = to.Value.ToUniversalTime();
                q = q.Where(b => b.CreatedAt <= toUtc);
            }
            var total = await q.CountAsync();
            var items = await q.OrderByDescending(b => b.CreatedAt).Skip((page - 1) * limit).Take(limit).ToListAsync();
            return Ok(new { total, items });
        }

        [Authorize(Roles = "Admin,Customer,Driver")]
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var b = await db.Bookings.FindAsync(id);
            if (b == null) return NotFound();
            if (!CanAccessBooking(b)) return Forbid();
            return Ok(await BuildLiveResponseAsync(db, b));
        }

        [Authorize(Roles = "Driver")]
        [HttpGet("driver/me/active-live")]
        public async Task<IActionResult> GetDriverActiveBookingMe()
        {
            var driverId = User.GetSubjectId();
            if (driverId == null) return Unauthorized();
            return await GetDriverActiveBookingInternal(driverId.Value);
        }

        [Authorize(Roles = "Driver,Admin")]
        [HttpGet("driver/{driverId}/active-live")]
        public async Task<IActionResult> GetDriverActiveBooking(Guid driverId)
        {
            if (User.IsInRole("Driver") && User.GetSubjectId() != driverId) return Forbid();
            return await GetDriverActiveBookingInternal(driverId);
        }

        private async Task<IActionResult> GetDriverActiveBookingInternal(Guid driverId)
        {
            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var booking = await db.Bookings
                .Where(b => b.DriverId == driverId &&
                            b.Status != BookingStatus.Completed &&
                            b.Status != BookingStatus.Cancelled)
                .OrderByDescending(b => b.CreatedAt)
                .FirstOrDefaultAsync();

            if (booking == null)
            {
                return Ok(null);
            }

            return Ok(await BuildLiveResponseAsync(db, booking));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] TaxiBackend.DTOs.BookingCreateRequest req)
        {
            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            if (req == null || req.CustomerId == Guid.Empty)
            {
                return BadRequest(new { error = "Valid customerId required" });
            }
            if (string.IsNullOrWhiteSpace(req.PickupLocation) ||
                string.IsNullOrWhiteSpace(req.DropoffLocation) ||
                string.IsNullOrWhiteSpace(req.VehicleType))
            {
                return BadRequest(new { error = "pickupLocation, dropoffLocation, and vehicleType are required for fare master pricing" });
            }

            var customerExists = await db.Customers.AnyAsync(c => c.Id == req.CustomerId);
            if (!customerExists)
            {
                return BadRequest(new { error = "Customer not found" });
            }

            var estimate = await _tripRateService.BuildPreviewAsync(
                req.PickupLocation,
                req.DropoffLocation,
                req.VehicleType,
                req.RideType,
                req.PickupLatitude,
                req.PickupLongitude,
                req.DropoffLatitude,
                req.DropoffLongitude,
                req.ScheduledAt ?? DateTime.UtcNow
            );
            if (estimate == null)
            {
                return BadRequest(new { error = "No active trip rate configured for the selected vehicle and ride type" });
            }

            var booking = new TaxiBackend.Models.Booking
            {
                Id = Guid.NewGuid(),
                CustomerId = req.CustomerId,
                PickupLocation = estimate.PickupLocation,
                DropoffLocation = estimate.DropoffLocation,
                PickupLatitude = estimate.PickupLatitude,
                PickupLongitude = estimate.PickupLongitude,
                DropoffLatitude = estimate.DropoffLatitude,
                DropoffLongitude = estimate.DropoffLongitude,
                VehicleType = estimate.VehicleType,
                AppliedTripRateId = estimate.TripRateId,
                DistanceKm = estimate.DistanceKm,
                DurationMinutes = estimate.DurationMinutes,
                PickupEtaMinutes = estimate.PickupEtaMinutes,
                ScheduledAt = req.ScheduledAt,
                Fare = estimate.TotalFare,
                TripOtp = GenerateTripOtp(),
                Status = TaxiBackend.Models.BookingStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };
            db.Bookings.Add(booking);
            await db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = booking.Id }, await BuildLiveResponseAsync(db, booking));
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] BookingUpdateRequest req)
        {
            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var b = await db.Bookings.FindAsync(id);
            if (b == null) return NotFound();

            if (!string.IsNullOrWhiteSpace(req.PickupLocation)) b.PickupLocation = req.PickupLocation;
            if (!string.IsNullOrWhiteSpace(req.DropoffLocation)) b.DropoffLocation = req.DropoffLocation;
            if (req.ScheduledAt.HasValue) b.ScheduledAt = req.ScheduledAt;
            if (req.DriverId.HasValue) b.DriverId = req.DriverId;
            if (req.Status.HasValue) b.Status = req.Status.Value;

            await db.SaveChangesAsync();
            return Ok(await BuildLiveResponseAsync(db, b));
        }

        [Authorize(Roles = "Admin,Customer")]
        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> Cancel(Guid id, [FromBody] BookingCancelRequest? req)
        {
            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var b = await db.Bookings.FindAsync(id);
            if (b == null) return NotFound();
            if (!CanAccessBooking(b)) return Forbid();

            if (b.Status == BookingStatus.Completed || b.Status == BookingStatus.Cancelled)
            {
                return BadRequest(new { error = "Booking cannot be cancelled in current status" });
            }

            b.Status = BookingStatus.Cancelled;
            if (b.DriverId.HasValue)
            {
                var driver = await db.Drivers.FindAsync(b.DriverId.Value);
                if (driver != null) driver.Status = DriverStatus.Available;
            }

            await db.SaveChangesAsync();
            return Ok(await BuildLiveResponseAsync(db, b));
        }

        [Authorize(Roles = "Driver")]
        [HttpPost("{id}/accept")]
        public async Task<IActionResult> Accept(Guid id, [FromBody] DriverActionRequest? req)
        {
            var driverId = User.GetSubjectId();
            if (driverId == null) return Unauthorized();
            if (req?.DriverId != null && req.DriverId != Guid.Empty && req.DriverId != driverId)
            {
                return Forbid();
            }

            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var b = await db.Bookings.FindAsync(id);
            if (b == null) return NotFound();

            if (b.Status != BookingStatus.Pending && b.Status != BookingStatus.Assigned)
            {
                return BadRequest(new { error = "Booking is not available to accept" });
            }

            if (b.DriverId.HasValue && b.DriverId != driverId)
            {
                return BadRequest(new { error = "Booking assigned to another driver" });
            }

            b.DriverId = driverId;
            b.Status = TaxiBackend.Models.BookingStatus.Enroute;

            var driver = await db.Drivers.FindAsync(driverId.Value);
            if (driver != null)
            {
                driver.Status = DriverStatus.Busy;
            }

            await db.SaveChangesAsync();
            return Ok(await BuildLiveResponseAsync(db, b));
        }

        [Authorize(Roles = "Driver")]
        [HttpPost("{id}/reached")]
        public async Task<IActionResult> ReachedCustomer(Guid id, [FromBody] DriverActionRequest? req)
        {
            var driverId = User.GetSubjectId();
            if (driverId == null) return Unauthorized();

            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var b = await db.Bookings.FindAsync(id);
            if (b == null) return NotFound();

            if (b.DriverId != driverId)
            {
                return BadRequest(new { error = "Driver does not match booking assignment" });
            }

            b.Status = BookingStatus.DriverReached;
            b.DriverReachedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Ok(await BuildLiveResponseAsync(db, b));
        }

        [Authorize(Roles = "Driver")]
        [HttpPost("{id}/start")]
        public async Task<IActionResult> Start(Guid id)
        {
            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var b = await db.Bookings.FindAsync(id);
            if (b == null) return NotFound();
            if (b.DriverId != User.GetSubjectId()) return Forbid();

            b.Status = TaxiBackend.Models.BookingStatus.InProgress;
            b.StartedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Ok(await BuildLiveResponseAsync(db, b));
        }

        [Authorize(Roles = "Driver")]
        [HttpPost("{id}/start-with-otp")]
        public async Task<IActionResult> StartWithOtp(Guid id, [FromBody] TripOtpStartRequest req)
        {
            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var b = await db.Bookings.FindAsync(id);
            if (b == null) return NotFound();
            if (b.DriverId != User.GetSubjectId()) return Forbid();

            if (string.IsNullOrWhiteSpace(req.Otp))
            {
                return BadRequest(new { error = "Otp is required" });
            }

            if (b.Status != BookingStatus.DriverReached && b.Status != BookingStatus.Enroute)
            {
                return BadRequest(new { error = "Trip can only be started after reaching the customer" });
            }

            if (!string.Equals(b.TripOtp, req.Otp.Trim(), StringComparison.Ordinal))
            {
                return BadRequest(new { error = "Invalid trip OTP" });
            }

            b.Status = BookingStatus.InProgress;
            b.StartedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Ok(await BuildLiveResponseAsync(db, b));
        }

        [Authorize(Roles = "Driver")]
        [HttpPost("{id}/complete")]
        public async Task<IActionResult> Complete(Guid id)
        {
            var db = HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var b = await db.Bookings.FindAsync(id);
            if (b == null) return NotFound();
            if (b.DriverId != User.GetSubjectId()) return Forbid();

            b.Status = TaxiBackend.Models.BookingStatus.Completed;
            b.CompletedAt = DateTime.UtcNow;

            if (b.DriverId.HasValue)
            {
                var driver = await db.Drivers.FindAsync(b.DriverId.Value);
                if (driver != null)
                {
                    driver.Status = DriverStatus.Available;
                    driver.Earnings += b.Fare;
                }
            }

            await db.SaveChangesAsync();
            return Ok(await BuildLiveResponseAsync(db, b));
        }

        private bool CanAccessBooking(Booking b)
        {
            if (User.IsInRole("Admin")) return true;
            if (User.IsInRole("Customer") && GetAuthenticatedCustomerId() == b.CustomerId) return true;
            if (User.IsInRole("Driver") && b.DriverId == User.GetSubjectId()) return true;
            return false;
        }

        private Guid? GetAuthenticatedCustomerId() => User.GetSubjectId();

        private static string GenerateTripOtp()
        {
            return Random.Shared.Next(1000, 9999).ToString();
        }

        private static async Task<BookingLiveResponse> BuildLiveResponseAsync(AppDbContext db, Booking booking)
        {
            Driver? driver = null;
            if (booking.DriverId.HasValue)
            {
                driver = await db.Drivers.FirstOrDefaultAsync(d => d.Id == booking.DriverId.Value);
            }

            double? driverToPickupDistance = null;
            int? driverToPickupMinutes = null;
            double? driverToDropDistance = null;
            int? driverToDropMinutes = null;

            if (driver?.Latitude != null &&
                driver.Longitude != null &&
                booking.PickupLatitude.HasValue &&
                booking.PickupLongitude.HasValue)
            {
                driverToPickupDistance = GeoRouteHelper.CalculateDistanceKm(
                    driver.Latitude.Value,
                    driver.Longitude.Value,
                    booking.PickupLatitude.Value,
                    booking.PickupLongitude.Value
                );
                driverToPickupMinutes = GeoRouteHelper.EstimateDurationMinutes(driverToPickupDistance.Value, 0.35);
            }

            if (driver?.Latitude != null &&
                driver.Longitude != null &&
                booking.DropoffLatitude.HasValue &&
                booking.DropoffLongitude.HasValue)
            {
                driverToDropDistance = GeoRouteHelper.CalculateDistanceKm(
                    driver.Latitude.Value,
                    driver.Longitude.Value,
                    booking.DropoffLatitude.Value,
                    booking.DropoffLongitude.Value
                );
                driverToDropMinutes = GeoRouteHelper.EstimateDurationMinutes(driverToDropDistance.Value, 0.45);
            }

            var driverReached = booking.DriverReachedAt.HasValue ||
                                booking.Status == BookingStatus.DriverReached ||
                                booking.Status == BookingStatus.InProgress ||
                                booking.Status == BookingStatus.Completed;
            var tripStarted = booking.StartedAt.HasValue ||
                              booking.Status == BookingStatus.InProgress ||
                              booking.Status == BookingStatus.Completed;
            var tripCompleted = booking.CompletedAt.HasValue ||
                                booking.Status == BookingStatus.Completed;

            return new BookingLiveResponse(
                booking.Id,
                booking.PickupLocation,
                booking.DropoffLocation,
                booking.VehicleType,
                booking.AppliedTripRateId,
                booking.DistanceKm,
                booking.DurationMinutes,
                booking.PickupEtaMinutes,
                booking.Fare,
                booking.Status.ToString(),
                booking.PickupLatitude ?? 0,
                booking.PickupLongitude ?? 0,
                booking.DropoffLatitude ?? 0,
                booking.DropoffLongitude ?? 0,
                booking.DriverId,
                driver?.Name,
                driver?.Latitude,
                driver?.Longitude,
                driverToPickupDistance == null ? null : Math.Round(driverToPickupDistance.Value, 2),
                driverToPickupMinutes,
                driverToDropDistance == null ? null : Math.Round(driverToDropDistance.Value, 2),
                driverToDropMinutes,
                tripStarted ? null : booking.TripOtp,
                driverReached && !tripStarted,
                driverReached,
                tripStarted,
                tripCompleted,
                booking.CreatedAt
            );
        }
    }

    public record AssignRequest(Guid DriverId);
    public record DriverActionRequest(Guid DriverId);
    public record TripOtpStartRequest(string Otp);
}
