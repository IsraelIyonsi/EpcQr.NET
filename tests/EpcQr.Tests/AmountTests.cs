using static EpcQr.EpcQr;

namespace EpcQr.Tests;

public class AmountTests
{
    private const int AmountLineIndex = 7;

    private static string AmountLine(decimal amount)
    {
        var payment = new EpcQrPayment
        {
            BeneficiaryName = "Acme GmbH",
            Iban = "DE89370400440532013000",
            Amount = amount,
        };

        return Build(payment).Split('\n')[AmountLineIndex];
    }

    [Theory]
    [InlineData(0.01, "EUR0.01")]
    [InlineData(12.30, "EUR12.30")]
    [InlineData(1000, "EUR1000.00")]
    [InlineData(999999999.99, "EUR999999999.99")]
    public void Build_FormatsAmountWithEuroPrefixAndTwoDecimals(double amount, string expected)
    {
        Assert.Equal(expected, AmountLine((decimal)amount));
    }

    [Fact]
    public void Build_WholeAmount_GetsTwoDecimalPlaces()
    {
        Assert.Equal("EUR1000.00", AmountLine(1000m));
    }

    [Fact]
    public void Build_TooManyDecimalPlaces_Throws()
    {
        var payment = new EpcQrPayment
        {
            BeneficiaryName = "Acme GmbH",
            Iban = "DE89370400440532013000",
            Amount = 1000.005m,
        };

        Assert.Throws<EpcQrValidationException>(() => Build(payment));
    }

    [Fact]
    public void Build_ZeroAmount_Throws()
    {
        var payment = new EpcQrPayment
        {
            BeneficiaryName = "Acme GmbH",
            Iban = "DE89370400440532013000",
            Amount = 0m,
        };

        Assert.Throws<EpcQrValidationException>(() => Build(payment));
    }

    [Fact]
    public void Build_AmountAboveMaximum_Throws()
    {
        var payment = new EpcQrPayment
        {
            BeneficiaryName = "Acme GmbH",
            Iban = "DE89370400440532013000",
            Amount = 1000000000.00m,
        };

        Assert.Throws<EpcQrValidationException>(() => Build(payment));
    }
}
