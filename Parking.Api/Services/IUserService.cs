using Parking.Api.Dtos;

namespace Parking.Api.Services;

public interface IUserService
{
    Task<UserSettingsDto?> GetSettingsAsync(Guid userId);

    // Also moves the planned notification of the user's active sessions.
    Task<UserSettingsDto?> UpdateSettingsAsync(Guid userId, UserSettingsDto settings);
}
