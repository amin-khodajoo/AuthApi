using AuthApi.Models;

namespace AuthApi.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);

    Task<User?> GetByEmailAsync(string email);

    Task<bool> AddAsync(User user);

    Task SaveChangesAsync();
}