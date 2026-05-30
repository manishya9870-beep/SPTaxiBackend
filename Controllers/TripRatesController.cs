using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaxiBackend.Data;
using TaxiBackend.DTOs;
using TaxiBackend.Models;
using TaxiBackend.Services;

namespace TaxiBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class TripRatesController : ControllerBase
    {
        private readonly ITripRateService _tripRateService;
        private readonly AppDbContext _db;

        public TripRatesController(ITripRateService tripRateService, AppDbContext db)
        {
            _tripRateService = tripRateService;
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] bool activeOnly = false)
        {
            var items = await _tripRateService.ListAsync(activeOnly);
            return Ok(new
            {
                total = items.Count,
                items = items.Select(ToResponse).ToList()
            });
        }

        /// <summary>Vehicle + ride type master list for admin Trip Rate form (display names & use cases).</summary>
        [HttpGet("catalog")]
        public async Task<IActionResult> GetCatalog()
        {
            var dbVehicles = await _db.VehicleTypeMasters
                .Where(v => v.IsActive)
                .OrderBy(v => v.SortOrder)
                .Select(v => new
                {
                    key = v.Key,
                    displayName = v.DisplayName,
                    useCase = v.UseCase,
                    category = v.Category
                })
                .ToListAsync();

            var vehicleTypes = dbVehicles.Count > 0
                ? dbVehicles
                : TripRateCatalog.VehicleTypes.Select(v => new
                {
                    key = v.Key,
                    displayName = v.DisplayName,
                    useCase = v.UseCase,
                    category = v.Category
                }).ToList();

            return Ok(new
            {
                vehicleTypes,
                rideTypes = TripRateCatalog.RideTypes.Select(r => new
                {
                    key = r.Key,
                    displayName = r.DisplayName,
                    useCase = r.UseCase
                }),
                pricingFormula = new
                {
                    summary = "Total = max(MinimumFare, BaseFare + (km × RatePerKm) + (min × RatePerMinute) + PlatformFee) + NightCharge",
                    nightWindow = "22:00 – 06:00",
                    nightCharge = "NightCharge = subtotal × (NightChargePercent / 100)",
                    distanceSource = "Haversine between pickup & drop (min 1 km)",
                    durationSource = "Estimated from distance; ETA includes PickupEtaMinutes",
                    waiting = "WaitingPerMinute stored for future use (not in total yet)",
                    cancellation = "CancellationFee stored separately (not auto-deducted yet)"
                }
            });
        }

        [AllowAnonymous]
        [HttpGet("vehicle-types")]
        public async Task<IActionResult> VehicleTypes([FromQuery] bool activeOnly = true)
        {
            var masterQuery = _db.VehicleTypeMasters.AsQueryable();
            if (activeOnly)
            {
                masterQuery = masterQuery.Where(v => v.IsActive);
            }

            var fromMaster = await masterQuery
                .OrderBy(v => v.SortOrder)
                .Select(v => new
                {
                    key = v.Key,
                    displayName = v.DisplayName,
                    category = v.Category,
                    useCase = v.UseCase
                })
                .ToListAsync();

            if (fromMaster.Count > 0)
            {
                return Ok(new { items = fromMaster });
            }

            var fromRates = await _tripRateService.ListAsync(activeOnly);
            var types = fromRates
                .Select(rate => rate.VehicleType.Trim().ToLowerInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(type => type)
                .ToList();

            return Ok(new { items = types });
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var item = await _tripRateService.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new { error = "Trip rate not found" });
            }

            return Ok(ToResponse(item));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([FromBody] TripRateUpsertRequest request)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var created = await _tripRateService.CreateAsync(request);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, ToResponse(created));
        }

        [HttpPut("{id:guid}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(Guid id, [FromBody] TripRateUpsertRequest request)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var updated = await _tripRateService.UpdateAsync(id, request);
            if (updated == null)
            {
                return NotFound(new { error = "Trip rate not found" });
            }

            return Ok(ToResponse(updated));
        }

        [HttpPatch("{id:guid}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SetStatus(Guid id, [FromBody] TripRateStatusRequest request)
        {
            var updated = await _tripRateService.SetActiveStatusAsync(id, request.IsActive);
            if (updated == null)
            {
                return NotFound(new { error = "Trip rate not found" });
            }

            return Ok(ToResponse(updated));
        }

        [HttpPost("preview")]
        public async Task<IActionResult> Preview([FromBody] TripRatePreviewRequest request)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var preview = await _tripRateService.BuildPreviewAsync(
                request.PickupLocation,
                request.DropoffLocation,
                request.VehicleType,
                request.RideType,
                request.PickupLatitude,
                request.PickupLongitude,
                request.DropoffLatitude,
                request.DropoffLongitude,
                request.TripDateTime
            );

            if (preview == null)
            {
                return NotFound(new { error = "No active trip rate found for the selected vehicle and ride type" });
            }

            return Ok(preview);
        }

        private static TripRateResponse ToResponse(TripRateMaster item)
        {
            return new TripRateResponse(
                item.Id,
                item.Name,
                item.VehicleType,
                item.RideType,
                item.BaseFare,
                item.RatePerKm,
                item.RatePerMinute,
                item.MinimumFare,
                item.WaitingPerMinute,
                item.PlatformFee,
                item.CancellationFee,
                item.NightChargePercent,
                item.PickupEtaMinutes,
                item.IsActive,
                item.EffectiveFrom,
                item.EffectiveTo,
                item.CreatedAt,
                item.UpdatedAt
            );
        }
    }

    public record TripRateStatusRequest(bool IsActive);
}
