using Psp.Api.Repositories;

namespace Psp.Api.Services;

public class CheckoutService : ICheckoutService
{
    private readonly ITransactionRepository transactionRepository;

    public CheckoutService(ITransactionRepository transactionRepository)
    {
        this.transactionRepository = transactionRepository;
    }

    public async Task<CheckoutView?> GetAsync(Guid transactionId)
    {
        var transaction = await transactionRepository.GetByIdAsync(transactionId);
        if (transaction == null)
        {
            return null;
        }

        return new CheckoutView
        {
            TransactionId = transaction.Id,
            ClientName = transaction.Client!.Name,
            Amount = transaction.Amount,
            Currency = transaction.Currency,
            Status = transaction.Status.ToString(),

            // Only the payment methods this client uses and that are active.
            PaymentMethods = transaction.Client.PaymentMethods
                .Where(p => p.IsActive)
                .Select(p => (p.PaymentMethod!.Code, p.PaymentMethod.Name))
                .ToList()
        };
    }
}
