using Bank.Api.Dtos;
using Bank.Api.Entities;
using Bank.Api.Repositories;
using Bank.Api.Security;

namespace Bank.Api.Services;

public class PaymentRequestService : IPaymentRequestService
{
    private readonly IMerchantRepository merchantRepository;
    private readonly IPaymentRequestRepository paymentRequestRepository;
    private readonly IConfiguration config;

    public PaymentRequestService(
        IMerchantRepository merchantRepository,
        IPaymentRequestRepository paymentRequestRepository,
        IConfiguration config)
    {
        this.merchantRepository = merchantRepository;
        this.paymentRequestRepository = paymentRequestRepository;
        this.config = config;
    }

    public async Task<CreatePaymentResponse?> CreateAsync(string apiKey, CreatePaymentRequest request)
    {
        // The bank checks that the request comes from the PSP (API key) for a known merchant.
        var merchant = await merchantRepository.GetByBankMerchantIdAsync(request.MerchantId);
        if (merchant == null || !ApiKeyHasher.Matches(apiKey, merchant.ApiKeyHash))
        {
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

        await paymentRequestRepository.AddAsync(payment);
        return ToResponse(payment);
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
