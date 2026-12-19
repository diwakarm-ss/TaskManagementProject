
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Shared.DTOs.Auth;
using TaskManagement.Business.Services.Interfaces;

namespace TaskManagement.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Register(
            RegisterRequestDto dto)
        {
            var errors = await _authService.RegisterAsync(dto, HttpContext.RequestAborted);

            if (errors.Count > 0)
            {
                foreach (var error in errors)
                    ModelState.AddModelError("registration", error);

                return ValidationProblem(ModelState);
            }

            return Ok(new
            {
                Message = "User registered successfully."
            });
        }
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login(LoginRequestDto dto)
        {
            var result = await _authService.LoginAsync(dto, HttpContext.RequestAborted);

            if (result == null)
            {
                return Problem(detail: "Invalid email or password.", statusCode: StatusCodes.Status401Unauthorized);
            }

            return Ok(result);
        }


        [HttpPost("logout")]
        [AllowAnonymous]
        public async Task<IActionResult> Logout(RefreshTokenRequestDto dto)
        {
            await _authService.LogoutAsync(dto, HttpContext.RequestAborted);
            return NoContent();
        }

        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<IActionResult> Refresh(RefreshTokenRequestDto dto)
        {
            var result = await _authService.RefreshAsync(dto, HttpContext.RequestAborted);

            if (result == null)
            {
                return Problem(detail: "Invalid or expired refresh token.", statusCode: StatusCodes.Status401Unauthorized);
            }

            return Ok(result);
        }

    }
}
