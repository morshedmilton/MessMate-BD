namespace MessMate.BLL.DTOs.Mess;

public class InvitePreviewDto
{
    public string MessName { get; set; } = string.Empty;

    public string MessAddress { get; set; } = string.Empty;

    public string ManagerName { get; set; } = string.Empty;

    // False when the link is expired, used or already accepted.
    public bool IsValid { get; set; }

    public string Message { get; set; } = string.Empty;
}
