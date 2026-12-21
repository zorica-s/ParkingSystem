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

    public async Task AddHistoryAsync(SessionStatusHistory history)
    {
        db.SessionStatusHistory.Add(history);
        await db.SaveChangesAsync();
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

    public async Task AddAsync(ParkingSession session, SessionStatusHistory history)
    {
        db.Sessions.Add(session);
        db.SessionStatusHistory.Add(history);
        await db.SaveChangesAsync();
    }

    public async Task ExpireEndedSessionsAsync()
    {
        var now = DateTime.UtcNow;
        var ended = await db.Sessions
            .Where(s => s.Status == SessionStatus.ACTIVE && s.EndTime <= now)
            .ToListAsync();

        foreach (var session in ended)
        {
            session.Status = SessionStatus.EXPIRED;
            db.SessionStatusHistory.Add(new SessionStatusHistory
            {
                SessionId = session.Id,
                OldStatus = SessionStatus.ACTIVE.ToString(),
                NewStatus = SessionStatus.EXPIRED.ToString(),
                Note = "End time passed",
                CreatedAt = now
            });
        }

        await db.SaveChangesAsync();
    }
}
