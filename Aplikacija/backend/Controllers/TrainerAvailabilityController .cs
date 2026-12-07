using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class TrainerAvailabilityController : ControllerBase
    {
        private readonly ITrainerAvailabilityService _service;
        private readonly ProjContext _context;

        public TrainerAvailabilityController(ITrainerAvailabilityService service, ProjContext context)
        {
            _service = service;
            _context = context;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var result = await _service.GetAllAsync();
            return Ok(result);
        }

        [AllowAnonymous]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _service.GetByIdAsync(id);
            if (result == null)
                return NotFound($"Availability with ID {id} was not found.");

            return Ok(result);
        }

        [AllowAnonymous]
        [HttpGet("trainer/{trainerProfileId:int}")]
        public async Task<IActionResult> GetByTrainer(int trainerProfileId)
        {
            var result = await _service.GetByTrainerIdAsync(trainerProfileId);
            return Ok(result);
        }

        [Authorize(Roles = "Admin,Trener")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateTrainerAvailabilityDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (!await CanManageTrainerProfile(dto.TrainerProfileId))
                return Forbid();

            try
            {
                var created = await _service.CreateAsync(dto);
                if (created == null)
                    return NotFound("Trainer profile was not found.");

                return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        [Authorize(Roles = "Admin,Trener")]
        [HttpPost("bulk")]
        public async Task<IActionResult> CreateBulk([FromBody] BulkCreateTrainerAvailabilityDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (!await CanManageTrainerProfile(dto.TrainerProfileId))
                return Forbid();

            try
            {
                var result = await _service.CreateBulkAsync(dto);
                if (result == null)
                    return NotFound("Trainer profile was not found.");

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Authorize(Roles = "Admin,Trener")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var availability = await _service.GetByIdAsync(id);
            if (availability == null)
                return NotFound($"Availability with ID {id} was not found.");

            if (!await CanManageTrainerProfile(availability.TrainerProfileId))
                return Forbid();

            try
            {
                var success = await _service.DeleteAsync(id);
                if (!success)
                    return NotFound($"Availability with ID {id} was not found.");
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }

            return NoContent();
        }

        private async Task<bool> CanManageTrainerProfile(int trainerProfileId)
        {
            if (User.IsInRole("Admin"))
                return true;

            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            return await _context.TrainerProfiles
                .AnyAsync(p => p.ID == trainerProfileId && p.user_id == currentUserId);
        }
    }
}
