using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PiAxisApi.Data;
using PiAxisApi.Models;

namespace PiAxisApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class DetailsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DetailsController(AppDbContext context)
        {
            _context = context;
        }

        // GET /details
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var details = await _context.Details.Include(d => d.UsageRules).ToListAsync();
            return Ok(details);
        }

        // GET /details/search?q=window
        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] string q)
        {
            if (string.IsNullOrWhiteSpace(q))
                return BadRequest("Search query cannot be empty.");

            var lower = q.ToLower();

            var results = await _context.Details
                .Where(d =>
                    d.Title.ToLower().Contains(lower) ||
                    (d.Tags != null && d.Tags.ToLower().Contains(lower)) ||
                    (d.Description != null && d.Description.ToLower().Contains(lower)))
                .ToListAsync();

            return Ok(results);
        }
    }
}