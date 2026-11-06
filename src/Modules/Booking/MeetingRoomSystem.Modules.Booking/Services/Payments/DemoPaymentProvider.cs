namespace MeetingRoomSystem.Modules.Booking.Services.Payments
{
    internal class DemoPaymentProvider : IPaymentProvider
    {
        public string Name => "Demo";

        public bool SupportsDemoCompletion => true;

        public Task<PaymentInitResult> InitiateAsync(PaymentInitRequest request, CancellationToken cancellationToken)
        {
            var reference = $"DEMO-{request.PaymentId}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
            return Task.FromResult(new PaymentInitResult(reference, null));
        }

        public Task<ProviderRefundResult> RefundAsync(string providerReference, decimal amount, CancellationToken cancellationToken)
            => Task.FromResult(new ProviderRefundResult(true));
    }
}
