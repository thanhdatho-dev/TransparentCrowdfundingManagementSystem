namespace Application.Interfaces.Services
{
    /// <summary>A single queued email (already rendered). Drained by a background sender so the
    /// triggering request never blocks on SMTP and a send failure never bubbles up.</summary>
    public sealed record EmailMessage(string To, string Subject, string HtmlBody);

    /// <summary>In-process background email queue (channel-backed). Enqueue is non-blocking.</summary>
    public interface IEmailQueue
    {
        void Enqueue(EmailMessage message);
    }
}
