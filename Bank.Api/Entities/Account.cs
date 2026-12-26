namespace Bank.Api.Entities;

public class Account
{
    public Guid Id { get; set; }
    public string OwnerName { get; set; } = "";

    // Login for the bank mobile app (QR payment).
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";

    // Protection against password guessing: after 5 wrong passwords the login is locked for 30 minutes.
    public int FailedLogins { get; set; }
    public DateTime? LockedUntil { get; set; }

    public string AccountNumber { get; set; } = "";
    public string Currency { get; set; } = "";
    public decimal Balance { get; set; }

    // Money reserved by successful payments (Balance - Reserved = available money).
    public decimal Reserved { get; set; }

    public List<Card> Cards { get; set; } = new();
}
