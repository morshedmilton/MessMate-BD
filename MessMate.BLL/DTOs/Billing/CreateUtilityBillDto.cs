using System.ComponentModel.DataAnnotations;

namespace MessMate.BLL.DTOs.Billing
{
    public class CreateUtilityBillDto
    {
        [Required]
        [RegularExpression(@"^[0-9]{4}-(0[1-9]|1[0-2])$")]
        public string Month { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(Rent|Gas|Electricity|Maid|Wifi|Other)$")]
        public string Category { get; set; } = string.Empty;

        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal Amount { get; set; }

        public string? Note { get; set; }
    }
}