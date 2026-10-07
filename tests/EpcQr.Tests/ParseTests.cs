using static EpcQr.EpcQr;

namespace EpcQr.Tests;

public class ParseTests
{
    private static string[] ValidLines() =>
    [
        "BCD",
        "002",
        "1",
        "SCT",
        string.Empty,
        "Acme GmbH",
        "DE89370400440532013000",
        "EUR12.30",
    ];

    private static string Join(string[] lines) => string.Join('\n', lines);

    [Fact]
    public void Parse_WrongServiceTag_Throws()
    {
        string[] lines = ValidLines();
        lines[0] = "XXX";

        Assert.Throws<EpcQrParseException>(() => Parse(Join(lines)));
    }

    [Fact]
    public void Parse_WrongIdentification_Throws()
    {
        string[] lines = ValidLines();
        lines[3] = "XXX";

        Assert.Throws<EpcQrParseException>(() => Parse(Join(lines)));
    }

    [Fact]
    public void Parse_BadVersion_Throws()
    {
        string[] lines = ValidLines();
        lines[1] = "009";

        Assert.Throws<EpcQrParseException>(() => Parse(Join(lines)));
    }

    [Fact]
    public void Parse_BadCharacterSet_Throws()
    {
        string[] lines = ValidLines();
        lines[2] = "9";

        Assert.Throws<EpcQrParseException>(() => Parse(Join(lines)));
    }

    [Fact]
    public void Parse_NonEuroAmount_Throws()
    {
        string[] lines = ValidLines();
        lines[7] = "USD12.30";

        Assert.Throws<EpcQrParseException>(() => Parse(Join(lines)));
    }

    [Fact]
    public void Parse_NonNumericAmount_Throws()
    {
        string[] lines = ValidLines();
        lines[7] = "EURabc";

        Assert.Throws<EpcQrParseException>(() => Parse(Join(lines)));
    }

    [Fact]
    public void Parse_TooManyLines_Throws()
    {
        string[] lines =
        [
            "BCD", "002", "1", "SCT", string.Empty, "Acme GmbH",
            "DE89370400440532013000", "EUR12.30", "GDDS", string.Empty,
            "Invoice 123", "Info", "Overflow line",
        ];

        Assert.Throws<EpcQrParseException>(() => Parse(Join(lines)));
    }

    [Fact]
    public void Parse_TooFewLines_Throws()
    {
        string[] lines = ["BCD", "002", "1", "SCT", string.Empty, "Acme GmbH"];

        Assert.Throws<EpcQrParseException>(() => Parse(Join(lines)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("not an epc payload at all")]
    [InlineData("BCD")]
    public void TryParse_Garbage_ReturnsFalse(string? payload)
    {
        Assert.False(TryParse(payload!, out EpcQrPayment? parsed));
        Assert.Null(parsed);
    }

    [Fact]
    public void Parse_ToleratesCarriageReturns()
    {
        string payload = string.Join("\r\n", ValidLines());

        EpcQrPayment parsed = Parse(payload);

        Assert.Equal("Acme GmbH", parsed.BeneficiaryName);
        Assert.Equal(12.30m, parsed.Amount);
    }

    [Theory]
    [InlineData("EUR0.00")]           // below the 0.01 minimum
    [InlineData("EUR1.005")]          // more than two decimal places
    [InlineData("EUR1000000000.00")]  // above the maximum
    public void Parse_AmountBuildWouldReject_Throws(string amountLine)
    {
        string[] lines = ValidLines();
        lines[7] = amountLine;

        Assert.Throws<EpcQrParseException>(() => Parse(Join(lines)));
    }

    [Fact]
    public void Parse_BlankMandatoryIban_Throws()
    {
        string[] lines = ValidLines();
        lines[6] = string.Empty;

        Assert.Throws<EpcQrParseException>(() => Parse(Join(lines)));
    }

    [Fact]
    public void Parse_OverLengthName_Throws()
    {
        string[] lines = ValidLines();
        lines[5] = new string('N', 100);

        Assert.Throws<EpcQrParseException>(() => Parse(Join(lines)));
    }

    [Fact]
    public void Parse_BothRemittancesSet_Throws()
    {
        string[] lines =
        [
            "BCD", "002", "1", "SCT", string.Empty, "Acme GmbH",
            "DE89370400440532013000", "EUR12.30", string.Empty,
            "RF18539007547034", "Invoice 123",
        ];

        Assert.Throws<EpcQrParseException>(() => Parse(Join(lines)));
    }

    [Fact]
    public void Parse_PayloadOver331Bytes_Throws()
    {
        // Every field is within its own limit, but the whole payload exceeds 331 bytes,
        // exactly as Build would reject.
        string[] lines =
        [
            "BCD", "002", "1", "SCT",
            new string('B', 11),
            new string('N', 70),
            "DE" + new string('0', 32),
            "EUR999999999.99",
            "GDDS",
            string.Empty,
            new string('U', 140),
            new string('T', 70),
        ];

        var ex = Assert.Throws<EpcQrParseException>(() => Parse(Join(lines)));
        Assert.Contains("331", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Parse_FullPayloadWithTrailingNewline_Parses()
    {
        string[] lines =
        [
            "BCD", "002", "1", "SCT", string.Empty, "Acme GmbH",
            "DE89370400440532013000", "EUR12.30", "GDDS", string.Empty,
            "Invoice 123", "Thanks",
        ];
        string payload = Join(lines) + "\n";

        EpcQrPayment parsed = Parse(payload);

        Assert.Equal("Thanks", parsed.BeneficiaryToOriginatorInfo);
        Assert.Equal("Invoice 123", parsed.UnstructuredRemittance);
        Assert.Equal(12.30m, parsed.Amount);
    }
}
