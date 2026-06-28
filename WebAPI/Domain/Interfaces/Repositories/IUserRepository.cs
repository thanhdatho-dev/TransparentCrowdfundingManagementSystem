using Domain.Entities;

namespace Domain.Interfaces.Repositories
{
    public interface IUserRepository
    {
        Task<User?> FindByIdAsync(string userId);
        Task<bool> ExistsByEmailAsync(string email, CancellationToken ct = default);
        Task<User?> FindByNameAsync(string username);
        Task<bool> CreateAsync(User user);
        Task<bool> UpdateAsync(User user);

        Task<bool> IsInRoleAsync(string username, string role);
        /// <summary>Add the role if the user doesn't already have it. Returns true if it was newly added.</summary>
        Task<bool> AddToRoleAsync(string username, string role);
    }
}
