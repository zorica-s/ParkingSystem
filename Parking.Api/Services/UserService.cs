using Parking.Api.Dtos;
using Parking.Api.Repositories;

namespace Parking.Api.Services;

public class UserService : IUserService
{
    private readonly IUserRepository userRepository;
    private readonly ISessionRepository sessionRepository;

    public UserService(IUserRepository userRepository, ISessionRepository sessionRepository)
    {
        this.userRepository = userRepository;
        this.sessionRepository = sessionRepository;
    }

    public async Task<UserSettingsDto?> GetSettingsAsync(Guid userId)
    {
        var user = await userRepository.GetByIdAsync(userId);
        return user == null ? null : new UserSettingsDto { NotifyMinutesBefore = user.NotifyMinutesBefore };
    }

    public async Task<UserSettingsDto?> UpdateSettingsAsync(Guid userId, UserSettingsDto settings)
    {
        var user = await userRepository.GetByIdAsync(userId);
        if (user == null)
        {
            return null;
        }

        user.NotifyMinutesBefore = settings.NotifyMinutesBefore;
        await userRepository.SaveAsync();

        // Active parkings get the new notification time too (if the e-mail was not sent yet).
        await sessionRepository.MoveNotificationsAsync(userId, user.NotifyMinutesBefore);
        return new UserSettingsDto { NotifyMinutesBefore = user.NotifyMinutesBefore };
    }
}
