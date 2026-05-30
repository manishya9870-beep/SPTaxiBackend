using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaxiBackend.Data;
using TaxiBackend.DTOs;
using TaxiBackend.Models;

namespace TaxiBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class VehiclesController : ControllerBase
    {
        private readonly AppDbContext _db;

        public VehiclesController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> GetAll(int page = 1, int limit = 100, [FromQuery] string? category = null)
        {
            var query = _db.Vehicles.AsQueryable();

            if (!string.IsNullOrWhiteSpace(category))
            {
                var cat = category.Trim().ToLowerInvariant();
                query = query.Where(v =>
                    v.Model != null &&
                    (v.Model.ToLower() == cat ||
                     v.Model.ToLower().StartsWith(cat + "-") ||
                     v.Model.ToLower().Contains(cat)));
            }

            var total = await query.CountAsync();
            var vehicles = await query
                .OrderBy(v => v.PlateNumber)
                .Skip((page - 1) * limit)
                .Take(limit)
                .ToListAsync();

            var vehicleIds = vehicles.Select(v => v.Id).ToList();
            var drivers = await _db.Drivers
                .Where(d => d.VehicleId != null && vehicleIds.Contains(d.VehicleId.Value))
                .ToListAsync();
            var driverByVehicle = drivers
                .GroupBy(d => d.VehicleId!.Value)
                .ToDictionary(g => g.Key, g => g.First());

            var items = vehicles.Select(v =>
            {
                driverByVehicle.TryGetValue(v.Id, out var driver);
                return new VehicleListItemDto(
                    v.Id,
                    v.PlateNumber,
                    v.Model ?? string.Empty,
                    v.Capacity,
                    v.Status ?? "Active",
                    driver?.Id,
                    driver?.Name);
            }).ToList();

            return Ok(new { total, items });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var v = await _db.Vehicles.FindAsync(id);
            if (v == null) return NotFound();
            return Ok(v);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Vehicle model)
        {
            model.Id = Guid.NewGuid();
            _db.Vehicles.Add(model);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = model.Id }, model);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, Vehicle model)
        {
            var v = await _db.Vehicles.FindAsync(id);
            if (v == null) return NotFound();
            v.PlateNumber = model.PlateNumber;
            v.Model = model.Model;
            v.Capacity = model.Capacity;
            v.Status = model.Status;
            await _db.SaveChangesAsync();
            return Ok(v);
        }

        [HttpPatch("{id}/assign-driver")]
        public async Task<IActionResult> AssignDriver(Guid id, [FromBody] AssignVehicleDriverRequest request)
        {
            var vehicle = await _db.Vehicles.FindAsync(id);
            if (vehicle == null) return NotFound();

            var currentlyAssigned = await _db.Drivers
                .Where(d => d.VehicleId == id)
                .ToListAsync();
            foreach (var driver in currentlyAssigned)
            {
                driver.VehicleId = null;
            }

            if (request.DriverId.HasValue)
            {
                var driver = await _db.Drivers.FindAsync(request.DriverId.Value);
                if (driver == null)
                {
                    return BadRequest(new { error = "Driver not found" });
                }

                var otherVehicle = await _db.Drivers
                    .AnyAsync(d => d.Id == request.DriverId.Value && d.VehicleId != null && d.VehicleId != id);
                if (otherVehicle)
                {
                    return BadRequest(new { error = "Driver is already assigned to another vehicle" });
                }

                driver.VehicleId = id;
            }

            await _db.SaveChangesAsync();

            var assigned = request.DriverId.HasValue
                ? await _db.Drivers.FindAsync(request.DriverId.Value)
                : null;

            return Ok(new
            {
                vehicleId = id,
                assignedDriverId = assigned?.Id,
                assignedDriverName = assigned?.Name
            });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var v = await _db.Vehicles.FindAsync(id);
            if (v == null) return NotFound();

            var drivers = await _db.Drivers.Where(d => d.VehicleId == id).ToListAsync();
            foreach (var driver in drivers)
            {
                driver.VehicleId = null;
            }

            _db.Vehicles.Remove(v);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
