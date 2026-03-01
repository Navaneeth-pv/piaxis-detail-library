using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PiAxisApi.Data;
using PiAxisApi.Models;
using PiAxisApi.Services;

namespace PiAxisApi.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class SuggestController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly GeminiService _gemini;

        public SuggestController(AppDbContext context, GeminiService gemini)
        {
            _context = context;
            _gemini = gemini;
        }

        [HttpPost("/suggest-detail")]
        public async Task<IActionResult> SuggestDetail([FromBody] SuggestRequest request)
        {
            var rules = await _context.DetailUsageRules
                .Include(r => r.Detail)
                .ToListAsync();

            // Score each rule
            var scored = rules.Select(rule =>
            {
                int score = 0;

                if (!string.IsNullOrEmpty(rule.HostElement) &&
                    rule.HostElement.Equals(request.HostElement, StringComparison.OrdinalIgnoreCase))
                    score++;

                if (!string.IsNullOrEmpty(rule.AdjacentElement) &&
                    rule.AdjacentElement.Equals(request.AdjacentElement, StringComparison.OrdinalIgnoreCase))
                    score++;

                if (!string.IsNullOrEmpty(rule.Exposure) &&
                    rule.Exposure.Equals(request.Exposure, StringComparison.OrdinalIgnoreCase))
                    score++;

                return new { Rule = rule, Score = score };
            })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .FirstOrDefault();

            if (scored == null)
            {
                return Ok(new SuggestResponse
                {
                    Detail = null,
                    Explanation = "No matching detail found for the given drawing context."
                });
            }

            var detail = scored.Rule.Detail!;

            // Call Gemini
            string explanation;
            try
            {
                explanation = await _gemini.GenerateExplanationAsync(
                    request.HostElement,
                    request.AdjacentElement,
                    request.Exposure,
                    detail.Title,
                    detail.Description ?? ""
                );
            }
            catch
            {
                explanation = $"Matched '{detail.Title}' based on {scored.Score}/3 context criteria.";
            }

            return Ok(new SuggestResponse
            {
                Detail = detail,
                Explanation = explanation
            });
        }
    }
}