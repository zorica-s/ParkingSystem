using Bank.Api.Data;
using Bank.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bank.Api.Repositories;

public class CardRepository : ICardRepository
{
    private readonly BankDbContext db;

    public CardRepository(BankDbContext db)
    {
        this.db = db;
    }

    public Task<Card?> GetByPanHashAsync(string panHash)
    {
        return db.Cards.Include(c => c.Account).FirstOrDefaultAsync(c => c.PanHash == panHash);
    }
}
