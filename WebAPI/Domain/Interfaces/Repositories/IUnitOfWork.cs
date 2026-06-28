
namespace Domain.Interfaces.Repositories
{
    public interface IUnitOfWork : IDisposable
    {
        IUserRepository Users { get; }
        ICampaignRepository Campaigns { get; }
        IDonationRepository Donations { get; }
        IProposalRepository Proposals { get; }
        IModerationRepository Moderation { get; }
        ITransactionRepository Transactions { get; }
        INotificationRepository Notifications { get; }
        ICampaignUpdateRepository CampaignUpdates { get; }
        Task<int> SaveChangesAsync();
    }
}
