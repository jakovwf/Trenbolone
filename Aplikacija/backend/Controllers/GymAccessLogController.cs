using Microsoft.AspNetCore.Mvc;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Services.Implementations.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace TrenboloneAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class GymAccessLogController : ControllerBase
    {
        private readonly IGymAccessLogService _gymAccessLogService;

        public GymAccessLogController(IGymAccessLogService gymAccessLogService)
        {
            _gymAccessLogService = gymAccessLogService;
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var logs = await _gymAccessLogService.GetAllAsync();
            return Ok(logs);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var log = await _gymAccessLogService.GetByIdAsync(id);

            if (log is null)
                return NotFound($"Access log with ID {id} not found.");

            return Ok(log);
        }

        [Authorize(Roles = "Admin,Korisnik")]
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUserId(int userId)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole   = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && currentUserId != userId)
                return Forbid();

            var logs = await _gymAccessLogService.GetByUserIdAsync(userId);
            return Ok(logs);
        }

        [Authorize(Roles = "Admin,Radnik")]
        [HttpGet("live")]
        public async Task<IActionResult> GetLiveCount()
        {
            var count = await _gymAccessLogService.GetLiveCountAsync();

            return Ok(new GymLiveCountResponseDto
            {
                CurrentUsersInGym = count,
                LastUpdated       = DateTime.UtcNow
            });
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("stats")]
        public async Task<IActionResult> GetDailyStats(
            [FromQuery] DateTime startDate,
            [FromQuery] int days)
        {
            if (days <= 0 || days > 365)
                return BadRequest("Days must be between 1 and 365.");

            var stats = await _gymAccessLogService.GetDailyStatsAsync(startDate, days);

            return Ok(new GymDailyStatsResponseDto
            {
                StartDate   = startDate,
                Days        = days,
                DailyVisits = stats
            });
        }

        [Authorize(Roles = "Admin,Radnik")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ScanGymAccessDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var created = await _gymAccessLogService.CreateAsync(dto);
                return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }
        [Authorize(Roles ="Admin")]
        [HttpGet("stats/hourly")]
        public async Task<IActionResult> GetHourlyStats([FromQuery] DateTime date)
        {
            var stats = await _gymAccessLogService
                .GetHourlyStatsAsync(date);

            return Ok(stats);
        }
    }
}
