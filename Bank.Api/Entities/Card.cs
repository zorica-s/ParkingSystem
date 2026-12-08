namespace Bank.Api.Entities;

// The full card number is never stored in plain text and the CVV is not stored at all.
public class Card
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }

    // Card number (PAN) encrypted with AES.
    public byte[] PanEncrypted { get; set; } = [];

    // HMAC of the card number, used to find the card when the user pays.
    public string PanHash { get; set; } = "";

    public string PanLast4 { get; set; } = "";
    public string HolderName { get; set; } = "";
    public int ExpMonth { get; set; }
    public int ExpYear { get; set; }

    public Account? Account { get; set; }
}
