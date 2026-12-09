using Psp.Api.Entities;

namespace Psp.Api.Repositories;

public interface IClientRepository
{
    Task<Client?> GetByMerchantIdAsync(string merchantId);
}
