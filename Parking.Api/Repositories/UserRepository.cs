using Microsoft.EntityFrameworkCore;
using Parking.Api.Data;
using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public class UserRepository : IUserRepository
{
    private readonly ParkingDbContext db;

    public UserRepository(ParkingDbContext db)
    {
        this.db = db;
    }

    public Task<AppUser?> GetByEmailAsync(string email)
    {
        return db.Users.FirstOrDefaultAsync(u => u.Email == email);
    }

    public Task<AppUser?> GetByIdAsync(Guid id)
    {
        return db.Users.FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task AddAsync(AppUser user)
    {
        db.Users.Add(user);
        await db.SaveChangesAsync();
    }

    public Task SaveAsync()
    {
        return db.SaveChangesAsync();
    }
}
