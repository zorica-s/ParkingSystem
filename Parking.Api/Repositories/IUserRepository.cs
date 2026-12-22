using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public interface IUserRepository
{
    Task<AppUser?> GetByEmailAsync(string email);
    Task<AppUser?> GetByIdAsync(Guid id);
    Task AddAsync(AppUser user);

    // Saves changes made to users that were loaded from this repository.
    Task SaveAsync();
}
