using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Psp.Api.Entities;

namespace Psp.Api.Data;

// Clients are registered from configuration when the PSP starts. Name, MerchantId, URLs and
// payment methods are in appsettings.json, the keys are in user secrets.
public static class ClientSeeder
{
    private class ClientConfig
    {
        public string Name { get; set; } = "";
        public string MerchantId { get; set; } = "";
        public string SuccessUrl { get; set; } = "";
        public string FailedUrl { get; set; } = "";
        public string ErrorUrl { get; set; } = "";
        public string StatusUrl { get; set; } = "";
        public string BankMerchantId { get; set; } = "";
        public List<string> PaymentMethods { get; set; } = new();
        public string? ApiKeyHash { get; set; }
        public string? CallbackKey { get; set; }
    }

    public static void Seed(PspDbContext db, IConfiguration config, IDataProtector callbackKeyProtector)
    {
        var clients = config.GetSection("Clients").Get<List<ClientConfig>>() ?? new();

        foreach (var c in clients)
        {
            if (string.IsNullOrEmpty(c.ApiKeyHash) || string.IsNullOrEmpty(c.CallbackKey))
            {
                throw new InvalidOperationException(
                    $"Keys for client {c.MerchantId} are missing. Run scripts/setup-secrets.ps1 (see README.md).");
            }

            var client = db.Clients.Include(x => x.PaymentMethods).FirstOrDefault(x => x.MerchantId == c.MerchantId);
            if (client == null)
            {
                client = new Client { Id = Guid.NewGuid(), MerchantId = c.MerchantId };
                db.Clients.Add(client);
            }

            // Values are updated on every start, so a change in configuration (e.g. new keys) is applied.
            client.Name = c.Name;
            client.SuccessUrl = c.SuccessUrl;
            client.FailedUrl = c.FailedUrl;
            client.ErrorUrl = c.ErrorUrl;
            client.StatusUrl = c.StatusUrl;
            client.BankMerchantId = c.BankMerchantId;
            client.ApiKeyHash = c.ApiKeyHash;
            client.CallbackKeyEncrypted = callbackKeyProtector.Protect(System.Text.Encoding.UTF8.GetBytes(c.CallbackKey));

            foreach (var code in c.PaymentMethods)
            {
                var method = db.PaymentMethods.Single(m => m.Code == code);
                if (!client.PaymentMethods.Any(p => p.PaymentMethodId == method.Id))
                {
                    client.PaymentMethods.Add(new ClientPaymentMethod { PaymentMethodId = method.Id, IsActive = true });
                }
            }
        }

        db.SaveChanges();
    }
}
