using Parking.Api.Dtos;

namespace Parking.Api.Services;

public interface IAuthService
{
    // Returns null if the email is already used.
    Task<AuthResponse?> RegisterAsync(RegisterRequest request);

    // Returns null if the email or password is wrong.
    Task<AuthResponse?> LoginAsync(LoginRequest request);
}
