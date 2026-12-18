using System.ComponentModel.DataAnnotations;

namespace MessMate.BLL.DTOs.Meal
{
    public class CreateMealDto
    {
        // Format yyyy-MM-dd; the member comes from the JWT, never from the body.
        [Required]
        public DateOnly MealDate { get; set; }

        // Halves are allowed (for example 0.5), so these are decimals.
        public decimal Breakfast { get; set; }

        public decimal Lunch { get; set; }

        public decimal Dinner { get; set; }
    }
}
