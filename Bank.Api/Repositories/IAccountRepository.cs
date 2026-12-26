using Bank.Api.Entities;

namespace Bank.Api.Repositories;

public interface IAccountRepository
{
    Task<Account?> GetByUsernameAsync(string username);
    Task<Account?> GetByIdAsync(Guid id);

    // Counts a wrong password. The last allowed one locks the login until lockUntil and starts counting again.
    // One update in the database, so many attempts at the same time are all counted.
    Task AddFailedLoginAsync(Guid id, int maxFailedLogins, DateTime lockUntil);

    Task ResetFailedLoginsAsync(Guid id);
}
