using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaxiBackend.Data;
using TaxiBackend.Models;

namespace TaxiBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class CustomersController : ControllerBase
    {
        private readonly AppDbContext _db;
        public CustomersController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> GetAll(int page = 1, int limit = 20, string? search = null)
        {
            var q = _db.Customers.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search)) q = q.Where(c => c.Name.Contains(search) || c.Email.Contains(search));
            var total = await q.CountAsync();
            var items = await q.OrderByDescending(c => c.CreatedAt).Skip((page - 1) * limit).Take(limit).ToListAsync();
            return Ok(new { total, items });
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var c = await _db.Customers.FindAsync(id);
            if (c == null) return NotFound();
            return Ok(c);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Customer model)
        {
            model.Id = Guid.NewGuid();
            model.CreatedAt = DateTime.UtcNow;
            _db.Customers.Add(model);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = model.Id }, model);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(Guid id, Customer model)
        {
            var c = await _db.Customers.FindAsync(id);
            if (c == null) return NotFound();
            c.Name = model.Name;
            c.Email = model.Email;
            c.Phone = model.Phone;
            await _db.SaveChangesAsync();
            return Ok(c);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var c = await _db.Customers.FindAsync(id);
            if (c == null) return NotFound();
            _db.Customers.Remove(c);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}