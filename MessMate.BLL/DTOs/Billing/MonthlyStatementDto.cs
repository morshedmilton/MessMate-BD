namespace MessMate.BLL.DTOs.Billing
{
    public class MonthlyStatementDto
    {
        public int Id { get; set; }

        public int MessId { get; set; }

        public int UserId { get; set; }

        public string MemberName { get; set; } = string.Empty;

        public string Month { get; set; } = string.Empty;

        public decimal TotalMeals { get; set; }

        public decimal MealRate { get; set; }

        public decimal MealCost { get; set; }

        public decimal UtilityShare { get; set; }

        public decimal TotalDeposit { get; set; }

        public decimal FinalBalance { get; set; }

        public string BalanceStatus { get; set; } = string.Empty;

        public DateTime GeneratedAt { get; set; }
    }
}