using Domain.Entities.Common;
using Domain.Events;
using Domain.ValueObjects;

namespace Domain.Entities
{
    public class User : AuditableBaseEntity
    {
        public WalletAddress WalletAddress { get; private set; } = null!;
        public Email? Email { get; private set; }
        public bool EmailConfirmed { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? AvatarUrl { get; set; }
        public string? Bio { get; set; }

        private User(WalletAddress walletAddress, Email email)
        {
            WalletAddress = walletAddress;
            Email = email;
        }

        public static User Register(WalletAddress walletAddress, Email email)
        {
            var user = new User(walletAddress, email)
            {
                EmailConfirmed = true,
                Created = DateTime.UtcNow,
                CreatedBy = walletAddress.Value
            };

            user.RaiseDomainEvent(new UserRegisteredEvent(
                user.Id,
                email.Value,
                walletAddress.Value));

            return user;
        }

        /// <summary>
        /// Wallet-only account created on first SIWE verification. The wallet is the identity;
        /// email stays null until the user adds it for the CREATOR upgrade. No welcome email
        /// is raised (there's no address to send to yet).
        /// </summary>
        public static User RegisterWithWallet(WalletAddress walletAddress)
            => new(walletAddress, email: null!)
            {
                Email = null,
                EmailConfirmed = false,
                Created = DateTime.UtcNow,
                CreatedBy = walletAddress.Value
            };

        /// <summary>Attach and confirm an email to an existing wallet-only account.</summary>
        public void ConfirmEmailAddress(Email email)
        {
            Email = email;
            EmailConfirmed = true;
        }

        /// <summary>Edit the web2 profile (PATCH /users/me). Null args leave the field unchanged.</summary>
        public void UpdateProfile(string? firstName, string? lastName, string? avatarUrl, string? bio)
        {
            if (firstName is not null) FirstName = firstName;
            if (lastName is not null) LastName = lastName;
            if (avatarUrl is not null) AvatarUrl = avatarUrl;
            if (bio is not null) Bio = bio;
        }
    }
}

