using System.ComponentModel.DataAnnotations;

namespace MessMate.BLL.DTOs.Bazar
{
    public class CreateDepositDto
    {
        [Range(0.01, 10000000)]
        public decimal Amount { get; set; }

        [Required]
        public DateOnly? DepositDate { get; set; }

        [StringLength(200)]
        public string Note { get; set; } = string.Empty;
    }
}