using Parking.Api.Dtos;

namespace Parking.Api.Services;

public interface ISessionService
{
    Task<MySessionsResponse> GetMySessionsAsync(Guid userId);
}
