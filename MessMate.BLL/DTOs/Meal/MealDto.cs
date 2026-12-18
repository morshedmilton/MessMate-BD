namespace MessMate.BLL.DTOs.Meal
{
    public class MealDto
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        // Filled by the service from the member list, because MealEntry only stores the id.
        public string UserName { get; set; } = string.Empty;

        public DateOnly MealDate { get; set; }

        public decimal Breakfast { get; set; }

        public decimal Lunch { get; set; }

        public decimal Dinner { get; set; }

        public decimal TotalMeals { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
