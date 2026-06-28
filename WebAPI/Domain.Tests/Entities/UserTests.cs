using Domain.Entities;
using Domain.Events;
using Domain.ValueObjects;
using FluentAssertions;

namespace Domain.Tests.Entities
{
    public class UserTests
    {
        private readonly WalletAddress _wallet = WalletAddress.Create("0x1234567890abcdef1234567890abcdef12345678");
        private readonly Email _email = Email.Create("test@example.com");

        [Fact]
        public void Register_ValidData_CreatesUserWithCorrectProperties()
        {
            var user = User.Register(_wallet, _email);

            user.WalletAddress.Should().Be(_wallet);
            user.Email.Should().Be(_email);
        }

        [Fact]
        public void Register_ValidData_SetsEmailConfirmedTrue()
        {
            var user = User.Register(_wallet, _email);

            user.EmailConfirmed.Should().BeTrue();
        }

        [Fact]
        public void Register_ValidData_SetsCreatedTimestamp()
        {
            var before = DateTime.UtcNow;

            var user = User.Register(_wallet, _email);

            user.Created.Should().BeOnOrAfter(before);
            user.Created.Should().BeOnOrBefore(DateTime.UtcNow);
        }

        [Fact]
        public void Register_ValidData_SetsCreatedByToWalletValue()
        {
            var user = User.Register(_wallet, _email);

            user.CreatedBy.Should().Be(_wallet.Value);
        }

        [Fact]
        public void Register_ValidData_RaisesUserRegisteredEvent()
        {
            var user = User.Register(_wallet, _email);

            user.DomainEvents.Should().ContainSingle()
                .Which.Should().BeOfType<UserRegisteredEvent>()
                .Which.Should().Match<UserRegisteredEvent>(e =>
                    e.UserId == user.Id &&
                    e.Email == _email.Value &&
                    e.WalletAddress == _wallet.Value);
        }

        // ---- RegisterWithWallet (wallet-first SIWE account) ----

        [Fact]
        public void RegisterWithWallet_CreatesUnconfirmedWalletOnlyAccount()
        {
            var user = User.RegisterWithWallet(_wallet);

            user.WalletAddress.Should().Be(_wallet);
            user.Email.Should().BeNull();
            user.EmailConfirmed.Should().BeFalse();
            user.CreatedBy.Should().Be(_wallet.Value);
        }

        [Fact]
        public void RegisterWithWallet_DoesNotRaiseRegisteredEvent()
        {
            // No email address yet → no welcome email to send.
            var user = User.RegisterWithWallet(_wallet);

            user.DomainEvents.Should().BeEmpty();
        }

        // ---- ConfirmEmailAddress (wallet-first → email upgrade) ----

        [Fact]
        public void ConfirmEmailAddress_AttachesAndConfirmsEmail()
        {
            var user = User.RegisterWithWallet(_wallet);

            user.ConfirmEmailAddress(_email);

            user.Email.Should().Be(_email);
            user.EmailConfirmed.Should().BeTrue();
        }

        // ---- UpdateProfile ----

        [Fact]
        public void UpdateProfile_SetsProvidedFields()
        {
            var user = User.RegisterWithWallet(_wallet);

            user.UpdateProfile("Ada", "Lovelace", "https://cdn/a.png", "bio");

            user.FirstName.Should().Be("Ada");
            user.LastName.Should().Be("Lovelace");
            user.AvatarUrl.Should().Be("https://cdn/a.png");
            user.Bio.Should().Be("bio");
        }

        [Fact]
        public void UpdateProfile_NullFields_LeaveExistingUnchanged()
        {
            var user = User.RegisterWithWallet(_wallet);
            user.UpdateProfile("Ada", "Lovelace", null, null);

            user.UpdateProfile(firstName: null, lastName: "Byron", avatarUrl: null, bio: null);

            user.FirstName.Should().Be("Ada");   // unchanged
            user.LastName.Should().Be("Byron");  // updated
        }
    }
}
