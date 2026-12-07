using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class AdminStatsController : ControllerBase
    {
        private readonly IAdminStatsService _statsService;

        public AdminStatsController(IAdminStatsService statsService)
        {
            _statsService = statsService;
        }

        [HttpGet("current-users")]
        public async Task<IActionResult> GetCurrentUsers()
        {
            var count = await _statsService.GetCurrentUsersAsync();
            return Ok(new { currentUsers = count });
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("visits")]
        public async Task<IActionResult> GetVisits([FromQuery] string period = "day")
        {
            var result = await _statsService.GetVisitStatsAsync(period);
            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("revenue")]
        public async Task<IActionResult> GetRevenue([FromQuery] string period = "day")
        {
            var result = await _statsService.GetRevenueStatsAsync(period);
            return Ok(result);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("business-overview")]
        public async Task<IActionResult> GetBusinessOverview([FromQuery] string period = "month", [FromQuery] int limit = 5)
        {
            var result = await _statsService.GetBusinessOverviewAsync(period, limit);
            return Ok(result);
        }
    }
}
