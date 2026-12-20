using MessMate.DAL.EF;
using MessMate.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace MessMate.DAL.Repositories
{
    public class UtilityBillRepository : IUtilityBillRepository
    {
        private readonly AppDbContext _context;

        public UtilityBillRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<FixedUtilityBill> AddAsync(
            FixedUtilityBill bill)
        {
            await _context.FixedUtilityBills.AddAsync(bill);
            await _context.SaveChangesAsync();

            return bill;
        }

        public async Task<List<FixedUtilityBill>> GetByMonthAsync(
            int messId, string month)
        {
            var bills = await _context.FixedUtilityBills
                .Where(b => b.MessId == messId && b.Month == month)
                .ToListAsync();

            return bills;
        }

        public async Task<FixedUtilityBill?> GetByIdAsync(
            int messId, int id)
        {
            var bill = await _context.FixedUtilityBills
                .FirstOrDefaultAsync(b =>
                    b.MessId == messId && b.Id == id);

            return bill;
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(FixedUtilityBill bill)
        {
            _context.FixedUtilityBills.Remove(bill);
            await _context.SaveChangesAsync();
        }
    }
}