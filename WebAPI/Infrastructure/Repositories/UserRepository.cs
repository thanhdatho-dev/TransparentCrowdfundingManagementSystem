using Domain.Entities;
using Domain.Interfaces.Repositories;
using Infrastructure.Identity;
using Infrastructure.Mappers;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Repositories
{
    public class UserRepository(UserManager<AppUser> userManager) : IUserRepository
    {
        private readonly UserManager<AppUser> _userManager = userManager;

        public async Task<bool> IsInRoleAsync(string username, string role)
        {
            var identity = await _userManager.FindByNameAsync(username).ConfigureAwait(false);
            return identity is not null && await _userManager.IsInRoleAsync(identity, role).ConfigureAwait(false);
        }

        public async Task<bool> AddToRoleAsync(string username, string role)
        {
            var identity = await _userManager.FindByNameAsync(username).ConfigureAwait(false);
            if (identity is null) return false;
            if (await _userManager.IsInRoleAsync(identity, role).ConfigureAwait(false)) return false;
            var result = await _userManager.AddToRoleAsync(identity, role).ConfigureAwait(false);
            return result.Succeeded;
        }

        public async Task<bool> CreateAsync(User user)
        {
            var identity = user.FromUserToAppUserForCreate();
            var result = await _userManager.CreateAsync(identity).ConfigureAwait(false);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(identity, "User").ConfigureAwait(false);
            }
            return result.Succeeded;
        }

        public async Task<bool> ExistsByEmailAsync(string email, CancellationToken ct = default) =>
            await _userManager.FindByEmailAsync(email).ConfigureAwait(false) is not null;

        public async Task<User?> FindByIdAsync(string userId)
        {
            var identity = await _userManager.FindByIdAsync(userId);
            return identity?.FromAppUserToUserEntity();
        }

        public async Task<User?> FindByNameAsync(string username)
        {
            var identity = await _userManager.FindByNameAsync(username);
            return identity?.FromAppUserToUserEntity();
        }

        public async Task<bool> UpdateAsync(User user)
        {
            // Load the tracked identity by id, then apply the mutable fields — UserManager.Update
            // needs the existing row (id + concurrency stamp), not a detached rebuild.
            var identity = await _userManager.FindByIdAsync(user.Id.ToString()).ConfigureAwait(false);
            if (identity is null) return false;

            identity.Email = user.Email?.ToString();
            identity.EmailConfirmed = user.EmailConfirmed;
            identity.FirstName = user.FirstName;
            identity.LastName = user.LastName;
            identity.AvatarUrl = user.AvatarUrl;
            identity.Bio = user.Bio;

            var result = await _userManager.UpdateAsync(identity).ConfigureAwait(false);
            return result.Succeeded;
        }
    }
}
