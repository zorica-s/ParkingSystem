using Bank.Api.Entities;

namespace Bank.Api.Repositories;

public interface ICardRepository
{
    // Finds a card by the hash of its number. Also loads the account.
    Task<Card?> GetByPanHashAsync(string panHash);
}
