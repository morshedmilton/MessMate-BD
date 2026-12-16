using System.ComponentModel.DataAnnotations;

namespace MessMate.BLL.DTOs.Auth;

public class ResendOtpDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}
