using Bank.Api.Data;
using Bank.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bank.Api.Repositories;

public class MerchantRepository : IMerchantRepository
{
    private readonly BankDbContext db;

    public MerchantRepository(BankDbContext db)
    {
        this.db = db;
    }

    public Task<Merchant?> GetByBankMerchantIdAsync(string bankMerchantId)
    {
        return db.Merchants.FirstOrDefaultAsync(m => m.BankMerchantId == bankMerchantId);
    }
}
