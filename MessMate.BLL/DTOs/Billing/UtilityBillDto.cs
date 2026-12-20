namespace MessMate.BLL.DTOs.Billing
{
    public class UtilityBillDto
    {
        public int Id { get; set; }

        public int MessId { get; set; }

        public string Month { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public string Note { get; set; } = string.Empty;

        public int AddedByUserId { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}