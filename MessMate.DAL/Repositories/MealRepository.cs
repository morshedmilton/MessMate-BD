using MessMate.DAL.EF;
using MessMate.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace MessMate.DAL.Repositories
{
    public interface IMealRepository
    {
        Task AddMealAsync(MealEntry meal);

        Task<List<MealEntry>> GetMealsByMessAndMonthAsync(int messId, int year, int month);

        Task<MealEntry?> GetMealByIdAsync(int id, int messId);

        Task UpdateMealAsync(MealEntry meal);

        Task DeleteMealAsync(MealEntry meal);

        Task<bool> ExistsAsync(int messId, int userId, DateOnly mealDate);
    }

    public class MealRepository : IMealRepository
    {
        private readonly AppDbContext _context;

        public MealRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddMealAsync(MealEntry meal)
        {
            await _context.MealEntries.AddAsync(meal);
            await _context.SaveChangesAsync();
        }

        public async Task<List<MealEntry>> GetMealsByMessAndMonthAsync(int messId, int year, int month)
        {
            // First day of the month up to (not including) the first day of the next month.
            DateOnly firstDay = new DateOnly(year, month, 1);
            DateOnly nextMonth = firstDay.AddMonths(1);

            // The list is read-only, so tracking is switched off.
            List<MealEntry> meals = await _context.MealEntries
                .AsNoTracking()
                .Where(e => e.MessId == messId && e.MealDate >= firstDay && e.MealDate < nextMonth)
                .OrderBy(e => e.MealDate)
                .ThenBy(e => e.UserId)
                .ToListAsync();

            return meals;
        }

        public async Task<MealEntry?> GetMealByIdAsync(int id, int messId)
        {
            // Filtering by MessId too means another mess's id looks like "not found".
            MealEntry? meal = await _context.MealEntries
                .FirstOrDefaultAsync(e => e.Id == id && e.MessId == messId);

            return meal;
        }

        public async Task UpdateMealAsync(MealEntry meal)
        {
            _context.Entry(meal).State = EntityState.Modified;
            await _context.SaveChangesAsync();
        }

        public async Task DeleteMealAsync(MealEntry meal)
        {
            _context.MealEntries.Remove(meal);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> ExistsAsync(int messId, int userId, DateOnly mealDate)
        {
            // One entry per member per day, so the duplicate check needs all three keys.
            bool exists = await _context.MealEntries
                .AnyAsync(e => e.MessId == messId && e.UserId == userId && e.MealDate == mealDate);

            return exists;
        }
    }
}
