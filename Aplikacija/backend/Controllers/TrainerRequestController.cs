using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Services.Interfaces;

namespace TrenboloneAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class TrainerRequestController : ControllerBase
    {
        private readonly ITrainerRequestService _service;

        public TrainerRequestController(ITrainerRequestService service)
        {
            _service = service;
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await _service.GetAllAsync());
        }

        [Authorize(Roles = "Korisnik,Trener")]
        [HttpGet("me")]
        public async Task<IActionResult> GetMine()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var request = await _service.GetLatestByUserIdAsync(userId);
            return Ok(request);
        }

        [Authorize(Roles = "Korisnik")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateTrainerRequestDto dto)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            try
            {
                var created = await _service.CreateAsync(userId, dto);
                return CreatedAtAction(nameof(GetMine), new { id = created.Id }, created);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}/approve")]
        public async Task<IActionResult> Approve(int id, [FromBody] ReviewTrainerRequestDto dto)
        {
            var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            try
            {
                var request = await _service.ApproveAsync(id, adminId, dto);
                return request is null ? NotFound("Zahtev nije pronadjen.") : Ok(request);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id:int}/reject")]
        public async Task<IActionResult> Reject(int id, [FromBody] ReviewTrainerRequestDto dto)
        {
            var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            try
            {
                var request = await _service.RejectAsync(id, adminId, dto);
                return request is null ? NotFound("Zahtev nije pronadjen.") : Ok(request);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }
    }
}
