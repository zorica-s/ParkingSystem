using Bank.Api.Entities;

namespace Bank.Api.Repositories;

public interface IAccountRepository
{
    Task<Account?> GetByUsernameAsync(string username);
    Task<Account?> GetByIdAsync(Guid id);
}
