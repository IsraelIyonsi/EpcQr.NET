namespace EpcQr;

/// <summary>
/// Thrown by <see cref="EpcQr.Parse(string)"/> when a payload is malformed: a null or empty
/// input, the wrong service tag or identification, an unknown version or character set, an
/// unparseable amount, or the wrong number of lines.
/// </summary>
public sealed class EpcQrParseException : Exception
{
    /// <summary>Initializes a new instance with a descriptive message.</summary>
    /// <param name="message">The reason parsing failed.</param>
    public EpcQrParseException(string message)
        : base(message)
    {
    }
}
