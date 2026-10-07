using static EpcQr.EpcQr;

namespace EpcQr.Tests;

public class BuildTests
{
    private const char Lf = '\n';

    [Fact]
    public void Build_V002Payment_EmitsExactLineOrder()
    {
        var payment = new EpcQrPayment
        {
            Version = EpcVersion.Version002,
            CharacterSet = EpcCharacterSet.Utf8,
            BeneficiaryName = "Test Beneficiary",
            Iban = "DE89370400440532013000",
            Amount = 12.30m,
            UnstructuredRemittance = "Invoice 123",
        };

        string[] lines = Build(payment).Split(Lf);

        Assert.Equal("BCD", lines[0]);
        Assert.Equal("002", lines[1]);
        Assert.Equal("1", lines[2]);
        Assert.Equal("SCT", lines[3]);
        Assert.Equal(string.Empty, lines[4]);
        Assert.Equal("Test Beneficiary", lines[5]);
        Assert.Equal("DE89370400440532013000", lines[6]);
        Assert.Equal("EUR12.30", lines[7]);
        Assert.Equal(string.Empty, lines[8]);
        Assert.Equal(string.Empty, lines[9]);
        Assert.Equal("Invoice 123", lines[10]);
        Assert.Equal(11, lines.Length);
    }

    [Fact]
    public void Build_NoOptionalTail_OmitsTrailingEmptyLines()
    {
        var payment = new EpcQrPayment
        {
            Version = EpcVersion.Version001,
            Bic = "BHBLDEHHXXX",
            BeneficiaryName = "Acme GmbH",
            Iban = "DE89370400440532013000",
        };

        string[] lines = Build(payment).Split(Lf);

        // Mandatory block only: service tag through IBAN, nothing trailing.
        Assert.Equal(7, lines.Length);
        Assert.Equal("BHBLDEHHXXX", lines[4]);
        Assert.Equal("DE89370400440532013000", lines[6]);
    }

    [Fact]
    public void Build_NullAmount_LeavesBlankAmountLine()
    {
        var payment = new EpcQrPayment
        {
            BeneficiaryName = "Acme GmbH",
            Iban = "DE89370400440532013000",
            Amount = null,
            UnstructuredRemittance = "Keep the amount line present",
        };

        string payload = Build(payment);
        string[] lines = payload.Split(Lf);

        Assert.Equal(string.Empty, lines[7]);
        Assert.DoesNotContain("EUR", payload, StringComparison.Ordinal);
    }
}
