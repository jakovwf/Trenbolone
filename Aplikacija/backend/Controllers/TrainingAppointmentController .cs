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
    public class TrainingAppointmentController : ControllerBase
    {
        private readonly ITrainingAppointmentService _service;
        private readonly ProjContext _context;
       

        public TrainingAppointmentController(ITrainingAppointmentService service, ProjContext context)
        {
            _service = service;
            _context = context;
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var result = await _service.GetAllAsync();
            return Ok(result);
        }

        [Authorize(Roles = "Admin,Trener,Korisnik")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _service.GetByIdAsync(id);
            if (result == null)
                return NotFound($"Appointment with ID {id} was not found.");

            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && result.UserId != currentUserId && result.TrainerUserId != currentUserId)
                return Forbid();

            return Ok(result);
        }

        [Authorize(Roles = "Admin,Korisnik")]
        [HttpGet("user/{userId:int}")]
        public async Task<IActionResult> GetByUser(int userId)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && currentUserId != userId)
                return Forbid();

            var result = await _service.GetByUserIdAsync(userId);
            return Ok(result);
        }

        [Authorize(Roles = "Admin,Korisnik")]
        [HttpGet("user/{userId:int}/paged")]
        public async Task<IActionResult> GetByUserPaged(
            int userId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && currentUserId != userId)
                return Forbid();

            return Ok(await _service.GetByUserIdPagedAsync(userId, page, pageSize));
        }

        [Authorize(Roles = "Admin,Trener")]
        [HttpGet("trainer/{trainerProfileId:int}")]
        public async Task<IActionResult> GetByTrainer(int trainerProfileId)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin")
            {
                var ownsProfile = await _context.TrainerProfiles
                    .AnyAsync(p => p.ID == trainerProfileId && p.user_id == currentUserId);
                if (!ownsProfile)
                    return Forbid();
            }

            var result = await _service.GetByTrainerIdAsync(trainerProfileId);
            return Ok(result);
        }

        [Authorize(Roles = "Admin,Korisnik")]
        [HttpPost("book")]
        public async Task<IActionResult> Book([FromBody] CreateTrainingAppointmentDto dto)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin")
            {
                dto.UserId = currentUserId;
                ModelState.Remove(nameof(CreateTrainingAppointmentDto.UserId));
            }

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var created = await _service.BookAsync(dto);
                if (created == null)
                    return BadRequest("Appointment is not available or user does not exist.");

                return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Authorize(Roles = "Admin,Trener")]
        [HttpPut("{id:int}/accept")]
        public async Task<IActionResult> Accept(int id)
        {
            var appointment = await _service.GetByIdAsync(id);
            if (appointment == null)
                return NotFound($"Appointment with ID {id} was not found.");

            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (!User.IsInRole("Admin") && appointment.TrainerUserId != currentUserId)
                return Forbid();

            var updated = await _service.AcceptAsync(id);
            if (updated == null)
                return BadRequest("Only scheduled appointments can be accepted.");

            return Ok(updated);
        }

        [Authorize(Roles = "Admin,Trener")]
        [HttpPut("{id:int}/complete")]
        public async Task<IActionResult> Complete(int id)
        {
            var appointment = await _service.GetByIdAsync(id);
            if (appointment == null)
                return NotFound($"Appointment with ID {id} was not found.");

            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (!User.IsInRole("Admin") && appointment.TrainerUserId != currentUserId)
                return Forbid();

            try
            {
                var updated = await _service.CompleteAsync(id);
                if (updated == null)
                    return BadRequest("Cancelled or completed appointments cannot be completed again.");

                return Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Authorize(Roles = "Admin,Korisnik,Trener")]
        [HttpPut("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            var appointment = await _service.GetByIdAsync(id);
            if (appointment == null)
                return BadRequest("Appointment was not found or already cancelled.");

            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && appointment.UserId != currentUserId && appointment.TrainerUserId != currentUserId)
                return Forbid();

            var success = await _service.CancelAsync(id);
            if (!success)
                return BadRequest("Appointment was not found or already cancelled.");

            return NoContent();
        }
    }
}
