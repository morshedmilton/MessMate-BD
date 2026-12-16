using System.ComponentModel.DataAnnotations;

namespace MessMate.BLL.DTOs.Mess;

public class InviteByUsernameDto
{
    [Required]
    public string Username { get; set; } = string.Empty;
}
