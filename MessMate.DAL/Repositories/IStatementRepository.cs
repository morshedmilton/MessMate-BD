using MessMate.DAL.Model;

namespace MessMate.DAL.Repositories
{
    public interface IStatementRepository
    {
        Task<List<User>> GetMembersAsync(int messId);

        Task<List<MealEntry>> GetMealsAsync(
            int messId, DateOnly startDate, DateOnly endDate);

        Task<List<BazarExpense>> GetApprovedBazarAsync(
            int messId, DateOnly startDate, DateOnly endDate);

        Task<List<MemberDeposit>> GetApprovedDepositsAsync(
            int messId, DateOnly startDate, DateOnly endDate);

        Task<List<MonthlyStatement>> GetByMonthAsync(
            int messId, string month);

        Task<MonthlyStatement?> GetMyStatementAsync(
            int messId, int userId, string month);

        Task ReplaceStatementsAsync(
            int messId, string month,
            List<MonthlyStatement> statements);
    }
}