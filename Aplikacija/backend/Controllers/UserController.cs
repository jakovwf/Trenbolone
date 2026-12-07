using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Services.Interfaces;

namespace TrenboloneAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserResponseDto>>> GetAllUsers()
        {
            var users = await _userService.GetAllUsersAsync();
            return Ok(users);
        }

        [Authorize(Roles = "Admin,Korisnik,Trener,Radnik")]
        [HttpGet("{id}")]
        public async Task<ActionResult<UserResponseDto>> GetUser(int id)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && currentUserId != id)
                return Forbid();

            var user = await _userService.GetUsersByIdAsync(id);

            if (user == null)
                return NotFound("Korisnik nije pronadjen");

            return Ok(user);
        }

        [HttpGet("my-orders")]
        public async Task<ActionResult<PagedOrdersResponseDto>> GetMyOrders(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var orders = await _userService.GetOrdersByUserIdAsync(userId, page, pageSize);
            return Ok(orders);
        }

        [Authorize(Roles = "Admin,Korisnik,Trener,Radnik")]
        [HttpPut("{id}")]
        public async Task<ActionResult<UserResponseDto>> UpdateUser(int id, CreateUserDto updateDto)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && currentUserId != id)
                return Forbid();

            var success = await _userService.UpdateUserAsync(id, updateDto);

            if (!success)
                return NotFound("Korisnik nije pronadjen");

            var updatedUser = await _userService.GetUsersByIdAsync(id);
            return Ok(updatedUser);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("workers/{id:int}")]
        public async Task<ActionResult<UserResponseDto>> UpdateWorker(int id, UpdateWorkerDto updateDto)
        {
            try
            {
                var updatedWorker = await _userService.UpdateWorkerAsync(id, updateDto);
                if (updatedWorker is null)
                    return NotFound("Radnik nije pronađen.");

                return Ok(updatedWorker);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Authorize(Roles = "Admin,Korisnik,Trener,Radnik")]
        [HttpPut("{id}/profile-image")]
        public async Task<ActionResult<UserResponseDto>> UpdateProfileImage(int id, IFormFile image)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && currentUserId != id)
                return Forbid();

            UserResponseDto? updated;
            try
            {
                updated = await _userService.UpdateProfileImageAsync(id, image);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }

            if (updated == null)
                return NotFound("Korisnik nije pronadjen");

            return Ok(updated);
        }

        [Authorize(Roles = "Admin,Korisnik,Trener,Radnik")]
        [HttpPost("qr-code/regenerate")]
        public async Task<ActionResult<UserResponseDto>> RegenerateMyQrCode()
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var updated = await _userService.RegenerateQrCodeAsync(currentUserId);

            if (updated == null)
                return NotFound("Korisnik nije pronadjen");

            return Ok(updated);
        }

        [Authorize(Roles = "Admin,Korisnik,Trener,Radnik")]
        [HttpPut("me/password")]
        public async Task<IActionResult> ChangeMyPassword([FromBody] ChangePasswordRequestDto request)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            if (string.Equals(request.CurrentPassword, request.NewPassword, StringComparison.Ordinal))
                return BadRequest("Nova lozinka mora da se razlikuje od trenutne.");

            var success = await _userService.ChangePasswordAsync(
                currentUserId,
                request.CurrentPassword,
                request.NewPassword);

            if (!success)
                return BadRequest("Trenutna lozinka nije tačna.");

            return NoContent();
        }

        [Authorize(Roles = "Admin,Korisnik,Trener,Radnik")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> SoftDeleteUser(int id, [FromBody] DeleteUserRequestDto request)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && currentUserId != id)
                return Forbid();

            var success = await _userService.SoftDeleteUserAsync(id, request.Confirmation);

            if (!success)
                return BadRequest("Uneta potvrda nije tacna.");

            return NoContent();
        }
    }
}
