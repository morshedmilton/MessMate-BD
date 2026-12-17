using MessMate.BLL.DTOs.Auth;
using MessMate.BLL.Services;
using Microsoft.AspNetCore.Mvc;

namespace MessMate.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDto dto)
        {
            AuthResult result = await _authService.RegisterAsync(dto);

            if (result.Success == false)
            {
                return BadRequest(new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }

        [HttpPost("verify-otp")]
        public async Task<IActionResult> VerifyOtp(VerifyOtpDto dto)
        {
            AuthResult result = await _authService.VerifyOtpAsync(dto);

            if (result.Success == false)
            {
                return BadRequest(new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }

        [HttpPost("resend-otp")]
        public async Task<IActionResult> ResendOtp(ResendOtpDto dto)
        {
            AuthResult result = await _authService.ResendOtpAsync(dto);

            if (result.Success == false)
            {
                return BadRequest(new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDto dto)
        {
            AuthResult result = await _authService.LoginAsync(dto);

            if (result.Success == false)
            {
                // Login failures all answer 400, so a wrong password and a wrong email look the same to a stranger.
                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto dto)
        {
            AuthResult result = await _authService.ForgotPasswordAsync(dto);

            if (result.Success == false)
            {
                // The only way this flow fails is an unknown email, so 404 is the honest status.
                return NotFound(new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordDto dto)
        {
            AuthResult result = await _authService.ResetPasswordAsync(dto);

            if (result.Success == false)
            {
                return BadRequest(new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }
    }
}
