namespace MessMate.BLL.DTOs.Bazar
{
    public class BazarDto
    {
        public int Id { get; set; }

        public int BuyerUserId { get; set; }

        // Filled by the service because the name lives in the Users table.
        public string BuyerName { get; set; } = string.Empty;

        public DateOnly ExpenseDate { get; set; }

        public string ItemsDescription { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public string PaidFrom { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public int? ApprovedByUserId { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}