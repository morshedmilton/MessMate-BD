using MessMate.DAL.EF;
using MessMate.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace MessMate.DAL.Repositories;

public interface IMessRepository
{
    Task AddAsync(Mess mess);

    Task<Mess?> GetByIdAsync(int id);

    Task UpdateAsync(Mess mess);
}

public class MessRepository : IMessRepository
{
    private readonly AppDbContext _context;

    public MessRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Mess mess)
    {
        // Save here so the caller gets the generated Id for the manager's MessId.
        await _context.Messes.AddAsync(mess);
        await _context.SaveChangesAsync();
    }

    public async Task<Mess?> GetByIdAsync(int id)
    {
        // The mess id already scopes the row, so there is nothing else to filter on.
        Mess? mess = await _context.Messes
            .FirstOrDefaultAsync(m => m.Id == id);

        return mess;
    }

    public async Task UpdateAsync(Mess mess)
    {
        _context.Entry(mess).State = EntityState.Modified;
        await _context.SaveChangesAsync();
    }
}
