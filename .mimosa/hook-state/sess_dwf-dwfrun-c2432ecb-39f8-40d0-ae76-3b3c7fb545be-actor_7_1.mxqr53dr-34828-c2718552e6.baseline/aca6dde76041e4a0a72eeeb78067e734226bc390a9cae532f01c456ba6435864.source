using System.ComponentModel.DataAnnotations;

namespace MessMate.BLL.DTOs.Mess;

public class CreateMessDto
{
    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Address { get; set; } = string.Empty;

    // Three letter code such as BDT; defaulted so the client can leave it out.
    [MinLength(3)]
    public string Currency { get; set; } = "BDT";
}
