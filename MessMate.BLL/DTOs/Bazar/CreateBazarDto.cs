using System.ComponentModel.DataAnnotations;

namespace MessMate.BLL.DTOs.Bazar
{
    public class CreateBazarDto
    {
        [Required]
        public DateOnly? ExpenseDate { get; set; }

        [Required]
        [StringLength(500)]
        public string ItemsDescription { get; set; } = string.Empty;

        // No zero or negative bazar; the upper limit only stops typing mistakes.
        [Range(0.01, 10000000)]
        public decimal Amount { get; set; }

        [Required]
        [RegularExpression("^(MessFund|PersonalPocket)$", ErrorMessage = "PaidFrom must be MessFund or PersonalPocket")]
        public string PaidFrom { get; set; } = "MessFund";
    }
}