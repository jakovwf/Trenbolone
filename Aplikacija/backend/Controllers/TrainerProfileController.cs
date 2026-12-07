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
    public class TrainerProfileController : ControllerBase
    {
        private readonly ITrainerProfileService _trainerService;

        public TrainerProfileController(ITrainerProfileService trainerService)
        {
            _trainerService = trainerService;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var profiles = await _trainerService.GetAllAsync();
            return Ok(profiles);
        }

        [AllowAnonymous]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var profile = await _trainerService.GetByIdAsync(id);
            if (profile == null)
                return NotFound($"Trainer profile with ID {id} was not found.");

            return Ok(profile);
        }

        [AllowAnonymous]
        [HttpGet("slug/{username}")]
        public async Task<IActionResult> GetByUsername(string username)
        {
            var profile = await _trainerService.GetByUsernameAsync(username);
            if (profile == null)
                return NotFound($"Trainer profile with username {username} was not found.");

            return Ok(profile);
        }

        [Authorize(Roles = "Trener")]
        [HttpGet("me")]
        public async Task<IActionResult> GetMe()
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var profile = await _trainerService.GetByUserIdAsync(currentUserId);

            if (profile == null)
                return NotFound("Trainer profile for current user was not found.");

            return Ok(profile);
        }

        [Authorize(Roles = "Admin,Trener")]
        [HttpPost]
        public async Task<IActionResult> Create([FromForm] CreateTrainerProfileDto dto, IFormFile? image)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (!User.IsInRole("Admin") && dto.UserId != currentUserId)
                return Forbid();

            try
            {
                var created = await _trainerService.CreateAsync(dto, image);
                if (created == null)
                    return BadRequest("Could not create trainer profile.");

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
                return Conflict(ex.Message);
            }
        }

        [Authorize(Roles = "Admin,Trener")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateTrainerProfileDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var existing = await _trainerService.GetByIdAsync(id);
            if (existing == null)
                return NotFound($"Trainer profile with ID {id} was not found.");

            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (!User.IsInRole("Admin") && existing.UserId != currentUserId)
                return Forbid();

            var updated = await _trainerService.UpdateAsync(id, dto);
            if (updated == null)
                return NotFound($"Trainer profile with ID {id} was not found.");

            return Ok(updated);
        }

        [Authorize(Roles = "Admin,Trener")]
        [HttpGet("{id:int}/active")]
        public async Task<IActionResult> IsActive(int id)
        {
            var isActive = await _trainerService.IsTrainerActiveAsync(id);
            return Ok(new { isActive });
        }
    }
}
