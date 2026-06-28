using System.Threading.Channels;
using Application.Interfaces.Services;

namespace Infrastructure.Services.Notifications
{
    /// <summary>
    /// Unbounded in-process channel of outbound emails. Enqueue is synchronous and non-blocking;
    /// the <see cref="EmailDispatchBackgroundService"/> drains it off the request path.
    /// </summary>
    public sealed class EmailQueue : IEmailQueue
    {
        private readonly Channel<EmailMessage> _channel =
            Channel.CreateUnbounded<EmailMessage>(new UnboundedChannelOptions { SingleReader = true });

        public ChannelReader<EmailMessage> Reader => _channel.Reader;

        public void Enqueue(EmailMessage message) => _channel.Writer.TryWrite(message);
    }
}
