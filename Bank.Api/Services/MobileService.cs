using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Bank.Api.Dtos;
using Bank.Api.Entities;
using Bank.Api.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace Bank.Api.Services;

// Bank mobile app of the buyer: login, scanning the IPS QR code and paying from the logged-in user's account.
public class MobileService : IMobileService
{
    // PCI DSS 8.3.4: lock after at most 10 wrong attempts, for at least 30 minutes.
    private const int MaxFailedLogins = 5;
    private static readonly TimeSpan LockTime = TimeSpan.FromMinutes(30);

    private readonly IAccountRepository accountRepository;
    private readonly IPaymentRequestRepository paymentRequestRepository;
    private readonly IPspNotifier pspNotifier;
    private readonly IAuditService auditService;
    private readonly IConfiguration config;
    private readonly PasswordHasher<Account> hasher = new();

    public MobileService(
        IAccountRepository accountRepository,
        IPaymentRequestRepository paymentRequestRepository,
        IPspNotifier pspNotifier,
        IAuditService auditService,
        IConfiguration config)
    {
        this.accountRepository = accountRepository;
        this.paymentRequestRepository = paymentRequestRepository;
        this.pspNotifier = pspNotifier;
        this.auditService = auditService;
        this.config = config;
    }

    public async Task<MobileLoginResponse?> LoginAsync(MobileLoginRequest request)
    {
        // The answer is the same in all three cases, so nobody can find out which usernames exist.
        // The real reason is only in the audit log.
        var username = request.Username.Trim().ToLower();
        var account = await accountRepository.GetByUsernameAsync(username);
        if (account == null)
        {
            await auditService.LogAsync("LOGIN", false, username, "Unknown username");
            return null;
        }

        // While the login is locked, even the right password is refused.
        var now = DateTime.UtcNow;
        if (account.LockedUntil > now)
        {
            await auditService.LogAsync("LOGIN", false, username, "Login is locked");
            return null;
        }

        if (hasher.VerifyHashedPassword(account, account.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            await accountRepository.AddFailedLoginAsync(account.Id, MaxFailedLogins, now + LockTime);
            await auditService.LogAsync("LOGIN", false, username, "Wrong password");
            return null;
        }

        await accountRepository.ResetFailedLoginsAsync(account.Id);
        await auditService.LogAsync("LOGIN", true, username, "");
        return new MobileLoginResponse { Token = CreateToken(account), OwnerName = account.OwnerName };
    }

    public async Task<MobileAccountResponse?> GetAccountAsync(Guid accountId)
    {
        var account = await accountRepository.GetByIdAsync(accountId);
        if (account == null)
        {
            return null;
        }

        return new MobileAccountResponse
        {
            OwnerName = account.OwnerName,
            AccountNumber = account.AccountNumber,
            Currency = account.Currency,
            Available = account.Balance - account.Reserved
        };
    }

    public async Task<(QrCheckResponse? Payment, string? Error)> CheckQrAsync(string qrText)
    {
        var (payment, data, error) = await FindPaymentAsync(qrText);
        if (error != null)
        {
            return (null, error);
        }

        return (new QrCheckResponse
        {
            PayeeName = data!.PayeeName,
            PayeeAccount = data.AccountNumber,
            AmountRsd = data.AmountRsd,
            Purpose = data.Purpose,
            ExpiresAt = payment!.ExpiresAt
        }, null);
    }

    public async Task<QrPayResponse> PayQrAsync(Guid accountId, string qrText)
    {
        // 1. Check the QR code and the payment. Errors here don't use the one attempt.
        var (payment, _, error) = await FindPaymentAsync(qrText);
        if (error != null)
        {
            return new QrPayResponse { Success = false, Message = error };
        }

        // IPS works only in RSD, so the payer's account must be in RSD.
        var account = await accountRepository.GetByIdAsync(accountId);
        if (account == null || account.Currency != "RSD")
        {
            return new QrPayResponse { Success = false, Message = "QR payment is possible only from an RSD account." };
        }

        // 2. From here on the bank tries to pay, so the payment is used up (one attempt only).
        if (!await paymentRequestRepository.TryMarkUsedAsync(payment!.PaymentId))
        {
            return new QrPayResponse { Success = false, Message = "This payment has already been paid." };
        }

        // 3. Reserve the money on the logged-in user's account (same as card payment).
        if (!await paymentRequestRepository.ReserveAndMarkPaidAsync(payment, account.Id))
        {
            payment.Status = PaymentStatus.FAILED;
            payment.PayerAccountId = account.Id;
            await paymentRequestRepository.SaveAsync();
            await auditService.LogAsync("QR_PAYMENT", false, account.Username, $"Payment {payment.PaymentId}: not enough money");
            await pspNotifier.SendResultAsync(payment);
            return new QrPayResponse { Success = false, Message = "There is not enough money on the account." };
        }

        await auditService.LogAsync("QR_PAYMENT", true, account.Username, $"Payment {payment.PaymentId}, {payment.AmountRsd} RSD");

        // 4. Send the result to the PSP.
        await pspNotifier.SendResultAsync(payment);
        return new QrPayResponse { Success = true, Message = "Payment successful." };
    }

    // Validates the QR code (NBS rules), finds the payment by its reference and checks that
    // the payee and the amount in the QR code are the same as in the bank (the QR code was not changed).
    private async Task<(PaymentRequest? Payment, IpsQrCode.QrData? Data, string? Error)> FindPaymentAsync(string qrText)
    {
        var check = IpsQrCode.Validate(qrText);
        if (!check.IsValid)
        {
            return (null, null, "The QR code is not valid: " + string.Join(" ", check.Errors));
        }

        var data = check.Data!;
        var payment = data.Reference == null ? null : await paymentRequestRepository.GetByQrReferenceAsync(data.Reference);
        if (payment == null || payment.Type != PaymentType.QR)
        {
            return (null, null, "Payment not found.");
        }

        if (payment.Merchant!.Account!.AccountNumber != data.AccountNumber || payment.AmountRsd != data.AmountRsd)
        {
            return (null, null, "The QR code doesn't match the payment.");
        }

        // A payment that was not paid within 10 minutes becomes EXPIRED.
        await paymentRequestRepository.ExpireIfNeededAsync(payment);

        if (payment.Status == PaymentStatus.EXPIRED)
        {
            return (null, null, "This payment has expired (it is valid 10 minutes).");
        }
        if (payment.Used || payment.Status != PaymentStatus.CREATED)
        {
            return (null, null, "This payment has already been paid.");
        }

        return (payment, data, null);
    }

    // The token holds the account id, so the payment is made from the logged-in user's account.
    private string CreateToken(Account account)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));

        var token = new JwtSecurityToken(
            issuer: config["Jwt:Issuer"],
            audience: config["Jwt:Audience"],
            claims: [new Claim(ClaimTypes.NameIdentifier, account.Id.ToString())],
            expires: DateTime.UtcNow.AddMinutes(int.Parse(config["Jwt:ExpiresMinutes"]!)),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
