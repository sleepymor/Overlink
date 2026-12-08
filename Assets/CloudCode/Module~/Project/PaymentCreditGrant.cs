using System;
using System.Threading.Tasks;

namespace OverlinkProgression;

public sealed class PaymentReceipt
{
    public string TransactionId { get; set; } = "";
    public string PackageId { get; set; } = "";
    public int TotalCredits { get; set; }
}

// No CloudCodeFunction here. Only the payment verifier may construct this input
// from a stored account-bound order and independently verified Midtrans status.
public sealed record VerifiedPaymentGrant(string OrderId, string TransactionId, string PackageId, int TotalCredits);

public sealed class PaymentCreditGrant
{
    public const int MaxPaymentReceipts = 256;
    private readonly ProtectedProgressionRepository repository;
    public PaymentCreditGrant(ProtectedProgressionRepository repository) => this.repository = repository;

    public Task<bool> ApplyAsync(string playerId, VerifiedPaymentGrant grant)
    {
        if (string.IsNullOrWhiteSpace(grant.OrderId) || grant.OrderId.Length > 50
            || string.IsNullOrWhiteSpace(grant.TransactionId) || grant.TransactionId.Length > 128
            || string.IsNullOrWhiteSpace(grant.PackageId) || grant.PackageId.Length > 64 || grant.TotalCredits <= 0)
            throw new InvalidOperationException("Invalid verified payment grant.");
        return repository.MutateAsync(playerId, state =>
        {
            state.PaymentReceipts ??= new();
            if (state.PaymentReceipts.TryGetValue(grant.OrderId, out var receipt))
            {
                if (receipt.TransactionId != grant.TransactionId || receipt.PackageId != grant.PackageId
                    || receipt.TotalCredits != grant.TotalCredits)
                    throw new InvalidOperationException("Payment receipt mismatch; operator review required.");
                return false;
            }
            if (state.PaymentReceipts.Count >= MaxPaymentReceipts)
                throw new InvalidOperationException("Payment receipt budget exceeded; operator review required.");
            state.SignalCredits = checked(state.SignalCredits + grant.TotalCredits);
            state.PaymentReceipts.Add(grant.OrderId, new PaymentReceipt
            {
                TransactionId = grant.TransactionId, PackageId = grant.PackageId, TotalCredits = grant.TotalCredits
            });
            return true;
        });
    }
}
