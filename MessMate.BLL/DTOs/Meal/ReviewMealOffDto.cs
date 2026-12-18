using System.ComponentModel.DataAnnotations;

namespace MessMate.BLL.DTOs.Meal
{
    public class ReviewMealOffDto
    {
        // Only "Approved" or "Rejected" is accepted; the service checks it.
        [Required]
        public string Status { get; set; } = string.Empty;
    }
}
