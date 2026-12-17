namespace MessMate.DAL.Model;

public class OtpVerification
{
    public int Id { get; set; }

    public int UserId { get; set; }

    // Stored so we can resend the code without another database lookup.
    public string Email { get; set; } = string.Empty;

    // Six digit code sent by email.
    public string OtpCode { get; set; } = string.Empty;

    // "Register" or "ForgotPassword".
    public string Purpose { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public bool IsUsed { get; set; }

    public DateTime CreatedAt { get; set; }
}
