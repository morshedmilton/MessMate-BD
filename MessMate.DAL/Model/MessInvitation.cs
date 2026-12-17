namespace MessMate.DAL.Model;

public class MessInvitation
{
    public int Id { get; set; }

    public int MessId { get; set; }

    public int InvitedByUserId { get; set; }

    // Null for a shareable link invite, because no user is picked yet.
    public int? InvitedUserId { get; set; }

    // "Username" for a direct invite, "Link" for a shareable token.
    public string InviteType { get; set; } = string.Empty;

    // GUID text, looked up by the invitee; unique so links never collide.
    public string InviteToken { get; set; } = string.Empty;

    // "Pending", "Accepted", "Rejected" or "Expired".
    public string Status { get; set; } = "Pending";

    // Filled with Include so the invite response can show the mess name.
    public Mess? Mess { get; set; }

    // Null for link invites that never expire.
    public DateTime? ExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; }
}
