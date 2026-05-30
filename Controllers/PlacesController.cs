using Microsoft.AspNetCore.Mvc;
using TaxiBackend.Services;

namespace TaxiBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PlacesController : ControllerBase
    {
        private readonly IPlacesService _placesService;

        public PlacesController(IPlacesService placesService)
        {
            _placesService = placesService;
        }

        [HttpGet("search")]
        public async Task<IActionResult> Search(
            [FromQuery] string query,
            [FromQuery] double? lat = null,
            [FromQuery] double? lng = null,
            [FromQuery] int limit = 8)
        {
            var results = await _placesService.SearchAsync(query, lat, lng, limit);
            return Ok(results);
        }

        [HttpGet("reverse")]
        public async Task<IActionResult> Reverse([FromQuery] double lat, [FromQuery] double lng)
        {
            var label = await _placesService.ReverseGeocodeAsync(lat, lng);
            if (string.IsNullOrWhiteSpace(label))
            {
                return NotFound(new { error = "Address not found for coordinates" });
            }

            return Ok(new { label, latitude = lat, longitude = lng });
        }
    }
}
