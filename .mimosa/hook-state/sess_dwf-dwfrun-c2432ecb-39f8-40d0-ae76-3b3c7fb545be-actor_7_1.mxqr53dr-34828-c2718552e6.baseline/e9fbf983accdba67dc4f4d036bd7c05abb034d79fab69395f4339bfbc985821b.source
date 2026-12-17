using MessMate.DAL.EF;
using MessMate.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace MessMate.DAL.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);

    Task<User?> GetByEmailAsync(string email);

    Task<User?> GetByUsernameAsync(string username);

    Task<List<User>> SearchByUsernameAsync(string username);

    Task<List<User>> GetMembersByMessIdAsync(int messId);

    Task AddAsync(User user);

    Task UpdateAsync(User user);

    Task SaveChangesAsync();
}

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        // Mess is included because the profile response shows the mess name.
        User? user = await _context.Users
            .Include(u => u.Mess)
            .FirstOrDefaultAsync(u => u.Id == id);

        return user;
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        // Login runs before a mess is known, so this one lookup cannot be mess filtered.
        User? user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == email);

        return user;
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        // Login and invite validation need the exact username, not a partial match.
        User? user = await _context.Users
            .FirstOrDefaultAsync(u => u.Username == username);

        return user;
    }

    public async Task<List<User>> SearchByUsernameAsync(string username)
    {
        // Invite screen uses a partial match; capped so one letter cannot dump the whole table.
        List<User> users = await _context.Users
            .Where(u => u.Username.Contains(username))
            .OrderBy(u => u.Username)
            .Take(10)
            .ToListAsync();

        return users;
    }

    public async Task<List<User>> GetMembersByMessIdAsync(int messId)
    {
        // Multi-tenant isolation: only members of the mess id taken from the JWT claim.
        List<User> users = await _context.Users
            .Where(u => u.MessId == messId)
            .OrderBy(u => u.Username)
            .ToListAsync();

        return users;
    }

    public async Task AddAsync(User user)
    {
        // Save here so the caller gets the generated Id back for the mess and JWT steps.
        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(User user)
    {
        // Only the user row is flagged, so an included Mess row is not rewritten by accident.
        _context.Entry(user).State = EntityState.Modified;
        await _context.SaveChangesAsync();
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
