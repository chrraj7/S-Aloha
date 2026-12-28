namespace Tafarina.Api.Core.Organisation;

/// <summary>
/// ORG-05 : un logo est un PNG ou un WebP, reconnu sur la signature du fichier (jamais sur son nom ni sur le
/// type annoncé), de 512 Ko au plus et de 32 à 2 048 pixels de côté. Le SVG, qui peut porter du script, et tout
/// autre format sont refusés. Les dimensions se lisent dans l'en-tête, sans décoder l'image ni bibliothèque.
/// </summary>
public static class LogoImage
{
    public const int MaxBytes = 512 * 1024;
    public const int MinSide = 32, MaxSide = 2048;

    public record Info(string ContentType, int Width, int Height);

    /// <summary>Le type et les dimensions du logo, ou le motif du refus.</summary>
    public static (Info? Info, string? Error) Read(ReadOnlySpan<byte> b)
    {
        if (b.Length == 0) return (null, "Fichier vide.");
        if (b.Length > MaxBytes) return (null, "Logo trop lourd : 512 Ko au plus.");
        var info = Png(b) ?? WebP(b);
        if (info is null) return (null, "Format non reconnu : un logo est un PNG ou un WebP (le SVG est refusé).");
        if (info.Width < MinSide || info.Height < MinSide || info.Width > MaxSide || info.Height > MaxSide)
            return (null, $"Dimensions refusées ({info.Width} × {info.Height}) : de {MinSide} à {MaxSide} pixels de côté.");
        return (info, null);
    }

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>PNG : signature, puis le bloc IHDR en tête (largeur et hauteur sur 4 octets, gros-boutiste).</summary>
    private static Info? Png(ReadOnlySpan<byte> b)
    {
        if (b.Length < 24 || !b[..8].SequenceEqual(PngSignature) || !b.Slice(12, 4).SequenceEqual("IHDR"u8)) return null;
        var w = (long)b[16] << 24 | (long)b[17] << 16 | (long)b[18] << 8 | b[19];
        var h = (long)b[20] << 24 | (long)b[21] << 16 | (long)b[22] << 8 | b[23];
        return w > int.MaxValue || h > int.MaxValue ? null : new Info("image/png", (int)w, (int)h);
    }

    /// <summary>WebP : conteneur RIFF « WEBP », puis l'un des trois blocs d'image (VP8, VP8L, VP8X).</summary>
    private static Info? WebP(ReadOnlySpan<byte> b)
    {
        if (b.Length < 30 || !b[..4].SequenceEqual("RIFF"u8) || !b.Slice(8, 4).SequenceEqual("WEBP"u8)) return null;
        var chunk = b.Slice(12, 4);
        if (chunk.SequenceEqual("VP8 "u8))
        {
            // Image avec perte : code de départ 9D 01 2A, puis largeur et hauteur sur 14 bits (petit-boutiste).
            if (b[23] != 0x9D || b[24] != 0x01 || b[25] != 0x2A) return null;
            return new Info("image/webp", (b[26] | b[27] << 8) & 0x3FFF, (b[28] | b[29] << 8) & 0x3FFF);
        }
        if (chunk.SequenceEqual("VP8L"u8))
        {
            // Image sans perte : octet 0x2F, puis largeur − 1 et hauteur − 1 sur 14 bits chacune.
            if (b[20] != 0x2F) return null;
            var bits = (uint)(b[21] | b[22] << 8 | b[23] << 16 | b[24] << 24);
            return new Info("image/webp", (int)(bits & 0x3FFF) + 1, (int)(bits >> 14 & 0x3FFF) + 1);
        }
        if (chunk.SequenceEqual("VP8X"u8))
            // Format étendu : largeur − 1 et hauteur − 1 du canevas sur 24 bits (petit-boutiste).
            return new Info("image/webp", (b[24] | b[25] << 8 | b[26] << 16) + 1, (b[27] | b[28] << 8 | b[29] << 16) + 1);
        return null;
    }
}
