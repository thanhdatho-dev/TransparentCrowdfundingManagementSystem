namespace Domain.Enums
{
    /// <summary>Status of a user-submitted tx the backend is tracking (after prepare-*).</summary>
    public enum TransactionStatus
    {
        PENDING = 0,
        CONFIRMED = 1,
        FAILED = 2
    }
}
