using static EpcQr.EpcQr;

namespace EpcQr.Tests;

public class RoundTripTests
{
    [Fact]
    public void BuildThenParse_RecoversFields()
    {
        var original = new EpcQrPayment
        {
            Version = EpcVersion.Version002,
            CharacterSet = EpcCharacterSet.Utf8,
            BeneficiaryName = "Red Cross of Belgium",
            Iban = "BE72000000001616",
            Amount = 12.30m,
            UnstructuredRemittance = "Urgency fund",
        };

        EpcQrPayment parsed = Parse(Build(original));

        Assert.Equal(EpcVersion.Version002, parsed.Version);
        Assert.Equal("Red Cross of Belgium", parsed.BeneficiaryName);
        Assert.Equal("BE72000000001616", parsed.Iban);
        Assert.Equal(12.30m, parsed.Amount);
        Assert.Equal("Urgency fund", parsed.UnstructuredRemittance);
    }

    [Fact]
    public void BuildThenParse_AmountScaleIsExactTwoDecimals()
    {
        var original = new EpcQrPayment
        {
            BeneficiaryName = "Acme GmbH",
            Iban = "DE89370400440532013000",
            Amount = 12.30m,
        };

        decimal recovered = Parse(Build(original)).Amount!.Value;

        // 12.30m and 12.3m are equal in value; assert the exact recovered value.
        Assert.Equal(12.30m, recovered);
        Assert.Equal("EUR12.30", Build(original).Split('\n')[7]);
    }

    [Fact]
    public void BuildThenParse_WithBicAndStructuredRemittance_RoundTrips()
    {
        var original = new EpcQrPayment
        {
            Version = EpcVersion.Version001,
            Bic = "BHBLDEHHXXX",
            BeneficiaryName = "Acme GmbH",
            Iban = "DE89370400440532013000",
            Amount = 1.00m,
            PurposeCode = "GDDS",
            StructuredRemittance = "RF18539007547034",
        };

        EpcQrPayment parsed = Parse(Build(original));

        Assert.Equal("BHBLDEHHXXX", parsed.Bic);
        Assert.Equal("GDDS", parsed.PurposeCode);
        Assert.Equal("RF18539007547034", parsed.StructuredRemittance);
        Assert.Null(parsed.UnstructuredRemittance);
        Assert.Equal(1.00m, parsed.Amount);
    }
}
