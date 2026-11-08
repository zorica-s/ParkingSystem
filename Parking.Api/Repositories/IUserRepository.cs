using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public interface IUserRepository
{
    Task<AppUser?> GetByEmailAsync(string email);
    Task AddAsync(AppUser user);
}
