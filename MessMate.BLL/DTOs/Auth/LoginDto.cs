using System.ComponentModel.DataAnnotations;

namespace MessMate.BLL.DTOs.Auth;

public class LoginDto
{
    // One field for both cases: the user may type an email or a username.
    [Required]
    public string EmailOrUsername { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
