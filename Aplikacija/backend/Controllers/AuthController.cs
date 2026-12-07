using Microsoft.AspNetCore.Mvc;
using TrenboloneAPI.DTOs;
using TrenboloneAPI.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using TrenboloneAPI.Settings;
using Microsoft.AspNetCore.Mvc;
using TrenboloneAPI.Services.Implementations.Interfaces;
using Microsoft.AspNetCore.Mvc;
namespace TrenboloneAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly JwtSettings _jwtSettings;

        public AuthController(IAuthService authService, IOptions<JwtSettings> jwtSettings)
        {
            _authService = authService;
            _jwtSettings = jwtSettings.Value;
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register(CreateUserDto createUserDto)
        {
            var result = await _authService.RegisterAsync(createUserDto);

            if (result == null)
                return BadRequest("Korisnik sa ovim email-om ili korisničkim imenom već postoji.");

            SetRefreshTokenCookie(result.RefreshToken);

            return Ok(new
            {
                accessToken = result.AccessToken,
                user        = result.User
            });
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto loginDto)
        {
            var result = await _authService.LoginAsync(loginDto);

            if (result == null)
                return Unauthorized("Pogrešan username/email ili lozinka.");

            SetRefreshTokenCookie(result.RefreshToken);

            return Ok(new
            {
                accessToken = result.AccessToken,
                user        = result.User
            });
        }

        [AllowAnonymous]
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh()
        {
            var refreshToken = Request.Cookies["refreshToken"];

            if (string.IsNullOrEmpty(refreshToken))
                return Unauthorized("Refresh token nije pronađen.");

            var result = await _authService.RefreshAsync(refreshToken);

            if (result == null)
                return Unauthorized("Refresh token je nevažeći ili je istekao.");

            SetRefreshTokenCookie(result.RefreshToken);

            return Ok(new { accessToken = result.AccessToken });
        }

        
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var refreshToken = Request.Cookies["refreshToken"];

            if (!string.IsNullOrEmpty(refreshToken))
                await _authService.LogoutAsync(refreshToken);

            Response.Cookies.Delete("refreshToken", CreateDeleteCookieOptions());

            return Ok("Uspešno ste se odjavili.");
        }

        private void SetRefreshTokenCookie(string token)
        {
            Response.Cookies.Append("refreshToken", token, new CookieOptions
            {
                HttpOnly = true,
                Secure   = Request.IsHttps,
                SameSite = SameSiteMode.Lax,
                Expires  = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiryDays)
            });
        }

        private CookieOptions CreateDeleteCookieOptions()
        {
            return new CookieOptions
            {
                HttpOnly = true,
                Secure   = Request.IsHttps,
                SameSite = SameSiteMode.Lax
            };
        }
        [Authorize(Roles = "Admin")]
        [HttpPost("register-worker")]
        public async Task<IActionResult> RegisterWorker([FromBody] CreateWorkerDto workerDto)
        {
            var result = await _authService.RegisterWorkerAsync(workerDto);

            if (result is null)
                return BadRequest("Korisnik sa tim emailom ili korisnickim imenom vec postoji.");

            return Ok(result);
        }
    }
    
}
