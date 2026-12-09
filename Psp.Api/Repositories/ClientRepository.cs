using Microsoft.EntityFrameworkCore;
using Psp.Api.Data;
using Psp.Api.Entities;

namespace Psp.Api.Repositories;

public class ClientRepository : IClientRepository
{
    private readonly PspDbContext db;

    public ClientRepository(PspDbContext db)
    {
        this.db = db;
    }

    public Task<Client?> GetByMerchantIdAsync(string merchantId)
    {
        return db.Clients.FirstOrDefaultAsync(c => c.MerchantId == merchantId);
    }
}
