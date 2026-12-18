namespace MessMate.BLL.DTOs.Bazar
{
    public class DepositResult
    {
        public bool Success { get; set; }

        // True when the id is not in this mess, so the controller can answer 404 instead of 400.
        public bool NotFound { get; set; }

        public string Message { get; set; } = string.Empty;

        public DepositDto? Deposit { get; set; }
    }
}