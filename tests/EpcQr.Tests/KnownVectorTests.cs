using static EpcQr.EpcQr;

namespace EpcQr.Tests;

public class KnownVectorTests
{
    // The canonical EPC069-12 example (Belgian Red Cross donation): version 002,
    // ISO 8859-1 character set, no BIC, EUR 1.00, unstructured remittance.
    private const string RedCrossGiroCode =
        "BCD\n" +
        "002\n" +
        "2\n" +
        "SCT\n" +
        "BPOTBEB1\n" +
        "Red Cross of Belgium\n" +
        "BE72000000001616\n" +
        "EUR1.00\n" +
        "\n" +
        "\n" +
        "Urgency fund";

    [Fact]
    public void Parse_KnownGiroCode_RecoversFields()
    {
        EpcQrPayment parsed = Parse(RedCrossGiroCode);

        Assert.Equal(EpcVersion.Version002, parsed.Version);
        Assert.Equal(EpcCharacterSet.Iso8859_1, parsed.CharacterSet);
        Assert.Equal("BPOTBEB1", parsed.Bic);
        Assert.Equal("Red Cross of Belgium", parsed.BeneficiaryName);
        Assert.Equal("BE72000000001616", parsed.Iban);
        Assert.Equal(1.00m, parsed.Amount);
        Assert.Null(parsed.PurposeCode);
        Assert.Null(parsed.StructuredRemittance);
        Assert.Equal("Urgency fund", parsed.UnstructuredRemittance);
    }

    [Fact]
    public void Parse_KnownGiroCode_StaysWithinByteLimit()
    {
        Assert.True(GetByteLength(RedCrossGiroCode) <= MaxByteLength);
    }
}
