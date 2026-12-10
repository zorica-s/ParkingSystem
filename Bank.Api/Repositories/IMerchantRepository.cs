using Bank.Api.Entities;

namespace Bank.Api.Repositories;

public interface IMerchantRepository
{
    Task<Merchant?> GetByBankMerchantIdAsync(string bankMerchantId);
}
