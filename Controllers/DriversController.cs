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
    public class DriversController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IDriverDocumentStorage _documentStorage;

        public DriversController(AppDbContext db, IDriverDocumentStorage documentStorage)
        {
            _db = db;
            _documentStorage = documentStorage;
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("active-locations")]
        public async Task<IActionResult> GetActiveLocations()
        {
            var activeDrivers = await _db.Drivers
                .Where(d => d.Status != DriverStatus.Offline && d.Latitude != null)
                .Select(d => new {
                    d.Id,
                    d.Name,
                    d.Latitude,
                    d.Longitude,
                    d.Status,
                    d.LastLocationUpdate
                })
                .ToListAsync();
            return Ok(activeDrivers);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAll(int page = 1, int limit = 20)
        {
            var q = _db.Drivers.AsQueryable();
            var total = await q.CountAsync();
            var items = await q.Skip((page - 1) * limit).Take(limit).ToListAsync();
            return Ok(new { total, items });
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var d = await _db.Drivers.FindAsync(id);
            if (d == null) return NotFound();
            return Ok(d);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create(Driver model)
        {
            model.Id = Guid.NewGuid();
            model.RegistrationStatus = DriverRegistrationStatus.Approved;
            model.CreatedAt = DateTime.UtcNow;
            _db.Drivers.Add(model);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = model.Id }, model);
        }

        [AllowAnonymous]
        [HttpPost("register")]
        [RequestSizeLimit(25_000_000)]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Register([FromForm] DriverRegisterFormRequest request, CancellationToken cancellationToken)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.Name) ||
                string.IsNullOrWhiteSpace(request.Phone) ||
                string.IsNullOrWhiteSpace(request.LicenseNumber) ||
                string.IsNullOrWhiteSpace(request.VehicleNumber) ||
                string.IsNullOrWhiteSpace(request.VehicleType))
            {
                return BadRequest(new { error = "Name, phone, license, vehicle number, and vehicle type are required" });
            }

            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            {
                return BadRequest(new { error = "Password must be at least 6 characters" });
            }

            if (request.Aadhaar == null ||
                request.DrivingLicense == null ||
                request.RcBook == null ||
                request.Insurance == null)
            {
                return BadRequest(new { error = "Upload Aadhaar, Driving License, RC Book, and Insurance documents" });
            }

            var phone = NormalizePhone(request.Phone);
            if (phone.Length < 10)
            {
                return BadRequest(new { error = "Valid 10-digit phone number required" });
            }

            if (await _db.Drivers.AnyAsync(d => d.Phone == phone, cancellationToken))
            {
                return BadRequest(new { error = "Phone number already registered" });
            }

            if (await _db.Drivers.AnyAsync(d => d.LicenseNumber == request.LicenseNumber.Trim(), cancellationToken))
            {
                return BadRequest(new { error = "License number already registered" });
            }

            var plate = request.VehicleNumber.Trim().ToUpperInvariant();
            if (await _db.Vehicles.AnyAsync(v => v.PlateNumber == plate, cancellationToken))
            {
                return BadRequest(new { error = "Vehicle number already registered" });
            }

            var vehicleType = TripRateService.NormalizeVehicleTypeForRequest(request.VehicleType);
            var vehicle = new Vehicle
            {
                Id = Guid.NewGuid(),
                PlateNumber = plate,
                Model = vehicleType,
                Capacity = vehicleType == "truck" ? 2 : 4,
                Status = "Active"
            };

            PasswordHasher.CreateHash(request.Password, out byte[] passwordHash, out byte[] passwordSalt);

            var driver = new Driver
            {
                Id = Guid.NewGuid(),
                Name = request.Name.Trim(),
                Phone = phone,
                LicenseNumber = request.LicenseNumber.Trim(),
                VehicleId = vehicle.Id,
                Status = DriverStatus.Offline,
                RegistrationStatus = DriverRegistrationStatus.UnderReview,
                Earnings = 0,
                CreatedAt = DateTime.UtcNow,
                PasswordHash = passwordHash,
                PasswordSalt = passwordSalt
            };

            try
            {
                var documents = new[]
                {
                    await _documentStorage.SaveAsync(driver.Id, "aadhaar", request.Aadhaar, cancellationToken),
                    await _documentStorage.SaveAsync(driver.Id, "driving_license", request.DrivingLicense, cancellationToken),
                    await _documentStorage.SaveAsync(driver.Id, "rc_book", request.RcBook, cancellationToken),
                    await _documentStorage.SaveAsync(driver.Id, "insurance", request.Insurance, cancellationToken),
                };

                _db.Vehicles.Add(vehicle);
                _db.Drivers.Add(driver);
                _db.DriverDocuments.AddRange(documents);
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }

            return Ok(new DriverAuthResponse(
                driver.Id,
                driver.Name,
                driver.Phone,
                vehicle.PlateNumber,
                vehicle.Model,
                driver.RegistrationStatus,
                "Registration submitted. Admin approval pending."
            ));
        }

        [HttpPatch("{id}/registration-status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateRegistrationStatus(Guid id, [FromBody] DriverRegistrationStatusRequest req)
        {
            var driver = await _db.Drivers.FindAsync(id);
            if (driver == null) return NotFound();

            if (!Enum.IsDefined(typeof(DriverRegistrationStatus), req.Status))
            {
                return BadRequest(new { error = "Invalid registration status" });
            }

            driver.RegistrationStatus = req.Status;
            if (req.Status == DriverRegistrationStatus.Approved && driver.Status == DriverStatus.Offline)
            {
                driver.Status = DriverStatus.Available;
            }

            await _db.SaveChangesAsync();
            return Ok(driver);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, Driver model)
        {
            var d = await _db.Drivers.FindAsync(id);
            if (d == null) return NotFound();
            d.Name = model.Name;
            d.Phone = model.Phone;
            d.LicenseNumber = model.LicenseNumber;
            d.VehicleId = model.VehicleId;
            d.Status = model.Status;
            await _db.SaveChangesAsync();
            return Ok(d);
        }

        [Authorize(Roles = "Driver,Admin")]
        [HttpPut("status/{id}")]
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] StatusUpdateRequest req)
        {
            if (!CanAccessDriver(id)) return Forbid();
            var d = await _db.Drivers.FindAsync(id);
            if (d == null) return NotFound();
            d.Status = req.Status;
            await _db.SaveChangesAsync();
            return Ok(d);
        }

        [Authorize(Roles = "Driver")]
        [HttpGet("me")]
        public async Task<IActionResult> GetMe()
        {
            var id = User.GetSubjectId();
            if (id == null) return Unauthorized();
            var d = await _db.Drivers.FindAsync(id.Value);
            if (d == null) return NotFound();
            Vehicle? vehicle = null;
            if (d.VehicleId.HasValue)
            {
                vehicle = await _db.Vehicles.FindAsync(d.VehicleId.Value);
            }
            return Ok(new
            {
                d.Id,
                d.Name,
                d.Phone,
                d.Status,
                d.RegistrationStatus,
                d.Earnings,
                vehicleNumber = vehicle?.PlateNumber,
                vehicleType = vehicle?.Model
            });
        }

        [Authorize(Roles = "Driver")]
        [HttpGet("me/bookings")]
        public async Task<IActionResult> GetMyBookings([FromQuery] string? status = null)
        {
            var id = User.GetSubjectId();
            if (id == null) return Unauthorized();

            var q = _db.Bookings.Where(b => b.DriverId == id.Value);
            if (!string.IsNullOrWhiteSpace(status) &&
                Enum.TryParse<BookingStatus>(status, true, out var st))
            {
                q = q.Where(b => b.Status == st);
            }
            else
            {
                q = q.Where(b => b.Status == BookingStatus.Completed || b.Status == BookingStatus.Cancelled);
            }

            var items = await q
                .OrderByDescending(b => b.CreatedAt)
                .Select(b => new
                {
                    b.Id,
                    pickup = b.PickupLocation,
                    dropoff = b.DropoffLocation,
                    status = b.Status.ToString(),
                    fare = b.Fare,
                    b.CreatedAt,
                    b.CompletedAt
                })
                .Take(100)
                .ToListAsync();

            return Ok(new { total = items.Count, items });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var d = await _db.Drivers.FindAsync(id);
            if (d == null) return NotFound();
            _db.Drivers.Remove(d);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [Authorize(Roles = "Driver")]
        [HttpPost("location")]
        public async Task<IActionResult> UpdateLocation([FromBody] DriverLocationUpdate model)
        {
            var driverId = User.GetSubjectId();
            if (driverId == null || driverId.Value != model.DriverId) return Forbid();

            var driver = await _db.Drivers.FindAsync(model.DriverId);
            if (driver == null) return NotFound();

            driver.Latitude = model.Lat;
            driver.Longitude = model.Lng;
            driver.LastLocationUpdate = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return Ok(new { message = "Location updated successfully" });
        }

        private bool CanAccessDriver(Guid driverId)
        {
            if (User.IsInRole("Admin")) return true;
            if (!User.IsInRole("Driver")) return false;
            return User.GetSubjectId() == driverId;
        }

        private static string NormalizePhone(string phone)
        {
            var digits = new string(phone.Where(char.IsDigit).ToArray());
            if (digits.Length > 10)
            {
                digits = digits[^10..];
            }
            return digits;
        }
    }

    public record StatusUpdateRequest(TaxiBackend.Models.DriverStatus Status);
    public record DriverLocationUpdate(Guid DriverId, double Lat, double Lng);
    public record DriverRegistrationStatusRequest(DriverRegistrationStatus Status);
}
