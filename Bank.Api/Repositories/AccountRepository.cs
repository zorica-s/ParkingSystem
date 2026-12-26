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

    public Task AddFailedLoginAsync(Guid id, int maxFailedLogins, DateTime lockUntil)
    {
        return db.Accounts
            .Where(a => a.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.LockedUntil, a => a.FailedLogins + 1 >= maxFailedLogins ? lockUntil : a.LockedUntil)
                .SetProperty(a => a.FailedLogins, a => a.FailedLogins + 1 >= maxFailedLogins ? 0 : a.FailedLogins + 1));
    }

    public Task ResetFailedLoginsAsync(Guid id)
    {
        return db.Accounts
            .Where(a => a.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.FailedLogins, 0)
                .SetProperty(a => a.LockedUntil, (DateTime?)null));
    }
}
