namespace MessMate.BLL.DTOs.Meal
{
    // The date stays fixed on purpose: moving an entry to another day could clash with the one-entry-per-day rule.
    public class UpdateMealDto
    {
        public decimal Breakfast { get; set; }

        public decimal Lunch { get; set; }

        public decimal Dinner { get; set; }
    }
}
