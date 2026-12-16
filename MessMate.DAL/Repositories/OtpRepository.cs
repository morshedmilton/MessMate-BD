using MessMate.DAL.EF;
using MessMate.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace MessMate.DAL.Repositories;

public interface IOtpRepository
{
    Task AddAsync(OtpVerification otp);

    Task<OtpVerification?> GetLatestValidOtpAsync(int userId, string purpose);

    Task MarkAsUsedAsync(OtpVerification otp);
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

    public async Task MarkAsUsedAsync(OtpVerification otp)
    {
        // One-time use is the whole point of an OTP, so the flag is saved straight away.
        otp.IsUsed = true;
        _context.OtpVerifications.Update(otp);
        await _context.SaveChangesAsync();
    }
}
