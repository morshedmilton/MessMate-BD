namespace MessMate.DAL.Model;

public class FixedUtilityBill
{
    public int Id { get; set; }

    public int MessId { get; set; }

    // Billing month in "YYYY-MM" format, e.g. "2026-12".
    public string Month { get; set; } = string.Empty;

    // "Rent", "Gas", "Electricity", "Maid", "Wifi" or "Other".
    public string Category { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Note { get; set; } = string.Empty;

    public int AddedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }
}
