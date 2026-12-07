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
    public class PaymentController : ControllerBase
    {
        private readonly IPaymentService _paymentService;

        public PaymentController(IPaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        [Authorize(Roles = "Admin,Korisnik")]
        [HttpPost("create-intent")]
        public async Task<IActionResult> CreatePaymentIntent([FromBody] CreatePaymentIntentDto dto)
        {
            try
            {
                var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var isAdmin = User.IsInRole("Admin");
                var result = await _paymentService.CreatePaymentIntentAsync(dto.OrderId, currentUserId, isAdmin);
                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        [Authorize(Roles = "Admin,Korisnik")]
        [HttpPost("confirm")]
        public async Task<IActionResult> ConfirmPayment([FromQuery] string paymentIntentId)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var isAdmin = User.IsInRole("Admin");
            var success = await _paymentService.ConfirmPaymentAsync(paymentIntentId, currentUserId, isAdmin);

            if (!success)
                return BadRequest("Plaćanje nije uspješno ili narudžba nije pronađena.");

            return Ok(new { message = "Plaćanje uspješno potvrđeno." });
        }

        [Authorize(Roles = "Admin,Korisnik")]
        [HttpPost("failed")]
        public async Task<IActionResult> HandleFailedPayment([FromQuery] string paymentIntentId)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var isAdmin = User.IsInRole("Admin");
            var success = await _paymentService.HandleFailedPaymentAsync(paymentIntentId, currentUserId, isAdmin);

            if (!success)
                return BadRequest("Narudžba nije pronađena.");

            return Ok(new { message = "Plaćanje neuspješno, narudžba otkazana." });
        }
    }
}

