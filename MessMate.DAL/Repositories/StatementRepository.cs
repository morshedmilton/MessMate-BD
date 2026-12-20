using MessMate.DAL.EF;
using MessMate.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace MessMate.DAL.Repositories
{
    public class StatementRepository : IStatementRepository
    {
        private readonly AppDbContext _context;

        public StatementRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<User>> GetMembersAsync(int messId)
        {
            var members = await _context.Users
                .Where(u => u.MessId == messId)
                .ToListAsync();

            return members;
        }

        public async Task<List<MealEntry>> GetMealsAsync(
            int messId, DateOnly startDate, DateOnly endDate)
        {
            var meals = await _context.MealEntries
                .Where(m => m.MessId == messId
                    && m.MealDate >= startDate
                    && m.MealDate < endDate)
                .ToListAsync();

            return meals;
        }

        public async Task<List<BazarExpense>> GetApprovedBazarAsync(
            int messId, DateOnly startDate, DateOnly endDate)
        {
            var expenses = await _context.BazarExpenses
                .Where(b => b.MessId == messId
                    && b.Status == "Approved"
                    && b.ExpenseDate >= startDate
                    && b.ExpenseDate < endDate)
                .ToListAsync();

            return expenses;
        }

        public async Task<List<MemberDeposit>> GetApprovedDepositsAsync(
            int messId, DateOnly startDate, DateOnly endDate)
        {
            var deposits = await _context.MemberDeposits
                .Where(d => d.MessId == messId
                    && d.Status == "Approved"
                    && d.DepositDate >= startDate
                    && d.DepositDate < endDate)
                .ToListAsync();

            return deposits;
        }

        public async Task<List<MonthlyStatement>> GetByMonthAsync(
            int messId, string month)
        {
            var statements = await _context.MonthlyStatements
                .Where(s => s.MessId == messId
                    && s.Month == month)
                .ToListAsync();

            return statements;
        }

        public async Task<MonthlyStatement?> GetMyStatementAsync(
            int messId, int userId, string month)
        {
            var statement = await _context.MonthlyStatements
                .FirstOrDefaultAsync(s => s.MessId == messId
                    && s.UserId == userId
                    && s.Month == month);

            return statement;
        }

        public async Task ReplaceStatementsAsync(
            int messId, string month,
            List<MonthlyStatement> statements)
        {
            var existingStatements = await _context.MonthlyStatements
                .Where(s => s.MessId == messId
                    && s.Month == month)
                .ToListAsync();

            // Replace old statements when the month is recalculated.
            _context.MonthlyStatements.RemoveRange(existingStatements);

            await _context.MonthlyStatements.AddRangeAsync(statements);

            await _context.SaveChangesAsync();
        }
    }
}