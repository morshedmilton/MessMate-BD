namespace MessMate.DAL.Model;

public class BazarExpense
{
    public int Id { get; set; }

    public int MessId { get; set; }

    public int BuyerUserId { get; set; }

    public DateOnly ExpenseDate { get; set; }

    public string ItemsDescription { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    // "MessFund" (reimbursed later) or "PersonalPocket" (becomes a deposit).
    public string PaidFrom { get; set; } = "MessFund";

    // "Pending", "Approved" or "Rejected".
    public string Status { get; set; } = "Pending";

    public int? ApprovedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }
}
