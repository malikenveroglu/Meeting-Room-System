namespace MeetingRoomSystem.Modules.Booking.Services.Payments
{
    public record PaymentInitRequest(long PaymentId, long BookingId, decimal Amount, string Currency, string Description);

    /// <param name="ProviderReference">Provayderin tərəfindəki əməliyyat nömrəsi.</param>
    /// <param name="RedirectUrl">Provayderin ödəniş səhifəsi. Demo-da null (öz səhifəmiz açılır).</param>
    public record PaymentInitResult(string ProviderReference, string? RedirectUrl);

    public record ProviderRefundResult(bool Success, string? Error = null);

    /// <summary>
    /// Ödəniş provayderi üçün ümumi interfeys. Real provayder əlavə olunanda yalnız bu interfeysi
    /// həyata keçirən yeni sinif yazılır və ServiceCollectionExtensions-da qeydiyyat dəyişir.
    /// </summary>
    public interface IPaymentProvider
    {
        string Name { get; }

        /// <summary>true olarsa, ödəniş nəticəsi saytın öz demo səhifəsindən təsdiqlənə bilər.</summary>
        bool SupportsDemoCompletion { get; }

        Task<PaymentInitResult> InitiateAsync(PaymentInitRequest request, CancellationToken cancellationToken);

        Task<ProviderRefundResult> RefundAsync(string providerReference, decimal amount, CancellationToken cancellationToken);
    }
}
