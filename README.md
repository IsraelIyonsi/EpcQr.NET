# EpcQr.Net

Correct, zero-dependency builder and parser for the **EPC069-12 "Scan2Pay" QR payload**, known as the **GiroCode** or **EPC QR**, which encodes a SEPA Credit Transfer across the Eurozone. Pure string handling, deterministic, offline, Native AOT clean, no runtime dependencies.

EpcQr.Net is the European SEPA twin of [MerchantQr.Net](https://github.com/IsraelIyonsi/MerchantQr.NET): where MerchantQr.Net speaks the EMVCo TLV dialect behind Pix, SGQR and other national merchant-QR schemes, EpcQr.Net speaks the line-separated EPC069-12 format used by banks and billers across Germany, Austria, Belgium, the Netherlands, Finland and the wider euro area.

## What is a GiroCode?

The European Payments Council guideline **EPC069-12, "Quick Response Code: Guidelines to Enable the Scan2Pay Service"**, defines a compact text payload that carries all the data needed to pre-fill a SEPA Credit Transfer: the beneficiary name, their IBAN, an optional BIC, an optional amount in euro, and remittance information. A banking app scans the QR code, reads the payload, and presents a ready-to-confirm transfer. It is widely printed on invoices, donation appeals and utility bills.

This library produces and consumes the **text payload** only. To draw an actual QR image, pair it with [BarcodeSvg.Net](https://github.com/IsraelIyonsi) or any QR renderer.

## Install

```
dotnet add package EpcQr.Net
```

## Quick start

### Build a payload

```csharp
using EpcQr;

string payload = EpcQr.Build(new EpcQrPayment
{
    Version = EpcVersion.Version002,          // BIC optional in 002
    BeneficiaryName = "Red Cross of Belgium",
    Iban = "BE72000000001616",
    Amount = 12.30m,                           // formatted as EUR12.30
    UnstructuredRemittance = "Urgency fund",
});

// Hand `payload` to any QR renderer to draw the image.
```

### Parse a payload

```csharp
using EpcQr;

EpcQrPayment payment = EpcQr.Parse(scannedText);

Console.WriteLine(payment.BeneficiaryName);   // Red Cross of Belgium
Console.WriteLine(payment.Iban);              // BE72000000001616
Console.WriteLine(payment.Amount);            // 12.30

// Non-throwing variant:
if (EpcQr.TryParse(scannedText, out EpcQrPayment? parsed))
{
    // use parsed
}
```

## The format (EPC069-12)

The payload is a **line-separated** (LF, `\n`) text block with fields in a **strict fixed order**. Trailing empty optional lines may be omitted, and the whole payload must stay within **331 bytes** (measured as UTF-8).

| Line | Field | Rule |
|------|-------|------|
| 1 | Service Tag | Constant `BCD` |
| 2 | Version | `001` or `002` |
| 3 | Character set | Digit 1 to 8 (1 = UTF-8) |
| 4 | Identification | Constant `SCT` (SEPA Credit Transfer) |
| 5 | BIC | 8 or 11 chars. **Mandatory in 001**, optional in 002 |
| 6 | Beneficiary name | Mandatory, max 70 |
| 7 | IBAN | Mandatory, max 34 |
| 8 | Amount | `EUR` + value, dot decimal, 2 dp, 0.01 to 999999999.99. Optional |
| 9 | Purpose code | Optional, max 4 (AT-44) |
| 10 | Structured remittance | ISO 11649 Creditor Reference, optional, max 35 |
| 11 | Unstructured remittance | Optional, max 140 |
| 12 | Beneficiary to originator info | Optional, max 70 |

**Rules enforced by `Build`:**

- Service tag is always `BCD`; identification is always `SCT`.
- The BIC is mandatory for version `001` and must be 8 or 11 characters when present.
- The beneficiary name is mandatory and at most 70 characters; the IBAN is mandatory.
- The amount, when present, is between 0.01 and 999999999.99 with at most two decimal places, and is written as `EUR` followed by the invariant-culture `F2` value (for example `12.3` becomes `EUR12.30`, `1000` becomes `EUR1000.00`).
- Lines 10 and 11 are **mutually exclusive**: set either the structured or the unstructured remittance, never both.
- The complete payload is at most 331 bytes.

`Build` throws `EpcQrValidationException` on any violation. `Parse` throws `EpcQrParseException` on a malformed payload (wrong service tag or identification, unknown version or character set, a non-`EUR` or non-numeric amount, or the wrong number of lines). `TryParse` returns `false` instead of throwing.

## Versions 001 and 002

- **Version 001** requires the beneficiary BIC. Use it when you need maximum compatibility with older apps.
- **Version 002** makes the BIC optional, since the beneficiary bank can be derived from the IBAN. This is the modern default and is what `EpcQrPayment` uses unless you set `Version` explicitly.

## Character sets

`EpcCharacterSet` maps the code written on line 3: `Utf8` (1, the default), `Iso8859_1` (2), `Iso8859_2` (3), `Iso8859_4` (4), `Iso8859_5` (5), `Iso8859_7` (6), `Iso8859_10` (7) and `Iso8859_15` (8). The payload byte limit is always measured as UTF-8.

## Design

- Zero runtime dependencies, deterministic, offline, Native AOT compatible.
- `decimal` for money, formatted with `F2` under `InvariantCulture`; culture-independent throughout.
- Strict EPC069-12 line order and field limits enforced on build.

## License

MIT. Copyright (c) 2026 Israel Iyonsi.
