using Microsoft.EntityFrameworkCore;
using Parking.Api.Data;
using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public class SessionRepository : ISessionRepository
{
    private readonly ParkingDbContext db;

    public SessionRepository(ParkingDbContext db)
    {
        this.db = db;
    }

    public Task<bool> HasActiveSessionAsync(Guid vehicleId)
    {
        return db.Sessions.AnyAsync(s => s.VehicleId == vehicleId && s.Status == SessionStatus.ACTIVE);
    }

    public Task<ParkingSession?> GetByIdAsync(Guid id)
    {
        return db.Sessions
            .Include(s => s.Zone)
            .Include(s => s.Vehicle)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public Task<List<ParkingSession>> GetToNotifyAsync(DateTime now, int max)
    {
        return db.Sessions
            .Include(s => s.User)
            .Include(s => s.Zone)
            .Include(s => s.Vehicle)
            .Where(s => s.Status == SessionStatus.ACTIVE && !s.NotificationSent && s.NotifyAt <= now && s.EndTime > now)
            .OrderBy(s => s.NotifyAt)
            .Take(max)
            .ToListAsync();
    }

    public Task MarkNotificationSentAsync(Guid sessionId, DateTime endTime)
    {
        return db.Sessions
            .Where(s => s.Id == sessionId && s.EndTime == endTime)
            .ExecuteUpdateAsync(u => u.SetProperty(s => s.NotificationSent, true));
    }

    public Task MoveNotificationsAsync(Guid userId, int minutesBefore)
    {
        return db.Sessions
            .Where(s => s.UserId == userId && s.Status == SessionStatus.ACTIVE && !s.NotificationSent)
            .ExecuteUpdateAsync(u => u.SetProperty(s => s.NotifyAt, s => s.EndTime.AddMinutes(-minutesBefore)));
    }

    public void Add(ParkingSession session)
    {
        db.Sessions.Add(session);
    }

    public void AddHistory(SessionStatusHistory history)
    {
        db.SessionStatusHistory.Add(history);
    }

    public Task<List<ParkingSession>> GetByUserAsync(Guid userId)
    {
        return db.Sessions
            .Include(s => s.Zone)
            .Include(s => s.Vehicle)
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.StartTime)
            .ToListAsync();
    }

    public async Task ExpireEndedSessionsAsync()
    {
        var now = DateTime.UtcNow;
        var endedIds = await db.Sessions
            .Where(s => s.Status == SessionStatus.ACTIVE && s.EndTime <= now)
            .Select(s => s.Id)
            .ToListAsync();

        foreach (var id in endedIds)
        {
            using var transaction = await db.Database.BeginTransactionAsync();

            // The condition is checked again in the UPDATE, so a session that was extended or expired
            // by another request in the meantime is not changed.
            var updated = await db.Sessions
                .Where(s => s.Id == id && s.Status == SessionStatus.ACTIVE && s.EndTime <= now)
                .ExecuteUpdateAsync(u => u.SetProperty(s => s.Status, SessionStatus.EXPIRED));
            if (updated == 0)
            {
                continue;
            }

            db.SessionStatusHistory.Add(new SessionStatusHistory
            {
                SessionId = id,
                OldStatus = SessionStatus.ACTIVE.ToString(),
                NewStatus = SessionStatus.EXPIRED.ToString(),
                Note = "End time passed",
                CreatedAt = now
            });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }
}
