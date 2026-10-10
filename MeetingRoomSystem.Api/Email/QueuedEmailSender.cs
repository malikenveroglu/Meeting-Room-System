using System.Threading.Channels;
using MeetingRoomSystem.Shared.Email;

namespace MeetingRoomSystem.Api.Email
{
    public class QueuedEmailSender : IEmailSender
    {
        private readonly Channel<EmailMessage> _channel;

        public QueuedEmailSender(Channel<EmailMessage> channel) => _channel = channel;

        public ValueTask EnqueueAsync(EmailMessage message, CancellationToken cancellationToken = default)
            => _channel.Writer.WriteAsync(message, cancellationToken);
    }
}
