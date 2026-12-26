using System.Security.Cryptography;
using Bank.Api.Dtos;
using Bank.Api.Entities;
using Bank.Api.Repositories;
using Bank.Api.Security;

namespace Bank.Api.Services;

public class PaymentRequestService : IPaymentRequestService
{
    private readonly IMerchantRepository merchantRepository;
    private readonly IPaymentRequestRepository paymentRequestRepository;
    private readonly IExchangeRateService exchangeRateService;
    private readonly IAuditService auditService;
    private readonly IConfiguration config;

    public PaymentRequestService(
        IMerchantRepository merchantRepository,
        IPaymentRequestRepository paymentRequestRepository,
        IExchangeRateService exchangeRateService,
        IAuditService auditService,
        IConfiguration config)
    {
        this.merchantRepository = merchantRepository;
        this.paymentRequestRepository = paymentRequestRepository;
        this.exchangeRateService = exchangeRateService;
        this.auditService = auditService;
        this.config = config;
    }

    public async Task<CreatePaymentResponse?> CreateAsync(string apiKey, CreatePaymentRequest request)
    {
        // The bank checks that the request comes from the PSP (API key) for a known merchant.
        var merchant = await merchantRepository.GetByBankMerchantIdAsync(request.MerchantId);
        if (merchant == null || !ApiKeyHasher.Matches(apiKey, merchant.ApiKeyHash))
        {
            await auditService.LogAsync("API_KEY", false, request.MerchantId, "Create payment refused");
            return null;
        }

        // The same request sent again (e.g. the PSP retried) returns the existing payment.
        var existing = await paymentRequestRepository.GetByStanAsync(merchant.Id, request.Stan, request.PspTimestamp);
        if (existing != null)
        {
            return ToResponse(existing);
        }

        var payment = new PaymentRequest
        {
            PaymentId = Guid.NewGuid(),
            MerchantId = merchant.Id,
            Stan = request.Stan,
            PspTimestamp = request.PspTimestamp,
            Amount = request.Amount,
            Currency = request.Currency,
            Type = Enum.Parse<PaymentType>(request.Type),
            Status = PaymentStatus.CREATED,
            Used = false,

            // The payment link is valid 10 minutes.
            ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        };

        if (payment.Type == PaymentType.QR)
        {
            // IPS supports only RSD: the amount is converted with today's exchange rate.
            var rate = await exchangeRateService.GetRsdRateAsync(payment.Currency);
            if (rate == null)
            {
                return null;
            }

            payment.ExchangeRate = rate;
            payment.AmountRsd = Math.Round(payment.Amount * rate.Value, 2);

            // Random 20-digit reference (RO field of the QR code).
            payment.QrReference = string.Concat(Enumerable.Range(0, 20).Select(_ => RandomNumberGenerator.GetInt32(10)));
        }

        await paymentRequestRepository.AddAsync(payment);
        return ToResponse(payment);
    }

    public async Task<(PaymentStatusResult Result, PaymentStatusResponse? Response)> GetStatusAsync(string apiKey, Guid paymentId)
    {
        var payment = await paymentRequestRepository.GetByIdAsync(paymentId);
        if (payment == null)
        {
            return (PaymentStatusResult.NotFound, null);
        }

        // Not the same answer as "not found": the PSP closes a payment that the bank doesn't know,
        // so a wrong key must never look like a payment that doesn't exist.
        if (!ApiKeyHasher.Matches(apiKey, payment.Merchant!.ApiKeyHash))
        {
            await auditService.LogAsync("API_KEY", false, payment.Merchant.BankMerchantId, $"Status of payment {paymentId} refused");
            return (PaymentStatusResult.Unauthorized, null);
        }

        // A payment that was not paid within 10 minutes becomes EXPIRED, so the PSP gets a final status.
        await paymentRequestRepository.ExpireIfNeededAsync(payment);

        return (PaymentStatusResult.Found, new PaymentStatusResponse
        {
            PaymentId = payment.PaymentId,
            Stan = payment.Stan,
            Status = payment.Status.ToString(),
            GlobalTransactionId = payment.GlobalTransactionId,
            AcquirerTimestamp = payment.AcquirerTimestamp
        });
    }

    public async Task<RefundResult> RefundAsync(string apiKey, Guid paymentId)
    {
        var payment = await paymentRequestRepository.GetByIdAsync(paymentId);
        if (payment == null)
        {
            return RefundResult.NotFound;
        }

        if (!ApiKeyHasher.Matches(apiKey, payment.Merchant!.ApiKeyHash))
        {
            await auditService.LogAsync("API_KEY", false, payment.Merchant.BankMerchantId, $"Refund of payment {paymentId} refused");
            return RefundResult.Unauthorized;
        }

        if (await paymentRequestRepository.TryRefundAsync(payment))
        {
            await auditService.LogAsync("REFUND", true, payment.Merchant.BankMerchantId, $"Payment {paymentId}, {payment.Amount} {payment.Currency}");
            return RefundResult.Refunded;
        }

        // Already refunded: the answer is the same as the first time.
        return payment.Status == PaymentStatus.REFUNDED ? RefundResult.Refunded : RefundResult.NotPaid;
    }

    private CreatePaymentResponse ToResponse(PaymentRequest payment)
    {
        return new CreatePaymentResponse
        {
            PaymentId = payment.PaymentId,
            PaymentUrl = $"{config["PublicUrl"]}/pay/{payment.PaymentId}"
        };
    }
}
