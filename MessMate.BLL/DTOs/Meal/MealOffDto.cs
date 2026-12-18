namespace MessMate.BLL.DTOs.Meal
{
    public class MealOffDto
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        // Filled by the service from the member list.
        public string UserName { get; set; } = string.Empty;

        public DateOnly FromDate { get; set; }

        public DateOnly ToDate { get; set; }

        public string Reason { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public int? ReviewedByUserId { get; set; }

        public DateTime? ReviewedAt { get; set; }
    }
}
