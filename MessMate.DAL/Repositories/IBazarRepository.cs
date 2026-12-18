using MessMate.DAL.EF;
using MessMate.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace MessMate.DAL.Repositories
{
    public interface IBazarRepository
    {
        Task AddBazarAsync(BazarExpense bazar);

        Task<List<BazarExpense>> GetBazarsByMessAndMonthAsync(int messId, int year, int month);

        Task<BazarExpense?> GetBazarByIdAsync(int id, int messId);

        // Returns false when another request already approved (or rejected) this bazar.
        Task<bool> ApproveBazarAsync(BazarExpense bazar, MemberDeposit? autoDeposit);

        Task UpdateBazarAsync(BazarExpense bazar);

        Task AddDepositAsync(MemberDeposit deposit);

        Task<List<MemberDeposit>> GetDepositsByMessAndMonthAsync(int messId, int year, int month);

        Task<MemberDeposit?> GetDepositByIdAsync(int id, int messId);

        Task UpdateDepositAsync(MemberDeposit deposit);
    }

    public class BazarRepository : IBazarRepository
    {
        private readonly AppDbContext _context;

        public BazarRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddBazarAsync(BazarExpense bazar)
        {
            await _context.BazarExpenses.AddAsync(bazar);
            await _context.SaveChangesAsync();
        }

        public async Task<List<BazarExpense>> GetBazarsByMessAndMonthAsync(int messId, int year, int month)
        {
            // A month is the first day up to, but not including, the first day of the next month.
            DateOnly start = new DateOnly(year, month, 1);
            DateOnly end = start.AddMonths(1);

            // The mess filter comes first so one mess never sees another mess's log.
            List<BazarExpense> bazars = await _context.BazarExpenses
                .Where(b => b.MessId == messId && b.ExpenseDate >= start && b.ExpenseDate < end)
                .OrderByDescending(b => b.ExpenseDate)
                .ThenByDescending(b => b.Id)
                .ToListAsync();

            return bazars;
        }

        public async Task<BazarExpense?> GetBazarByIdAsync(int id, int messId)
        {
            // Filtering by MessId too means an id from another mess looks like "not found".
            BazarExpense? bazar = await _context.BazarExpenses
                .FirstOrDefaultAsync(b => b.Id == id && b.MessId == messId);

            return bazar;
        }

        public async Task<bool> ApproveBazarAsync(BazarExpense bazar, MemberDeposit? autoDeposit)
        {
            // The bazar and its auto-deposit are saved together, so one can never exist without the other.
            await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction =
                await _context.Database.BeginTransactionAsync();

            // The tracked copy would issue an unconditional UPDATE, so let the conditional one below be the only writer.
            _context.Entry(bazar).State = EntityState.Detached;

            // A single conditional UPDATE is atomic: only one concurrent approval can move Pending to Approved.
            int updated = await _context.BazarExpenses
                .Where(b => b.Id == bazar.Id && b.MessId == bazar.MessId && b.Status == "Pending")
                .ExecuteUpdateAsync(s => s
                    .SetProperty(b => b.Status, "Approved")
                    .SetProperty(b => b.ApprovedByUserId, bazar.ApprovedByUserId));

            if (updated == 0)
            {
                await transaction.RollbackAsync();
                return false;
            }

            if (autoDeposit != null)
            {
                await _context.MemberDeposits.AddAsync(autoDeposit);
                await _context.SaveChangesAsync();
            }

            await transaction.CommitAsync();
            return true;
        }

        public async Task UpdateBazarAsync(BazarExpense bazar)
        {
            _context.BazarExpenses.Update(bazar);
            await _context.SaveChangesAsync();
        }

        public async Task AddDepositAsync(MemberDeposit deposit)
        {
            await _context.MemberDeposits.AddAsync(deposit);
            await _context.SaveChangesAsync();
        }

        public async Task<List<MemberDeposit>> GetDepositsByMessAndMonthAsync(int messId, int year, int month)
        {
            DateOnly start = new DateOnly(year, month, 1);
            DateOnly end = start.AddMonths(1);

            List<MemberDeposit> deposits = await _context.MemberDeposits
                .Where(d => d.MessId == messId && d.DepositDate >= start && d.DepositDate < end)
                .OrderByDescending(d => d.DepositDate)
                .ThenByDescending(d => d.Id)
                .ToListAsync();

            return deposits;
        }

        public async Task<MemberDeposit?> GetDepositByIdAsync(int id, int messId)
        {
            MemberDeposit? deposit = await _context.MemberDeposits
                .FirstOrDefaultAsync(d => d.Id == id && d.MessId == messId);

            return deposit;
        }

        public async Task UpdateDepositAsync(MemberDeposit deposit)
        {
            _context.MemberDeposits.Update(deposit);
            await _context.SaveChangesAsync();
        }
    }
}