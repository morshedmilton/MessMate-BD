using MessMate.BLL.DTOs.Auth;

namespace MessMate.BLL.Services
{
    public interface IAuthService
    {
        Task<AuthResult> RegisterAsync(RegisterDto dto);

        Task<AuthResult> VerifyOtpAsync(VerifyOtpDto dto);

        Task<AuthResult> ResendOtpAsync(ResendOtpDto dto);

        Task<AuthResult> LoginAsync(LoginDto dto);

        Task<AuthResult> ForgotPasswordAsync(ForgotPasswordDto dto);

        Task<AuthResult> ResetPasswordAsync(ResetPasswordDto dto);
    }
}
