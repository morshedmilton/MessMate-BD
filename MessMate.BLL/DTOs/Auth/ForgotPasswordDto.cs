using System.ComponentModel.DataAnnotations;

namespace MessMate.BLL.DTOs.Auth;

public class ForgotPasswordDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}
