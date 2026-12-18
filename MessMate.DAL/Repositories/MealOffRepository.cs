using MessMate.DAL.EF;
using MessMate.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace MessMate.DAL.Repositories
{
    public interface IMealOffRepository
    {
        Task AddMealOffAsync(MealOffRequest request);

        Task<List<MealOffRequest>> GetMealOffsByMessAsync(int messId);

        Task<MealOffRequest?> GetMealOffByIdAsync(int id, int messId);

        Task UpdateMealOffAsync(MealOffRequest request);
    }

    public class MealOffRepository : IMealOffRepository
    {
        private readonly AppDbContext _context;

        public MealOffRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddMealOffAsync(MealOffRequest request)
        {
            await _context.MealOffRequests.AddAsync(request);
            await _context.SaveChangesAsync();
        }

        public async Task<List<MealOffRequest>> GetMealOffsByMessAsync(int messId)
        {
            // Newest request first, so the manager sees what needs a decision at the top.
            List<MealOffRequest> requests = await _context.MealOffRequests
                .AsNoTracking()
                .Where(r => r.MessId == messId)
                .OrderByDescending(r => r.Id)
                .ToListAsync();

            return requests;
        }

        public async Task<MealOffRequest?> GetMealOffByIdAsync(int id, int messId)
        {
            MealOffRequest? request = await _context.MealOffRequests
                .FirstOrDefaultAsync(r => r.Id == id && r.MessId == messId);

            return request;
        }

        public async Task UpdateMealOffAsync(MealOffRequest request)
        {
            _context.Entry(request).State = EntityState.Modified;
            await _context.SaveChangesAsync();
        }
    }
}
