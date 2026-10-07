namespace EpcQr;

/// <summary>
/// The EPC069-12 character set code (field 3), a digit from 1 to 8 that declares how the
/// text fields are encoded. The numeric value is written verbatim into the payload.
/// </summary>
public enum EpcCharacterSet
{
    /// <summary>UTF-8 (code 1), the recommended default.</summary>
    Utf8 = 1,

    /// <summary>ISO 8859-1 / Latin-1 (code 2).</summary>
    Iso8859_1 = 2,

    /// <summary>ISO 8859-2 / Latin-2 (code 3).</summary>
    Iso8859_2 = 3,

    /// <summary>ISO 8859-4 / Latin-4 (code 4).</summary>
    Iso8859_4 = 4,

    /// <summary>ISO 8859-5 / Latin/Cyrillic (code 5).</summary>
    Iso8859_5 = 5,

    /// <summary>ISO 8859-7 / Latin/Greek (code 6).</summary>
    Iso8859_7 = 6,

    /// <summary>ISO 8859-10 / Latin-6 (code 7).</summary>
    Iso8859_10 = 7,

    /// <summary>ISO 8859-15 / Latin-9 (code 8).</summary>
    Iso8859_15 = 8,
}
