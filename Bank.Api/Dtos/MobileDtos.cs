using System.ComponentModel.DataAnnotations;

namespace Bank.Api.Dtos;

// Requests and responses of the bank mobile app (QR payment).

public class MobileLoginRequest
{
    [Required] public string Username { get; set; } = "";
    [Required] public string Password { get; set; } = "";
}

public class MobileLoginResponse
{
    public string Token { get; set; } = "";
    public string OwnerName { get; set; } = "";
}

public class MobileAccountResponse
{
    public string OwnerName { get; set; } = "";
    public string AccountNumber { get; set; } = "";
    public string Currency { get; set; } = "";

    // Balance - Reserved
    public decimal Available { get; set; }
}

// The text read from the QR code.
public class QrRequest
{
    [Required] public string QrText { get; set; } = "";
}

// What the user sees before confirming the payment.
public class QrCheckResponse
{
    public string PayeeName { get; set; } = "";
    public string PayeeAccount { get; set; } = "";
    public decimal AmountRsd { get; set; }
    public string? Purpose { get; set; }
    public DateTime ExpiresAt { get; set; }
}

public class QrPayResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
}
