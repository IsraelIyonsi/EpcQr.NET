namespace EpcQr;

/// <summary>
/// Thrown by <see cref="EpcQr.Build(EpcQrPayment)"/> when a payment violates an EPC069-12
/// rule: a missing mandatory field, a value over its length limit, an out-of-range or
/// over-precise amount, both remittance fields set at once, or a payload over the byte limit.
/// </summary>
public sealed class EpcQrValidationException : Exception
{
    /// <summary>Initializes a new instance with a descriptive message.</summary>
    /// <param name="message">The reason validation failed.</param>
    public EpcQrValidationException(string message)
        : base(message)
    {
    }
}
