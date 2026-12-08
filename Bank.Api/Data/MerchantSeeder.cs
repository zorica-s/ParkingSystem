using Bank.Api.Entities;

namespace Bank.Api.Data;

// Merchants (sellers that get paid through the PSP) are registered from configuration when the Bank starts.
// Name, BankMerchantId and account are in appsettings.json, the key hash is in user secrets.
public static class MerchantSeeder
{
    private class MerchantConfig
    {
        public string BankMerchantId { get; set; } = "";
        public string Name { get; set; } = "";
        public string AccountNumber { get; set; } = "";
        public string? ApiKeyHash { get; set; }
    }

    public static void Seed(BankDbContext db, IConfiguration config)
    {
        var merchants = config.GetSection("Merchants").Get<List<MerchantConfig>>() ?? new();

        foreach (var m in merchants)
        {
            if (string.IsNullOrEmpty(m.ApiKeyHash))
            {
                throw new InvalidOperationException(
                    $"Key for merchant {m.BankMerchantId} is missing. Run scripts/setup-secrets.ps1 (see README.md).");
            }

            var account = db.Accounts.SingleOrDefault(a => a.AccountNumber == m.AccountNumber)
                ?? throw new InvalidOperationException($"Account {m.AccountNumber} for merchant {m.BankMerchantId} doesn't exist.");

            var merchant = db.Merchants.FirstOrDefault(x => x.BankMerchantId == m.BankMerchantId);
            if (merchant == null)
            {
                merchant = new Merchant { Id = Guid.NewGuid(), BankMerchantId = m.BankMerchantId };
                db.Merchants.Add(merchant);
            }

            // Updated on every start, so new keys from configuration are applied.
            merchant.Name = m.Name;
            merchant.AccountId = account.Id;
            merchant.ApiKeyHash = m.ApiKeyHash;
        }

        db.SaveChanges();
    }
}
