namespace SAloha.Api.Core.Organisation;

/// <summary>
/// ORG-05: a logo is a PNG or a WebP, recognised from the file's signature (never from its name or the announced
/// type), 512 KB at most and 32 to 2,048 pixels on a side. SVG, which can carry script, and every other format are
/// refused. The dimensions are read from the header, without decoding the image or a library.
/// </summary>
public static class LogoImage
{
    public const int MaxBytes = 512 * 1024;
    public const int MinSide = 32, MaxSide = 2048;

    public record Info(string ContentType, int Width, int Height);

    /// <summary>The type and dimensions of the logo, or the reason for the refusal.</summary>
    public static (Info? Info, string? Error) Read(ReadOnlySpan<byte> b)
    {
        if (b.Length == 0) return (null, "Empty file.");
        if (b.Length > MaxBytes) return (null, "Logo too heavy: 512 KB at most.");
        var info = Png(b) ?? WebP(b);
        if (info is null) return (null, "Format not recognised: a logo is a PNG or a WebP (SVG is refused).");
        if (info.Width < MinSide || info.Height < MinSide || info.Width > MaxSide || info.Height > MaxSide)
            return (null, $"Dimensions refused ({info.Width} × {info.Height}): from {MinSide} to {MaxSide} pixels per side.");
        return (info, null);
    }

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>PNG: signature, then the IHDR chunk first (width and height on 4 bytes, big-endian).</summary>
    private static Info? Png(ReadOnlySpan<byte> b)
    {
        if (b.Length < 24 || !b[..8].SequenceEqual(PngSignature) || !b.Slice(12, 4).SequenceEqual("IHDR"u8)) return null;
        var w = (long)b[16] << 24 | (long)b[17] << 16 | (long)b[18] << 8 | b[19];
        var h = (long)b[20] << 24 | (long)b[21] << 16 | (long)b[22] << 8 | b[23];
        return w > int.MaxValue || h > int.MaxValue ? null : new Info("image/png", (int)w, (int)h);
    }

    /// <summary>WebP: RIFF "WEBP" container, then one of the three image chunks (VP8, VP8L, VP8X).</summary>
    private static Info? WebP(ReadOnlySpan<byte> b)
    {
        if (b.Length < 30 || !b[..4].SequenceEqual("RIFF"u8) || !b.Slice(8, 4).SequenceEqual("WEBP"u8)) return null;
        var chunk = b.Slice(12, 4);
        if (chunk.SequenceEqual("VP8 "u8))
        {
            // Lossy image: start code 9D 01 2A, then width and height on 14 bits (little-endian).
            if (b[23] != 0x9D || b[24] != 0x01 || b[25] != 0x2A) return null;
            return new Info("image/webp", (b[26] | b[27] << 8) & 0x3FFF, (b[28] | b[29] << 8) & 0x3FFF);
        }
        if (chunk.SequenceEqual("VP8L"u8))
        {
            // Lossless image: byte 0x2F, then width − 1 and height − 1 on 14 bits each.
            if (b[20] != 0x2F) return null;
            var bits = (uint)(b[21] | b[22] << 8 | b[23] << 16 | b[24] << 24);
            return new Info("image/webp", (int)(bits & 0x3FFF) + 1, (int)(bits >> 14 & 0x3FFF) + 1);
        }
        if (chunk.SequenceEqual("VP8X"u8))
            // Extended format: width − 1 and height − 1 of the canvas on 24 bits (little-endian).
            return new Info("image/webp", (b[24] | b[25] << 8 | b[26] << 16) + 1, (b[27] | b[28] << 8 | b[29] << 16) + 1);
        return null;
    }
}
