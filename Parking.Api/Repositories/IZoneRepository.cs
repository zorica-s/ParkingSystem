using Parking.Api.Entities;

namespace Parking.Api.Repositories;

public interface IZoneRepository
{
    Task<List<Zone>> GetAllAsync();
    Task<Zone?> GetByIdAsync(Guid id);
}
