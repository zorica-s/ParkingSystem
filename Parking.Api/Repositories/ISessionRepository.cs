using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public interface ISessionRepository
{
    Task<bool> HasActiveSessionAsync(Guid vehicleId);

    // Also loads the zone and the vehicle.
    Task<ParkingSession?> GetByIdAsync(Guid id);

    // Also loads the zone and the vehicle.
    Task<List<ParkingSession>> GetByUserAsync(Guid userId);

    // Adds a new session together with its first history entry.
    Task AddAsync(ParkingSession session, SessionStatusHistory history);

    // Adds a history entry and saves all changes (also the changed session and order).
    Task AddHistoryAsync(SessionStatusHistory history);

    // Sets ACTIVE sessions whose end time has passed to EXPIRED and saves it in the history.
    Task ExpireEndedSessionsAsync();
}
