namespace MessMate.BLL.DTOs.Mess;

public class MessDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string Currency { get; set; } = string.Empty;

    public int ManagerId { get; set; }

    public string ManagerName { get; set; } = string.Empty;

    public int MemberCount { get; set; }

    public DateTime CreatedAt { get; set; }
}
