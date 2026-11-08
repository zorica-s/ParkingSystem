using Microsoft.EntityFrameworkCore;
using Parking.Api.Data;
using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public class UserRepository : IUserRepository
{
    private readonly ParkingDbContext _db;

    public UserRepository(ParkingDbContext db)
    {
        _db = db;
    }

    public Task<AppUser?> GetByEmailAsync(string email)
    {
        return _db.Users.FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task AddAsync(AppUser user)
    {
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
    }
}
