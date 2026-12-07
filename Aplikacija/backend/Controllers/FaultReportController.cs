using Microsoft.AspNetCore.Mvc;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Services.Implementations.Interfaces;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace TrenboloneAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class FaultReportController : ControllerBase
    {
        private readonly IFaultReportService _faultReportService;

        public FaultReportController(IFaultReportService faultReportService)
        {
            _faultReportService = faultReportService;
        }

        [Authorize(Roles = "Admin,Radnik")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var reports = await _faultReportService.GetAllAsync();
            return Ok(reports);
        }

        [Authorize(Roles = "Admin,Radnik")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var report = await _faultReportService.GetByIdAsync(id);

            if (report is null)
                return NotFound($"Fault report with ID {id} not found.");

            return Ok(report);
        }

        [Authorize(Roles = "Admin,Korisnik,Radnik")]
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUserId(int userId)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole   = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && currentRole != "Radnik" && currentUserId != userId)
                return Forbid();

            var reports = await _faultReportService.GetByUserIdAsync(userId);
            return Ok(reports);
        }

        [Authorize(Roles = "Admin,Korisnik,Trener,Radnik")]
        [HttpPost]
        public async Task<IActionResult> Create(
            [FromForm] CreateFaultReportsDto dto,
            IFormFile? image,
            [FromQuery] int? userId)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole = User.FindFirstValue(ClaimTypes.Role);
            var reportUserId = currentRole is "Admin" or "Radnik"
                ? userId ?? currentUserId
                : currentUserId;

            try
            {
                var created = await _faultReportService.CreateAsync(dto, reportUserId, currentUserId, image);
                return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Authorize(Roles = "Admin,Radnik")]
        [HttpPatch("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateFaultReportDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var updated = await _faultReportService.UpdateStatusAsync(id, dto.FaultStatus, dto.WorkerNote);

            if (updated is null)
                return NotFound($"Fault report with ID {id} not found.");

            return Ok(updated);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var deleted = await _faultReportService.DeleteAsync(id, currentUserId);

            if (!deleted)
                return NotFound($"Fault report with ID {id} not found.");

            return NoContent();
        }
    }
}
