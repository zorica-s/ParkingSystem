using Bank.Api.Dtos;

namespace Bank.Api.Services;

public interface IMobileService
{
    // Returns null if the username or password is wrong.
    Task<MobileLoginResponse?> LoginAsync(MobileLoginRequest request);

    Task<MobileAccountResponse?> GetAccountAsync(Guid accountId);

    // Checks the scanned QR code and returns the payment data to confirm, or an error message.
    Task<(QrCheckResponse? Payment, string? Error)> CheckQrAsync(string qrText);

    // Pays the QR code from the logged-in user's account.
    Task<QrPayResponse> PayQrAsync(Guid accountId, string qrText);
}
