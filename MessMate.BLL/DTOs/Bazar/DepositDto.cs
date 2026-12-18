namespace MessMate.BLL.DTOs.Bazar
{
    public class DepositDto
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        // Filled by the service, same reason as BuyerName.
        public string UserName { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public DateOnly DepositDate { get; set; }

        public string Note { get; set; } = string.Empty;

        public string SourceType { get; set; } = string.Empty;

        public int? RelatedBazarExpenseId { get; set; }

        public string Status { get; set; } = string.Empty;

        public int? ApprovedByUserId { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}