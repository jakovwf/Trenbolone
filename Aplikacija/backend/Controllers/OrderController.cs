using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Models;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class OrderController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrderController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [Authorize(Roles = "Admin,Radnik")]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var orders = await _orderService.GetAllAsync();
            return Ok(orders);
        }

        [Authorize(Roles = "Admin,Korisnik,Radnik")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var order = await _orderService.GetByIdAsync(id);

            if (order is null)
                return NotFound($"Narudžba sa ID-em {id} nije pronađena.");

            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole   = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && currentRole != "Radnik" && order.UserId != currentUserId)
                return Forbid();

            return Ok(order);
        }

        [Authorize(Roles = "Admin,Korisnik,Radnik")]
        [HttpGet("user/{userId:int}")]
        public async Task<IActionResult> GetByUserId(int userId)
        {
            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole   = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && currentRole != "Radnik" && currentUserId != userId)
                return Forbid();

            var orders = await _orderService.GetByUserIdAsync(userId);
            return Ok(orders);
        }

        [Authorize(Roles = "Admin,Korisnik")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateOrderDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var currentUserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var currentRole   = User.FindFirstValue(ClaimTypes.Role);

            if (currentRole != "Admin" && dto.UserId != currentUserId)
                return Forbid();

            try
            {
                var created = await _orderService.CreateAsync(dto);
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

        [Authorize(Roles = "Admin,Radnik")]
        [HttpPatch("{id:int}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateOrderStatusDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var updated = await _orderService.UpdateStatusAsync(id, dto.Status);

            if (updated is null)
                return NotFound($"Narudžba sa ID-em {id} nije pronađena.");

            return Ok(updated);
        }
    }
}
