using Bank.Api.Data;
using Bank.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bank.Api.Repositories;

public class AccountRepository : IAccountRepository
{
    private readonly BankDbContext db;

    public AccountRepository(BankDbContext db)
    {
        this.db = db;
    }

    public Task<Account?> GetByUsernameAsync(string username)
    {
        return db.Accounts.FirstOrDefaultAsync(a => a.Username == username);
    }

    public Task<Account?> GetByIdAsync(Guid id)
    {
        return db.Accounts.FirstOrDefaultAsync(a => a.Id == id);
    }
}
