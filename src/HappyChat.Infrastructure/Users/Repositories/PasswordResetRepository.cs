using HappyChat.Domain.Users.Entities;
using HappyChat.Domain.Users.Interfaces;
using HappyChat.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HappyChat.Infrastructure.Users.Repositories;

public class PasswordResetRepository(AppDbContext db) : IPasswordResetRepository
{
    public Task<PasswordResetRequest?> GetByUserIdAsync(long userId) =>
        db.PasswordResetRequests.AsNoTracking().FirstOrDefaultAsync(r => r.UserId == userId);

    public async Task SaveAsync(PasswordResetRequest request)
    {
        var existing = await db.PasswordResetRequests.FindAsync(request.UserId);
        if (existing is null)
            db.PasswordResetRequests.Add(request);
        else
            db.Entry(existing).CurrentValues.SetValues(request);
        await db.SaveChangesAsync();
    }

    public async Task<int> RegisterFailedAttemptAsync(long userId)
    {
        // Incremento atômico no banco, sem race condition entre requisições.
        var rows = await db.PasswordResetRequests
            .Where(r => r.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Attempts, r => r.Attempts + 1));
        if (rows == 0) return 0;

        return await db.PasswordResetRequests
            .Where(r => r.UserId == userId)
            .Select(r => r.Attempts)
            .FirstAsync();
    }

    public Task RemoveAsync(long userId) =>
        db.PasswordResetRequests.Where(r => r.UserId == userId).ExecuteDeleteAsync();
}
