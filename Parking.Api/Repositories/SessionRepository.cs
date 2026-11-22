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
}
