namespace Parking.Api.Repositories
{
    public interface ISessionRepository
    {
        Task<bool> HasActiveSessionAsync(Guid vehicleId);
    }
}
