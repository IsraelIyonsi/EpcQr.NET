namespace EpcQr;

/// <summary>
/// A SEPA Credit Transfer described by the EPC069-12 "Scan2Pay" payload (GiroCode / EPC QR).
/// The property order mirrors the strict line order of the payload.
/// </summary>
public sealed record EpcQrPayment
{
    /// <summary>The payload version. Defaults to <see cref="EpcVersion.Version002"/>.</summary>
    public EpcVersion Version { get; init; } = EpcVersion.Version002;

    /// <summary>The character set code. Defaults to <see cref="EpcCharacterSet.Utf8"/>.</summary>
    public EpcCharacterSet CharacterSet { get; init; } = EpcCharacterSet.Utf8;

    /// <summary>
    /// The BIC of the beneficiary bank (8 or 11 characters). Mandatory for
    /// <see cref="EpcVersion.Version001"/>, optional for <see cref="EpcVersion.Version002"/>.
    /// </summary>
    public string? Bic { get; init; }

    /// <summary>The name of the beneficiary. Mandatory, at most 70 characters.</summary>
    public string BeneficiaryName { get; init; } = string.Empty;

    /// <summary>The IBAN of the beneficiary account. Mandatory.</summary>
    public string Iban { get; init; } = string.Empty;

    /// <summary>
    /// The amount in euro, or <see langword="null"/> to omit it. When present it must be
    /// between 0.01 and 999999999.99 with at most two decimal places.
    /// </summary>
    public decimal? Amount { get; init; }

    /// <summary>The optional purpose code (AT-44), at most 4 characters.</summary>
    public string? PurposeCode { get; init; }

    /// <summary>
    /// The optional structured remittance (ISO 11649 Creditor Reference), at most 35
    /// characters. Mutually exclusive with <see cref="UnstructuredRemittance"/>.
    /// </summary>
    public string? StructuredRemittance { get; init; }

    /// <summary>
    /// The optional unstructured remittance information, at most 140 characters.
    /// Mutually exclusive with <see cref="StructuredRemittance"/>.
    /// </summary>
    public string? UnstructuredRemittance { get; init; }

    /// <summary>The optional beneficiary-to-originator information, at most 70 characters.</summary>
    public string? BeneficiaryToOriginatorInfo { get; init; }
}
