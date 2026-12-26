using Bank.Api.Entities;
using Bank.Api.Repositories;

namespace Bank.Api.Services;

// Card payment on the bank payment page (specification, card payment steps 4 and 5).
public class CardPaymentService : ICardPaymentService
{
    private readonly IPaymentRequestRepository paymentRequestRepository;
    private readonly ICardRepository cardRepository;
    private readonly ICardSecurityService cardSecurity;
    private readonly IPspNotifier pspNotifier;
    private readonly IAuditService auditService;

    public CardPaymentService(
        IPaymentRequestRepository paymentRequestRepository,
        ICardRepository cardRepository,
        ICardSecurityService cardSecurity,
        IPspNotifier pspNotifier,
        IAuditService auditService)
    {
        this.paymentRequestRepository = paymentRequestRepository;
        this.cardRepository = cardRepository;
        this.cardSecurity = cardSecurity;
        this.pspNotifier = pspNotifier;
        this.auditService = auditService;
    }

    public async Task<PaymentPageView?> GetPageAsync(Guid paymentId)
    {
        var payment = await paymentRequestRepository.GetByIdAsync(paymentId);
        if (payment == null)
        {
            return null;
        }

        await paymentRequestRepository.ExpireIfNeededAsync(payment);
        return ToView(payment);
    }

    public async Task<CardPaymentResult> PayAsync(Guid paymentId, CardForm form)
    {
        var payment = await paymentRequestRepository.GetByIdAsync(paymentId);
        if (payment == null)
        {
            return new CardPaymentResult { Outcome = CardPaymentOutcome.NotFound };
        }

        await paymentRequestRepository.ExpireIfNeededAsync(payment);
        var view = ToView(payment);
        if (view.ClosedMessage != null)
        {
            return new CardPaymentResult { Outcome = CardPaymentOutcome.LinkClosed, Page = view, Message = view.ClosedMessage };
        }

        // A QR payment link can only be paid with the bank mobile app.
        if (payment.Type != PaymentType.CARD)
        {
            return new CardPaymentResult { Outcome = CardPaymentOutcome.LinkClosed, Page = view, Message = "This payment can only be paid with a QR code." };
        }

        // 1. Check the form. Wrong input is shown on the form and doesn't use the one attempt.
        var check = CardValidator.Validate(form.CardNumber, form.HolderName, form.Expiry, form.Cvv, DateTime.UtcNow);
        if (!check.IsValid)
        {
            return new CardPaymentResult { Outcome = CardPaymentOutcome.InvalidForm, Page = view, Errors = check.Errors };
        }

        // 2. From here on the bank tries to charge the card, so the link is used up (one attempt only).
        if (!await paymentRequestRepository.TryMarkUsedAsync(paymentId))
        {
            return new CardPaymentResult { Outcome = CardPaymentOutcome.LinkClosed, Page = view, Message = "This payment link has already been used." };
        }

        // Only the last 4 digits may be written to the log.
        var cardForLog = "card ****" + check.Pan[^4..];

        // 3. Find the card and check its data (the CVV is calculated, it is not stored).
        var card = await cardRepository.GetByPanHashAsync(cardSecurity.HashPan(check.Pan));
        var cardDataCorrect = card != null
            && card.ExpMonth == check.ExpMonth
            && card.ExpYear == check.ExpYear
            && string.Equals(card.HolderName, form.HolderName!.Trim(), StringComparison.OrdinalIgnoreCase)
            && cardSecurity.CalculateCvv(check.Pan, card.ExpMonth, card.ExpYear) == form.Cvv;

        if (!cardDataCorrect)
        {
            return await FailAsync(payment, view, cardForLog, "The card data is not correct.");
        }

        if (card!.Account!.Currency != payment.Currency)
        {
            return await FailAsync(payment, view, cardForLog, $"This card can't be used for payments in {payment.Currency}.");
        }

        // 4. Reserve the money (the purchase is finished when the money is reserved).
        if (!await paymentRequestRepository.ReserveAndMarkPaidAsync(payment, card.AccountId))
        {
            return await FailAsync(payment, view, cardForLog, "There is not enough money on the account.");
        }

        await auditService.LogAsync("CARD_PAYMENT", true, cardForLog, $"Payment {payment.PaymentId}, {payment.Amount} {payment.Currency}");

        // 5. Send the result to the PSP (step 6 of the specification).
        await pspNotifier.SendResultAsync(payment);
        return new CardPaymentResult { Outcome = CardPaymentOutcome.Success, Page = view, Message = "Payment successful." };
    }

    private async Task<CardPaymentResult> FailAsync(
        PaymentRequest payment, PaymentPageView view, string cardForLog, string message)
    {
        payment.Status = PaymentStatus.FAILED;
        await paymentRequestRepository.SaveAsync();
        await auditService.LogAsync("CARD_PAYMENT", false, cardForLog, $"Payment {payment.PaymentId}: {message}");
        await pspNotifier.SendResultAsync(payment);
        return new CardPaymentResult { Outcome = CardPaymentOutcome.Failed, Page = view, Message = message };
    }

    private static PaymentPageView ToView(PaymentRequest payment)
    {
        string? closed = null;
        if (payment.Status == PaymentStatus.EXPIRED)
        {
            closed = "This payment link has expired (it is valid 10 minutes).";
        }
        else if (payment.Used || payment.Status != PaymentStatus.CREATED)
        {
            closed = "This payment link has already been used.";
        }

        var view = new PaymentPageView
        {
            PaymentId = payment.PaymentId,
            MerchantName = payment.Merchant!.Name,
            Amount = payment.Amount,
            Currency = payment.Currency,
            Type = payment.Type.ToString(),
            Status = payment.Status.ToString(),
            ExpiresAt = payment.ExpiresAt,
            AmountRsd = payment.AmountRsd,
            ExchangeRate = payment.ExchangeRate,
            ClosedMessage = closed
        };

        // QR payment: the IPS QR code with the merchant's account, name, amount in RSD and the reference.
        if (payment.Type == PaymentType.QR)
        {
            view.QrText = IpsQrCode.Create(new IpsQrCode.QrData
            {
                AccountNumber = payment.Merchant.Account!.AccountNumber,
                PayeeName = payment.Merchant.Name,
                AmountRsd = payment.AmountRsd!.Value,
                PaymentCode = "221",       // payment for goods and services
                Purpose = "Parking",
                Reference = payment.QrReference
            });
        }

        return view;
    }
}
