namespace MessMate.DAL.Model;

public class MemberDeposit
{
    public int Id { get; set; }

    public int MessId { get; set; }

    public int UserId { get; set; }

    public decimal Amount { get; set; }

    public DateOnly DepositDate { get; set; }

    public string Note { get; set; } = string.Empty;

    // "Manual" or "AutoFromPersonalBazar" when generated from an approved expense.
    public string SourceType { get; set; } = "Manual";

    public int? RelatedBazarExpenseId { get; set; }

    // "Pending", "Approved" or "Rejected".
    public string Status { get; set; } = "Pending";

    public int? ApprovedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }
}
