using Bank.Api.Entities;
using Bank.Api.Services;

namespace Bank.Api.Data;

// Made-up accounts and cards for the performance test (folder "performance").
// Used only in development and only if PerformanceTest:CardsFile is set, which is done by run-test.ps1.
public static class PerformanceDataSeeder
{
    private const int Buyers = 2000;
    private const int ExpMonth = 12;
    private const int ExpYear = 2028;

    public static void Seed(BankDbContext db, ICardSecurityService cardSecurity, string cardsFile)
    {
        // Every buyer has their own account. The last one is shared: it has money for only 1000 parkings (0.50 EUR each).
        var lines = new List<string>();
        for (var i = 0; i <= Buyers; i++)
        {
            var isShared = i == Buyers;
            var pan = CreatePan(i);
            var owner = isShared ? "SHARED CARD" : $"BUYER {i}";

            if (!db.Accounts.Any(a => a.Username == $"perf{i}"))
            {
                db.Accounts.Add(new Account
                {
                    Id = Guid.NewGuid(),
                    OwnerName = owner,
                    Username = $"perf{i}",
                    PasswordHash = "", // these accounts don't use the mobile app
                    AccountNumber = $"999{i:D15}",
                    Currency = "EUR",
                    Balance = isShared ? 500 : 100,
                    Cards =
                    [
                        new Card
                        {
                            Id = Guid.NewGuid(),
                            PanEncrypted = cardSecurity.EncryptPan(pan),
                            PanHash = cardSecurity.HashPan(pan),
                            PanLast4 = pan[^4..],
                            HolderName = owner,
                            ExpMonth = ExpMonth,
                            ExpYear = ExpYear
                        }
                    ]
                });
            }

            lines.Add($"{pan},{owner},{ExpMonth:00}/{ExpYear % 100},{cardSecurity.CalculateCvv(pan, ExpMonth, ExpYear)}");
        }

        db.SaveChanges();
        File.WriteAllLines(cardsFile, lines);
    }

    // 15 digits + the last digit that makes the Luhn check pass.
    private static string CreatePan(int number)
    {
        var start = $"411122{number:D9}";
        return Enumerable.Range(0, 10).Select(digit => start + digit).First(CardValidator.PassesLuhn);
    }
}
