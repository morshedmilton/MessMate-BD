namespace MessMate.BLL.DTOs.Auth;

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;

    public int UserId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    // Null when the user has not created or joined a mess yet.
    public int? MessId { get; set; }

    public string? MessName { get; set; }

    public DateTime ExpiresAt { get; set; }
}
