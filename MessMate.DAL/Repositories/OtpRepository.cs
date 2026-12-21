using MessMate.DAL.EF;
using MessMate.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace MessMate.DAL.Repositories;

public interface IOtpRepository
{
    Task AddAsync(OtpVerification otp);

    Task<OtpVerification?> GetLatestValidOtpAsync(int userId, string purpose);

    Task<List<OtpVerification>> GetValidOtpsAsync(int userId, string purpose);

    Task MarkAsUsedAsync(OtpVerification otp);

    Task MarkAllAsUsedAsync(int userId, string purpose);
}

public class OtpRepository : IOtpRepository
{
    private readonly AppDbContext _context;

    public OtpRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(OtpVerification otp)
    {
        await _context.OtpVerifications.AddAsync(otp);
        await _context.SaveChangesAsync();
    }

    public async Task<OtpVerification?> GetLatestValidOtpAsync(int userId, string purpose)
    {
        DateTime now = DateTime.UtcNow;

        // Newest row first, so a resent code wins over an older one that is still alive.
        OtpVerification? otp = await _context.OtpVerifications
            .Where(o => o.UserId == userId
                        && o.Purpose == purpose
                        && !o.IsUsed
                        && o.ExpiresAt > now)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync();

        return otp;
    }

    public async Task<List<OtpVerification>> GetValidOtpsAsync(int userId, string purpose)
    {
        DateTime now = DateTime.UtcNow;

        // Return every unexpired unused OTP for this flow so a delayed earlier email still works after a resend.
        List<OtpVerification> otps = await _context.OtpVerifications
            .Where(o => o.UserId == userId
                        && o.Purpose == purpose
                        && !o.IsUsed
                        && o.ExpiresAt > now)
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .ToListAsync();

        return otps;
    }

    public async Task MarkAsUsedAsync(OtpVerification otp)
    {
        // One-time use is the whole point of an OTP, so the flag is saved straight away.
        otp.IsUsed = true;
        _context.OtpVerifications.Update(otp);
        await _context.SaveChangesAsync();
    }

    public async Task MarkAllAsUsedAsync(int userId, string purpose)
    {
        // Burn every open code for this flow once one succeeds so no older code can be replayed later.
        List<OtpVerification> openOtps = await _context.OtpVerifications
            .Where(o => o.UserId == userId && o.Purpose == purpose && !o.IsUsed)
            .ToListAsync();

        if (openOtps.Count == 0)
        {
            return;
        }

        foreach (OtpVerification item in openOtps)
        {
            item.IsUsed = true;
        }

        await _context.SaveChangesAsync();
    }
}
