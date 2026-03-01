using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace PiAxisApi.Controllers
{
    [ApiController]
    [Route("secure")]
    public class SecureDetailsController : ControllerBase
    {
        private readonly IConfiguration _config;

        public SecureDetailsController(IConfiguration config)
        {
            _config = config;
        }

        [HttpGet("details")]
        public async Task<IActionResult> GetSecureDetails(
            [FromHeader(Name = "User-Role")] string role = "architect",
            [FromHeader(Name = "User-Id")] string userId = "2")
        {
            if (role != "admin" && role != "architect")
                return BadRequest("Invalid role. Use 'admin' or 'architect'.");

            // ← Use RlsConnection (non-superuser)
            var connString = _config.GetConnectionString("RlsConnection");
            var details = new List<object>();

            await using var conn = new NpgsqlConnection(connString);
            await conn.OpenAsync();

            // Set session variables — RLS policies read these
            await using (var setCmd = new NpgsqlCommand(
                $"SET app.user_role = '{role}'; SET app.user_id = '{userId}';", conn))
            {
                await setCmd.ExecuteNonQueryAsync();
            }

            await using var cmd = new NpgsqlCommand(
                "SELECT id, title, category, tags, description, source, owner_id FROM details",
                conn);

            await using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                details.Add(new
                {
                    Id = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    Category = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Tags = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Description = reader.IsDBNull(4) ? null : reader.GetString(4),
                    Source = reader.IsDBNull(5) ? null : reader.GetString(5),
                    OwnerId = reader.IsDBNull(6) ? (int?)null : reader.GetInt32(6)
                });
            }

            return Ok(new
            {
                ActiveRole = role,
                ActiveUserId = userId,
                TotalRows = details.Count,
                Details = details
            });
        }
    }
}