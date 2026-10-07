using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using EpcQr.Internal;

namespace EpcQr;

/// <summary>
/// Builds and parses the EPC069-12 "Quick Response Code: Guidelines to Enable the Scan2Pay
/// Service" payload, known as the GiroCode or EPC QR, which encodes a SEPA Credit Transfer
/// into a line-separated text block. Zero runtime dependencies, deterministic, offline.
/// This produces and consumes the text payload only; pair it with any QR renderer to draw
/// the image.
/// </summary>
public static class EpcQr
{
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    /// <summary>The EPC069-12 maximum payload size in bytes (measured as UTF-8).</summary>
    public const int MaxByteLength = EpcLimits.MaxPayloadBytes;

    /// <summary>
    /// Returns the UTF-8 byte length of a payload, the measure the EPC069-12
    /// <see cref="MaxByteLength"/> limit is applied against.
    /// </summary>
    /// <param name="payload">The payload string.</param>
    /// <returns>The number of bytes when the payload is encoded as UTF-8.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="payload"/> is null.</exception>
    public static int GetByteLength(string payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        return Utf8NoBom.GetByteCount(payload);
    }

    /// <summary>
    /// Validates a payment against the EPC069-12 rules and serializes it to the text payload.
    /// </summary>
    /// <param name="payment">The payment to encode.</param>
    /// <returns>The line-separated (LF) payload string.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="payment"/> is null.</exception>
    /// <exception cref="EpcQrValidationException">The payment violates an EPC069-12 rule.</exception>
    public static string Build(EpcQrPayment payment)
    {
        ArgumentNullException.ThrowIfNull(payment);

        string? fieldError = ValidateFields(payment);
        if (fieldError is not null)
        {
            throw new EpcQrValidationException(fieldError);
        }

        string payload = Serialize(payment);

        string? sizeError = CheckByteLimit(payload);
        if (sizeError is not null)
        {
            throw new EpcQrValidationException(sizeError);
        }

        return payload;
    }

    /// <summary>
    /// Parses an EPC069-12 payload into a <see cref="EpcQrPayment"/>. The structural markers,
    /// version, character set, amount and line count are checked while reading, then the
    /// recovered payment is run through the same rules <see cref="Build(EpcQrPayment)"/>
    /// enforces, so a payload only parses when it describes a payment Build would accept.
    /// </summary>
    /// <param name="payload">The raw payload string.</param>
    /// <returns>The parsed payment.</returns>
    /// <exception cref="EpcQrParseException">The payload is null, empty, or malformed.</exception>
    public static EpcQrPayment Parse(string payload)
    {
        if (string.IsNullOrEmpty(payload))
        {
            throw new EpcQrParseException("Payload is null or empty.");
        }

        string[] lines = SplitLines(payload);

        // Tolerate a single trailing empty line, as produced by a trailing newline. A
        // canonical payload never ends with an empty line, so this cannot hide a real field.
        if (lines.Length > 0 && lines[^1].Length == 0)
        {
            lines = lines[..^1];
        }

        if (lines.Length < EpcLineIndex.MandatoryLineCount)
        {
            throw new EpcQrParseException(
                $"Payload has {lines.Length} lines, fewer than the required {EpcLineIndex.MandatoryLineCount}.");
        }

        if (lines.Length > EpcLineIndex.MaxLineCount)
        {
            throw new EpcQrParseException(
                $"Payload has {lines.Length} lines, more than the maximum {EpcLineIndex.MaxLineCount}.");
        }

        RequireMarker(lines[EpcLineIndex.ServiceTag], EpcMarkers.ServiceTag, "service tag");
        EpcVersion version = ParseVersion(lines[EpcLineIndex.Version]);
        EpcCharacterSet characterSet = ParseCharacterSet(lines[EpcLineIndex.CharacterSet]);
        RequireMarker(lines[EpcLineIndex.Identification], EpcMarkers.Identification, "identification");

        var payment = new EpcQrPayment
        {
            Version = version,
            CharacterSet = characterSet,
            Bic = NullIfEmpty(lines[EpcLineIndex.Bic]),
            BeneficiaryName = lines[EpcLineIndex.BeneficiaryName],
            Iban = lines[EpcLineIndex.Iban],
            Amount = ParseAmount(LineOrEmpty(lines, EpcLineIndex.Amount)),
            PurposeCode = NullIfEmpty(LineOrEmpty(lines, EpcLineIndex.PurposeCode)),
            StructuredRemittance = NullIfEmpty(LineOrEmpty(lines, EpcLineIndex.StructuredRemittance)),
            UnstructuredRemittance = NullIfEmpty(LineOrEmpty(lines, EpcLineIndex.UnstructuredRemittance)),
            BeneficiaryToOriginatorInfo = NullIfEmpty(LineOrEmpty(lines, EpcLineIndex.BeneficiaryToOriginatorInfo)),
        };

        string? fieldError = ValidateFields(payment);
        if (fieldError is not null)
        {
            throw new EpcQrParseException(fieldError);
        }

        string? sizeError = CheckByteLimit(Serialize(payment));
        if (sizeError is not null)
        {
            throw new EpcQrParseException(sizeError);
        }

        return payment;
    }

    /// <summary>
    /// Attempts to parse an EPC069-12 payload. Never throws.
    /// </summary>
    /// <param name="payload">The raw payload string.</param>
    /// <param name="payment">The parsed payment on success; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="true"/> when parsing succeeds; otherwise <see langword="false"/>.</returns>
    public static bool TryParse(string payload, [NotNullWhen(true)] out EpcQrPayment? payment)
    {
        try
        {
            payment = Parse(payload);
            return true;
        }
        catch (EpcQrParseException)
        {
            payment = null;
            return false;
        }
    }

    private static string Serialize(EpcQrPayment payment)
    {
        string[] lines =
        [
            EpcMarkers.ServiceTag,
            VersionToText(payment.Version),
            CharacterSetToText(payment.CharacterSet),
            EpcMarkers.Identification,
            payment.Bic ?? string.Empty,
            payment.BeneficiaryName,
            payment.Iban,
            FormatAmount(payment.Amount),
            payment.PurposeCode ?? string.Empty,
            payment.StructuredRemittance ?? string.Empty,
            payment.UnstructuredRemittance ?? string.Empty,
            payment.BeneficiaryToOriginatorInfo ?? string.Empty,
        ];

        int lineCount = TrimTrailingEmptyOptionalLines(lines);
        return string.Join(EpcMarkers.LineSeparator, lines, 0, lineCount);
    }

    /// <summary>
    /// The single source of truth for what a valid payment is. Returns a message describing
    /// the first violation, or <see langword="null"/> when the payment is valid. Both
    /// <see cref="Build(EpcQrPayment)"/> and <see cref="Parse(string)"/> run this so they
    /// agree, each wrapping the message in its own exception type.
    /// </summary>
    private static string? ValidateFields(EpcQrPayment payment)
    {
        if (!Enum.IsDefined(payment.Version))
        {
            return $"Version '{payment.Version}' is not a defined EPC version.";
        }

        if (!Enum.IsDefined(payment.CharacterSet))
        {
            return $"Character set '{payment.CharacterSet}' is not a defined EPC character set.";
        }

        string? separatorError =
            CheckNoControlCharacters(payment.Bic, nameof(payment.Bic))
            ?? CheckNoControlCharacters(payment.BeneficiaryName, nameof(payment.BeneficiaryName))
            ?? CheckNoControlCharacters(payment.Iban, nameof(payment.Iban))
            ?? CheckNoControlCharacters(payment.PurposeCode, nameof(payment.PurposeCode))
            ?? CheckNoControlCharacters(payment.StructuredRemittance, nameof(payment.StructuredRemittance))
            ?? CheckNoControlCharacters(payment.UnstructuredRemittance, nameof(payment.UnstructuredRemittance))
            ?? CheckNoControlCharacters(payment.BeneficiaryToOriginatorInfo, nameof(payment.BeneficiaryToOriginatorInfo));
        if (separatorError is not null)
        {
            return separatorError;
        }

        if (payment.Version == EpcVersion.Version001 && string.IsNullOrEmpty(payment.Bic))
        {
            return "The BIC is mandatory for EPC version 001.";
        }

        if (!string.IsNullOrEmpty(payment.Bic)
            && payment.Bic.Length != EpcLimits.BicLengthShort
            && payment.Bic.Length != EpcLimits.BicLengthLong)
        {
            return $"The BIC must be {EpcLimits.BicLengthShort} or {EpcLimits.BicLengthLong} characters.";
        }

        if (string.IsNullOrEmpty(payment.BeneficiaryName))
        {
            return "The beneficiary name is mandatory.";
        }

        if (payment.BeneficiaryName.Length > EpcLimits.MaxBeneficiaryNameLength)
        {
            return $"The beneficiary name exceeds the maximum of {EpcLimits.MaxBeneficiaryNameLength} characters.";
        }

        if (string.IsNullOrEmpty(payment.Iban))
        {
            return "The IBAN is mandatory.";
        }

        if (payment.Iban.Length > EpcLimits.MaxIbanLength)
        {
            return $"The IBAN exceeds the maximum of {EpcLimits.MaxIbanLength} characters.";
        }

        string? amountError = CheckAmount(payment.Amount);
        if (amountError is not null)
        {
            return amountError;
        }

        if (payment.PurposeCode is { Length: > EpcLimits.MaxPurposeCodeLength })
        {
            return $"The purpose code exceeds the maximum of {EpcLimits.MaxPurposeCodeLength} characters.";
        }

        if (!string.IsNullOrEmpty(payment.StructuredRemittance) && !string.IsNullOrEmpty(payment.UnstructuredRemittance))
        {
            return "Structured and unstructured remittance are mutually exclusive; set only one.";
        }

        if (payment.StructuredRemittance is { Length: > EpcLimits.MaxStructuredRemittanceLength })
        {
            return $"The structured remittance exceeds the maximum of {EpcLimits.MaxStructuredRemittanceLength} characters.";
        }

        if (payment.UnstructuredRemittance is { Length: > EpcLimits.MaxUnstructuredRemittanceLength })
        {
            return $"The unstructured remittance exceeds the maximum of {EpcLimits.MaxUnstructuredRemittanceLength} characters.";
        }

        if (payment.BeneficiaryToOriginatorInfo is { Length: > EpcLimits.MaxBeneficiaryToOriginatorInfoLength })
        {
            return $"The beneficiary-to-originator information exceeds the maximum of {EpcLimits.MaxBeneficiaryToOriginatorInfoLength} characters.";
        }

        return null;
    }

    private static string? CheckNoControlCharacters(string? value, string field)
    {
        if (value is null)
        {
            return null;
        }

        foreach (char c in value)
        {
            if (c < EpcText.ControlCharacterCeiling)
            {
                return $"The field '{field}' must not contain line separators or control characters.";
            }
        }

        return null;
    }

    private static string? CheckAmount(decimal? amount)
    {
        if (amount is not decimal value)
        {
            return null;
        }

        if (value < EpcAmount.Minimum || value > EpcAmount.Maximum)
        {
            return $"The amount must be between {EpcAmount.Minimum.ToString(CultureInfo.InvariantCulture)} and {EpcAmount.Maximum.ToString(CultureInfo.InvariantCulture)} euro.";
        }

        if (value != decimal.Round(value, EpcAmount.MaxDecimalPlaces))
        {
            return $"The amount must have at most {EpcAmount.MaxDecimalPlaces} decimal places.";
        }

        return null;
    }

    private static string? CheckByteLimit(string payload)
    {
        int byteLength = Utf8NoBom.GetByteCount(payload);
        return byteLength > EpcLimits.MaxPayloadBytes
            ? $"Payload is {byteLength} bytes, which exceeds the EPC069-12 limit of {EpcLimits.MaxPayloadBytes} bytes."
            : null;
    }

    private static string FormatAmount(decimal? amount) =>
        amount is decimal value
            ? EpcMarkers.AmountCurrencyPrefix + value.ToString(EpcAmount.Format, CultureInfo.InvariantCulture)
            : string.Empty;

    private static decimal? ParseAmount(string line)
    {
        if (string.IsNullOrEmpty(line))
        {
            return null;
        }

        if (!line.StartsWith(EpcMarkers.AmountCurrencyPrefix, StringComparison.Ordinal))
        {
            throw new EpcQrParseException(
                $"The amount '{line}' must start with '{EpcMarkers.AmountCurrencyPrefix}'.");
        }

        string number = line[EpcMarkers.AmountCurrencyPrefix.Length..];
        if (!decimal.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal value))
        {
            throw new EpcQrParseException($"The amount '{line}' is not a valid decimal.");
        }

        return value;
    }

    private static int TrimTrailingEmptyOptionalLines(string[] lines)
    {
        int count = lines.Length;
        while (count > EpcLineIndex.MandatoryLineCount && lines[count - 1].Length == 0)
        {
            count--;
        }

        return count;
    }

    private static string[] SplitLines(string payload)
    {
        string[] lines = payload.Split(EpcMarkers.LineSeparator);
        for (int i = 0; i < lines.Length; i++)
        {
            lines[i] = lines[i].TrimEnd(EpcMarkers.CarriageReturn);
        }

        return lines;
    }

    private static string LineOrEmpty(string[] lines, int index) =>
        index < lines.Length ? lines[index] : string.Empty;

    private static string? NullIfEmpty(string value) => value.Length == 0 ? null : value;

    private static void RequireMarker(string actual, string expected, string label)
    {
        if (!string.Equals(actual, expected, StringComparison.Ordinal))
        {
            throw new EpcQrParseException($"Expected {label} '{expected}' but found '{actual}'.");
        }
    }

    private static string VersionToText(EpcVersion version) => version switch
    {
        EpcVersion.Version001 => EpcMarkers.Version001Text,
        EpcVersion.Version002 => EpcMarkers.Version002Text,
        _ => throw new EpcQrValidationException($"Version '{version}' is not a defined EPC version."),
    };

    private static EpcVersion ParseVersion(string text) => text switch
    {
        EpcMarkers.Version001Text => EpcVersion.Version001,
        EpcMarkers.Version002Text => EpcVersion.Version002,
        _ => throw new EpcQrParseException($"Unknown EPC version '{text}'."),
    };

    private static string CharacterSetToText(EpcCharacterSet characterSet) =>
        ((int)characterSet).ToString(CultureInfo.InvariantCulture);

    private static EpcCharacterSet ParseCharacterSet(string text)
    {
        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int code)
            || code < EpcCharacterSetRange.Minimum
            || code > EpcCharacterSetRange.Maximum)
        {
            throw new EpcQrParseException($"Unknown EPC character set '{text}'.");
        }

        return (EpcCharacterSet)code;
    }
}
