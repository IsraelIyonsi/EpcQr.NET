using static EpcQr.EpcQr;

namespace EpcQr.Tests;

public class InjectionTests
{
    private static EpcQrPayment Base() => new()
    {
        Version = EpcVersion.Version002,
        BeneficiaryName = "Acme GmbH",
        Iban = "DE89370400440532013000",
    };

    [Fact]
    public void Build_NewlineInIban_ReproducesAndRejectsAmountInjection()
    {
        // The adversarial repro: a newline inside the IBAN would push "EUR9.99" onto the
        // amount line, fabricating an amount the caller set to null.
        var payment = Base() with { Iban = "DE89\nEUR9.99", Amount = null };

        var ex = Assert.Throws<EpcQrValidationException>(() => Build(payment));
        Assert.Contains(nameof(payment.Iban), ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r")]
    public void Build_SeparatorInBeneficiaryName_Throws(string separator)
    {
        var payment = Base() with { BeneficiaryName = "Acme" + separator + "DE00INJECTEDIBAN" };

        Assert.Throws<EpcQrValidationException>(() => Build(payment));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r")]
    public void Build_SeparatorInIban_Throws(string separator)
    {
        var payment = Base() with { Iban = "DE89" + separator + "370400440532013000" };

        Assert.Throws<EpcQrValidationException>(() => Build(payment));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r")]
    public void Build_SeparatorInUnstructuredRemittance_Throws(string separator)
    {
        var payment = Base() with { UnstructuredRemittance = "Invoice" + separator + "extra" };

        Assert.Throws<EpcQrValidationException>(() => Build(payment));
    }

    [Fact]
    public void Build_ControlCharacterInBic_Throws()
    {
        var payment = Base() with { Bic = "BHBLDE\tH" };

        Assert.Throws<EpcQrValidationException>(() => Build(payment));
    }
}
