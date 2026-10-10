namespace MeetingRoomSystem.Shared.Email
{
    public interface IEmailSender
    {
        ValueTask EnqueueAsync(EmailMessage message, CancellationToken cancellationToken = default);
    }
}
