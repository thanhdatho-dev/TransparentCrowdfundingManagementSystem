using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure.Identity;

namespace Infrastructure.Mappers
{
    public static class UserMappers
    {
        public static User FromAppUserToUserEntity(this AppUser appUser)
        {
            var walletAddress = WalletAddress.Create(appUser.UserName!);

            // Wallet-only accounts (SIWE) have no email until the CREATOR upgrade.
            User user;
            if (string.IsNullOrEmpty(appUser.Email))
            {
                user = User.RegisterWithWallet(walletAddress);
            }
            else
            {
                user = User.Register(walletAddress, Email.Create(appUser.Email));
                user.EmailConfirmed = appUser.EmailConfirmed;
            }

            user.Id = Guid.Parse(appUser.Id);
            user.FirstName = appUser.FirstName;
            user.LastName = appUser.LastName;
            user.AvatarUrl = appUser.AvatarUrl;
            user.Bio = appUser.Bio;
            return user;
        }

        public static AppUser FromUserToAppUserForCreate(this User user)
            => new()
            {
                UserName = user.WalletAddress.ToString(),
                Email = user.Email?.ToString(),
                EmailConfirmed = user.EmailConfirmed,
                FirstName = user.FirstName,
                LastName = user.LastName,
                AvatarUrl = user.AvatarUrl,
                Bio = user.Bio
            };

        public static AppUser FromUserToAppUserForRead(this User user)
            => new()
            {
                Id = user.Id.ToString(),
                UserName = user.WalletAddress.ToString(),
                Email = user.Email?.ToString(),
                EmailConfirmed = user.EmailConfirmed,
                FirstName = user.FirstName,
                LastName = user.LastName,
                AvatarUrl = user.AvatarUrl,
                Bio = user.Bio
            };
    }
}
