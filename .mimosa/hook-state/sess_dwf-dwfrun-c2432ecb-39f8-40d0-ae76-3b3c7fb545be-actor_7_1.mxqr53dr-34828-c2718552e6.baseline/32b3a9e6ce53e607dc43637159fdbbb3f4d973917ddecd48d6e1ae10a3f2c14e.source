namespace MessMate.DAL.Model;

public class MealEntry
{
    public int Id { get; set; }

    public int MessId { get; set; }

    public int UserId { get; set; }

    public DateOnly MealDate { get; set; }

    public decimal Breakfast { get; set; }

    public decimal Lunch { get; set; }

    public decimal Dinner { get; set; }

    // Sum of the three meals, stored so monthly totals need no maths in SQL.
    public decimal TotalMeals { get; set; }

    public DateTime CreatedAt { get; set; }
}
