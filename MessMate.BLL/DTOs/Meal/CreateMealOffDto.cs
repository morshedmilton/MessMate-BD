using System.ComponentModel.DataAnnotations;

namespace MessMate.BLL.DTOs.Meal
{
    public class CreateMealOffDto
    {
        [Required]
        public DateOnly FromDate { get; set; }

        [Required]
        public DateOnly ToDate { get; set; }

        [Required]
        public string Reason { get; set; } = string.Empty;
    }
}
