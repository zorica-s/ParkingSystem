using Bank.Api.Entities;
using Bank.Api.Services;
using Microsoft.AspNetCore.Identity;

namespace Bank.Api.Data;

// Test accounts and cards for development. They are created the first time the Bank starts.
// Card numbers and passwords are encrypted/hashed here, that's why this is not done in a migration.
public static class TestDataSeeder
{
    private record TestCard(string Pan, int ExpMonth, int ExpYear);

    private record TestAccount(string Owner, string Username, string Password, string AccountNumber,
        string Currency, decimal Balance, TestCard[] Cards);

    // Card numbers are standard test numbers that pass the Luhn check.
    private static readonly TestAccount[] Accounts =
    [
        new("Marko Markovic", "marko", "Marko123!", "160000000000000101", "RSD", 10000,
            [new("4111111111111111", 12, 2028), new("4000056655665556", 1, 2024)]), // second card is expired
        new("Jelena Jovanovic", "jelena", "Jelena123!", "160000000000000202", "RSD", 100,
            [new("5555555555554444", 12, 2028)]), // not enough money for most parkings
        new("Petar Petrovic", "petar", "Petar123!", "160000000000000303", "EUR", 200,
            [new("4012888888881881", 6, 2029)]),
        new("Parking Novi Sad", "parking.merchant", "Merchant123!", "160000000000000909", "RSD", 0, []) // receives payments
    ];

    public static void Seed(BankDbContext db, ICardSecurityService cardSecurity, ILogger logger)
    {
        if (!db.Accounts.Any())
        {
            var hasher = new PasswordHasher<Account>();

            foreach (var test in Accounts)
            {
                var account = new Account
                {
                    Id = Guid.NewGuid(),
                    OwnerName = test.Owner,
                    Username = test.Username,
                    AccountNumber = test.AccountNumber,
                    Currency = test.Currency,
                    Balance = test.Balance
                };
                account.PasswordHash = hasher.HashPassword(account, test.Password);

                foreach (var card in test.Cards)
                {
                    account.Cards.Add(new Card
                    {
                        Id = Guid.NewGuid(),
                        PanEncrypted = cardSecurity.EncryptPan(card.Pan),
                        PanHash = cardSecurity.HashPan(card.Pan),
                        PanLast4 = card.Pan[^4..],
                        HolderName = test.Owner.ToUpper(),
                        ExpMonth = card.ExpMonth,
                        ExpYear = card.ExpYear
                    });
                }

                db.Accounts.Add(account);
            }

            db.SaveChanges();
        }

        // The CVV is not stored anywhere, so the test cards are written to the console to be able to pay.
        foreach (var test in Accounts)
        {
            foreach (var card in test.Cards)
            {
                logger.LogInformation("Test card {Pan}  exp {Month:00}/{Year}  CVV {Cvv}  ({Owner}, {Currency})",
                    card.Pan, card.ExpMonth, card.ExpYear % 100,
                    cardSecurity.CalculateCvv(card.Pan, card.ExpMonth, card.ExpYear), test.Owner, test.Currency);
            }
        }
    }
}
