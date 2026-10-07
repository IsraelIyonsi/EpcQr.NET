namespace EpcQr.Internal;

internal static class EpcMarkers
{
    public const string ServiceTag = "BCD";
    public const string Identification = "SCT";
    public const string Version001Text = "001";
    public const string Version002Text = "002";
    public const string AmountCurrencyPrefix = "EUR";
    public const char LineSeparator = '\n';
    public const char CarriageReturn = '\r';
}

internal static class EpcLineIndex
{
    public const int ServiceTag = 0;
    public const int Version = 1;
    public const int CharacterSet = 2;
    public const int Identification = 3;
    public const int Bic = 4;
    public const int BeneficiaryName = 5;
    public const int Iban = 6;
    public const int Amount = 7;
    public const int PurposeCode = 8;
    public const int StructuredRemittance = 9;
    public const int UnstructuredRemittance = 10;
    public const int BeneficiaryToOriginatorInfo = 11;

    // The mandatory block runs through the IBAN line; optional lines follow.
    public const int MandatoryLineCount = Iban + 1;
    public const int MaxLineCount = BeneficiaryToOriginatorInfo + 1;
}

internal static class EpcLimits
{
    public const int MaxBeneficiaryNameLength = 70;
    public const int MaxIbanLength = 34;
    public const int MaxPurposeCodeLength = 4;
    public const int MaxStructuredRemittanceLength = 35;
    public const int MaxUnstructuredRemittanceLength = 140;
    public const int MaxBeneficiaryToOriginatorInfoLength = 70;
    public const int MaxPayloadBytes = 331;

    public const int BicLengthShort = 8;
    public const int BicLengthLong = 11;
}

internal static class EpcAmount
{
    public const string Format = "F2";
    public const int MaxDecimalPlaces = 2;

    public const decimal Minimum = 0.01m;
    public const decimal Maximum = 999999999.99m;
}

internal static class EpcCharacterSetRange
{
    public const int Minimum = 1;
    public const int Maximum = 8;
}

internal static class EpcText
{
    // Characters below U+0020 are C0 control characters, including LF and CR. None may
    // appear inside a field value: a line separator would shift every following field.
    public const char ControlCharacterCeiling = ' ';
}
