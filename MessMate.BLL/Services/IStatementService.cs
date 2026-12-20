using MessMate.BLL.DTOs.Billing;

namespace MessMate.BLL.Services
{
    public interface IStatementService
    {
        Task<List<MonthlyStatementDto>> GenerateAsync(
            int messId, string month);

        Task<List<MonthlyStatementDto>> GetByMonthAsync(
            int messId, string month);

        Task<MonthlyStatementDto?> GetMyStatementAsync(
            int messId, int userId, string month);
    }
}