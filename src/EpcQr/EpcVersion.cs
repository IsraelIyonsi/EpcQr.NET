namespace EpcQr;

/// <summary>
/// The EPC069-12 payload version. Version 001 requires the beneficiary BIC; version 002
/// makes the BIC optional (the beneficiary bank is derived from the IBAN).
/// </summary>
public enum EpcVersion
{
    /// <summary>Version "001": the beneficiary BIC is mandatory.</summary>
    Version001 = 1,

    /// <summary>Version "002": the beneficiary BIC is optional.</summary>
    Version002 = 2,
}
