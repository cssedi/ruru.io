using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ruru_api.common;
using ruru_api.DTOs.Auth;
using ruru_api.services.AuthService;

namespace ruru_api.controller
{
    [Route("api/[controller]")]
    [ApiController]
    [EnableRateLimiting(RateLimitPolicy)]
    public class AuthController : ControllerBase
    {
        public const string RateLimitPolicy = "auth";

        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterUserRequestBody dto)
        {
            var result = await _authService.CreateUserAsync(dto);

            if (!result.Succeeded)
            {
                return BadRequest(new ErrorResponse(result.Errors));
            }

            return Ok(result.Value);
        }

        [HttpPost("login")]
        public async Task<IActionResult> SignIn(SignInRequestBody dto)
        {
            var result = await _authService.SignInAsync(dto);

            if (!result.Succeeded)
            {
                return BadRequest(new ErrorResponse(result.Errors));
            }

            return Ok(result.Value);
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordRequestBody dto)
        {
            var result = await _authService.ForgotPasswordAsync(dto);

            if (!result.Succeeded)
            {
                return BadRequest(new ErrorResponse(result.Errors));
            }

            return Ok(result.Value);
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequestBody dto)
        {
            var result = await _authService.ResetPasswordAsync(dto);

            if (!result.Succeeded)
            {
                return BadRequest(new ErrorResponse(result.Errors));
            }

            return Ok(result.Value);
        }

        // POST, because a DELETE request can't reliably carry the password.
        [Authorize]
        [HttpPost("delete-account")]
        public async Task<IActionResult> DeleteAccount(DeleteAccountRequestBody dto)
        {
            var result = await _authService.DeleteAccountAsync(User.GetUserId(), dto);

            if (!result.Succeeded)
            {
                return BadRequest(new ErrorResponse(result.Errors));
            }

            return Ok(result.Value);
        }
    }
}
