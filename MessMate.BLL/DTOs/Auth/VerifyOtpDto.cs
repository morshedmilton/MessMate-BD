using System.ComponentModel.DataAnnotations;

namespace MessMate.BLL.DTOs.Auth;

public class VerifyOtpDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    public string OtpCode { get; set; } = string.Empty;
}
