using MessMate.DAL.EF;
using MessMate.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace MessMate.DAL.Repositories;

public interface IInvitationRepository
{
    Task AddAsync(MessInvitation invitation);

    Task<MessInvitation?> GetByIdAsync(int id);

    Task<MessInvitation?> GetByTokenAsync(string token);

    Task<List<MessInvitation>> GetPendingForUserAsync(int userId);

    Task UpdateAsync(MessInvitation invitation);
}

public class InvitationRepository : IInvitationRepository
{
    private readonly AppDbContext _context;

    public InvitationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(MessInvitation invitation)
    {
        await _context.MessInvitations.AddAsync(invitation);
        await _context.SaveChangesAsync();
    }

    public async Task<MessInvitation?> GetByIdAsync(int id)
    {
        // Mess is included so the response can show which mess the invite belongs to.
        MessInvitation? invitation = await _context.MessInvitations
            .Include(i => i.Mess)
            .FirstOrDefaultAsync(i => i.Id == id);

        return invitation;
    }

    public async Task<MessInvitation?> GetByTokenAsync(string token)
    {
        // The token is the only thing a link invitee has, so it is the lookup key.
        MessInvitation? invitation = await _context.MessInvitations
            .Include(i => i.Mess)
            .FirstOrDefaultAsync(i => i.InviteToken == token);

        return invitation;
    }

    public async Task<List<MessInvitation>> GetPendingForUserAsync(int userId)
    {
        // A user can be invited by several messes at once, so this list is intentionally cross-mess.
        List<MessInvitation> invitations = await _context.MessInvitations
            .Include(i => i.Mess)
            .Where(i => i.InvitedUserId == userId && i.Status == "Pending")
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();

        return invitations;
    }

    public async Task UpdateAsync(MessInvitation invitation)
    {
        _context.Entry(invitation).State = EntityState.Modified;
        await _context.SaveChangesAsync();
    }
}
