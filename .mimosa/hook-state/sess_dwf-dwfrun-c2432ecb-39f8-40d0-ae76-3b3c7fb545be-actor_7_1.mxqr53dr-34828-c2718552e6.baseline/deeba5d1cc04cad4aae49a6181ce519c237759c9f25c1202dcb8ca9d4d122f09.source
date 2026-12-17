using System.ComponentModel.DataAnnotations;

namespace MessMate.BLL.DTOs.Auth;

public class RegisterDto
{
    [Required]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [MinLength(3)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    public string Password { get; set; } = string.Empty;

    // Defaults to Boarder; the register service must still allow only Boarder or MessManager.
    public string Role { get; set; } = "Boarder";
}
