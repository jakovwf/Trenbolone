using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Services.Implementations.Interfaces;

namespace TrenboloneAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class MembershipController : ControllerBase
    {
        private readonly IMembershipService _membershipService;

        public MembershipController(IMembershipService membershipService)
        {
            _membershipService = membershipService;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var memberships = await _membershipService.GetAllAsync();
            return Ok(memberships);
        }

        [AllowAnonymous]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var membership = await _membershipService.GetByIdAsync(id);

            if (membership is null)
                return NotFound($"Membership with ID {id} not found.");

            return Ok(membership);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateMembershipDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var created = await _membershipService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] CreateMembershipDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var updated = await _membershipService.UpdateAsync(id, dto);

            if (updated is null)
                return NotFound($"Membership with ID {id} not found.");

            return Ok(updated);
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _membershipService.DeleteAsync(id);

            if (!deleted)
                return NotFound($"Membership with ID {id} not found.");

            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [HttpPatch("{id}/toggle")]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var membership = await _membershipService.ToggleActiveAsync(id);

            if (membership is null)
                return NotFound($"Membership with ID {id} not found.");

            return Ok(membership);
        }
    }
}
