using static EpcQr.EpcQr;

namespace EpcQr.Tests;

public class ValidationTests
{
    private const int NameMaxLength = 70;
    private const int UnstructuredMaxLength = 140;
    private const int BtoiMaxLength = 70;
    private const int IbanMaxLength = 34;
    private const int BicLengthLong = 11;

    [Fact]
    public void Build_Version001WithoutBic_Throws()
    {
        var payment = new EpcQrPayment
        {
            Version = EpcVersion.Version001,
            Bic = null,
            BeneficiaryName = "Acme GmbH",
            Iban = "DE89370400440532013000",
        };

        Assert.Throws<EpcQrValidationException>(() => Build(payment));
    }

    [Fact]
    public void Build_Version002WithoutBic_Succeeds()
    {
        var payment = new EpcQrPayment
        {
            Version = EpcVersion.Version002,
            Bic = null,
            BeneficiaryName = "Acme GmbH",
            Iban = "DE89370400440532013000",
        };

        Assert.StartsWith("BCD\n002", Build(payment), StringComparison.Ordinal);
    }

    [Fact]
    public void Build_EmptyBeneficiaryName_Throws()
    {
        var payment = new EpcQrPayment
        {
            BeneficiaryName = string.Empty,
            Iban = "DE89370400440532013000",
        };

        Assert.Throws<EpcQrValidationException>(() => Build(payment));
    }

    [Fact]
    public void Build_NameTooLong_Throws()
    {
        var payment = new EpcQrPayment
        {
            BeneficiaryName = new string('N', NameMaxLength + 1),
            Iban = "DE89370400440532013000",
        };

        Assert.Throws<EpcQrValidationException>(() => Build(payment));
    }

    [Fact]
    public void Build_EmptyIban_Throws()
    {
        var payment = new EpcQrPayment
        {
            BeneficiaryName = "Acme GmbH",
            Iban = string.Empty,
        };

        Assert.Throws<EpcQrValidationException>(() => Build(payment));
    }

    [Fact]
    public void Build_StructuredAndUnstructuredBothSet_Throws()
    {
        var payment = new EpcQrPayment
        {
            BeneficiaryName = "Acme GmbH",
            Iban = "DE89370400440532013000",
            StructuredRemittance = "RF18539007547034",
            UnstructuredRemittance = "Invoice 123",
        };

        Assert.Throws<EpcQrValidationException>(() => Build(payment));
    }

    [Fact]
    public void Build_BadBicLength_Throws()
    {
        // 8 or 11 characters are valid; 9 is not.
        var payment = new EpcQrPayment
        {
            Version = EpcVersion.Version002,
            Bic = "NINECHARS",
            BeneficiaryName = "Acme GmbH",
            Iban = "DE89370400440532013000",
        };

        Assert.Throws<EpcQrValidationException>(() => Build(payment));
    }

    [Fact]
    public void Build_PayloadExceeds331Bytes_Throws()
    {
        var payment = new EpcQrPayment
        {
            Version = EpcVersion.Version002,
            Bic = new string('B', BicLengthLong),
            BeneficiaryName = new string('N', NameMaxLength),
            Iban = "DE" + new string('0', IbanMaxLength - 2),
            Amount = 999999999.99m,
            PurposeCode = "GDDS",
            UnstructuredRemittance = new string('U', UnstructuredMaxLength),
            BeneficiaryToOriginatorInfo = new string('T', BtoiMaxLength),
        };

        var ex = Assert.Throws<EpcQrValidationException>(() => Build(payment));
        Assert.Contains("331", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GetByteLength_MatchesUtf8ByteCount()
    {
        var payment = new EpcQrPayment
        {
            BeneficiaryName = "Acme GmbH",
            Iban = "DE89370400440532013000",
        };

        string payload = Build(payment);

        Assert.Equal(System.Text.Encoding.UTF8.GetByteCount(payload), GetByteLength(payload));
        Assert.True(GetByteLength(payload) <= MaxByteLength);
    }
}
