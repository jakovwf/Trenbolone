using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class UserMembershipController : ControllerBase
    {
        private readonly IUserMembershipService _userMembershipService;

        public UserMembershipController(IUserMembershipService userMembershipService)
        {
            _userMembershipService = userMembershipService;
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var memberships = await _userMembershipService.GetAllAsync();
            return Ok(memberships);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var membership = await _userMembershipService.GetByIdAsync(id);

            if (membership is null)
                return NotFound($"Membership with ID {id} not found.");

            return Ok(membership);
        }

        [Authorize(Roles = "Admin,Korisnik,Radnik")]
        [HttpGet("user/{userId}/active")]
        public async Task<IActionResult> GetActiveByUserId(int userId)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole   = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && currentRole != "Radnik" && currentUserId != userId)
                return Forbid();

            var membership = await _userMembershipService.GetActiveByUseridAsync(userId);

            if (membership is null)
                return NotFound($"No active membership found for user with ID {userId}.");

            return Ok(membership);
        }

        [Authorize(Roles = "Admin,Korisnik,Radnik")]
        [HttpGet("user/{userId}/valid")]
        public async Task<IActionResult> IsMembershipValid(int userId)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole   = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && currentRole != "Radnik" && currentUserId != userId)
                return Forbid();

            var isValid = await _userMembershipService.IsMembershipValidAsync(userId);
            return Ok(new { UserId = userId, IsValid = isValid });
        }

        [Authorize(Roles = "Admin,Radnik")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateUserMembershipDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var created = await _userMembershipService.CreateAsync(dto);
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
        }
    }
}
