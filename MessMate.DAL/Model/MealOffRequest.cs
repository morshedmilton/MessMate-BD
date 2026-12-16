namespace MessMate.DAL.Model;

public class MealOffRequest
{
    public int Id { get; set; }

    public int MessId { get; set; }

    public int UserId { get; set; }

    public DateOnly FromDate { get; set; }

    public DateOnly ToDate { get; set; }

    public string Reason { get; set; } = string.Empty;

    // "Pending", "Approved" or "Rejected".
    public string Status { get; set; } = "Pending";

    public int? ReviewedByUserId { get; set; }

    public DateTime? ReviewedAt { get; set; }
}
