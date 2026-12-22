using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public interface ISessionRepository
{
    Task<bool> HasActiveSessionAsync(Guid vehicleId);

    // Also loads the zone and the vehicle.
    Task<ParkingSession?> GetByIdAsync(Guid id);

    // Also loads the zone and the vehicle.
    Task<List<ParkingSession>> GetByUserAsync(Guid userId);

    // Adds a new session / history entry. They are saved with IOrderRepository.TrySaveAsync,
    // together with the changed order.
    void Add(ParkingSession session);
    void AddHistory(SessionStatusHistory history);

    // Sets ACTIVE sessions whose end time has passed to EXPIRED and saves it in the history.
    Task ExpireEndedSessionsAsync();

    // ACTIVE sessions whose notification time has come and the e-mail was not sent yet.
    // Also loads the user, zone and vehicle.
    Task<List<ParkingSession>> GetToNotifyAsync(DateTime now, int max);

    // The e-mail for this end time was sent. Does nothing if the parking was extended in the meantime,
    // so the e-mail for the new end time is still sent.
    Task MarkNotificationSentAsync(Guid sessionId, DateTime endTime);

    // Moves the notification of the user's active sessions (if the e-mail was not sent yet).
    Task MoveNotificationsAsync(Guid userId, int minutesBefore);
}
