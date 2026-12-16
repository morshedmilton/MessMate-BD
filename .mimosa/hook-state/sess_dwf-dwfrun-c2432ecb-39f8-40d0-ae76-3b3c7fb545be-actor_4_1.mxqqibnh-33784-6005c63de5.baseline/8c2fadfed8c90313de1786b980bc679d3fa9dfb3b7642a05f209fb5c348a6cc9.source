namespace MessMate.DAL.Model;

public class User
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    // Holds "MessManager" or "Boarder"; the JWT Role claim is filled from here.
    public string Role { get; set; } = "Boarder";

    public bool IsEmailVerified { get; set; }

    // Nullable because a user has no mess until they create or join one.
    public int? MessId { get; set; }

    public DateTime CreatedAt { get; set; }
}
