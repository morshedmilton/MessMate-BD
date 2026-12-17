namespace MessMate.DAL.Model;

public class MonthlyStatement
{
    public int Id { get; set; }

    public int MessId { get; set; }

    public int UserId { get; set; }

    // "YYYY-MM" month this snapshot belongs to.
    public string Month { get; set; } = string.Empty;

    public decimal TotalMeals { get; set; }

    public decimal MealRate { get; set; }

    public decimal MealCost { get; set; }

    public decimal UtilityShare { get; set; }

    public decimal TotalDeposit { get; set; }

    // Positive means the member gets money back, negative means they owe.
    public decimal FinalBalance { get; set; }

    public DateTime GeneratedAt { get; set; }
}
