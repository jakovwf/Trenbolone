using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Services.Interfaces;

namespace TrenboloneAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GymSettingsController : ControllerBase
    {
        private readonly IGymSettingsService _service;

        public GymSettingsController(IGymSettingsService service)
        {
            _service = service;
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Get()
        {
            return Ok(await _service.GetAsync());
        }

        [Authorize(Roles = "Admin")]
        [HttpPut]
        public async Task<IActionResult> Update([FromBody] UpdateGymSettingsDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            return Ok(await _service.UpdateAsync(dto));
        }
    }
}
