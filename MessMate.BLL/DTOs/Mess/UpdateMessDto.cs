using System.ComponentModel.DataAnnotations;

namespace MessMate.BLL.DTOs.Mess;

public class UpdateMessDto
{
    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Address { get; set; } = string.Empty;
}
