namespace Plataforma.Pix.Tests;

public class ImageSignatureValidatorTests
{
    // Assinaturas: JPEG FF D8 FF; PNG 89 50 4E 47 0D 0A 1A 0A; WebP "RIFF"<tamanho>"WEBP".
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Webp =
        [(byte)'R', (byte)'I', (byte)'F', (byte)'F', 0x24, 0x00, 0x00, 0x00, (byte)'W', (byte)'E', (byte)'B', (byte)'P'];

    [Theory]
    [InlineData("image/jpeg")]
    [InlineData("IMAGE/JPEG")]
    public void Jpeg_WithJpegMime_Matches(string mime)
        => Assert.True(ImageSignatureValidator.MatchesDeclaredType(Jpeg, mime));

    [Fact]
    public void Png_WithPngMime_Matches()
        => Assert.True(ImageSignatureValidator.MatchesDeclaredType(Png, "image/png"));

    [Fact]
    public void Webp_WithWebpMime_Matches()
        => Assert.True(ImageSignatureValidator.MatchesDeclaredType(Webp, "image/webp"));

    [Fact]
    public void FakePng_TextContent_IsRejected()
    {
        var fake = "isto nao e uma imagem png"u8.ToArray();
        Assert.False(ImageSignatureValidator.MatchesDeclaredType(fake, "image/png"));
    }

    [Fact]
    public void Png_DeclaredAsJpeg_IsRejected()
        => Assert.False(ImageSignatureValidator.MatchesDeclaredType(Png, "image/jpeg"));

    [Fact]
    public void Webp_WithRiffButNotWebpTag_IsRejected()
    {
        byte[] wave = [(byte)'R', (byte)'I', (byte)'F', (byte)'F', 0, 0, 0, 0, (byte)'W', (byte)'A', (byte)'V', (byte)'E'];
        Assert.False(ImageSignatureValidator.MatchesDeclaredType(wave, "image/webp"));
    }

    [Fact]
    public void Webp_ShorterThan12Bytes_IsRejected()
        => Assert.False(ImageSignatureValidator.MatchesDeclaredType(Webp.AsSpan(0, 8), "image/webp"));

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public void ShorterThan4Bytes_IsRejected(int length)
        => Assert.False(ImageSignatureValidator.MatchesDeclaredType(Jpeg.AsSpan(0, length), "image/jpeg"));

    [Theory]
    [InlineData("image/gif")]
    [InlineData("")]
    [InlineData("application/pdf")]
    public void UnsupportedMime_IsRejected(string mime)
        => Assert.False(ImageSignatureValidator.MatchesDeclaredType(Jpeg, mime));

    [Fact]
    public void NullMime_IsRejected()
        => Assert.False(ImageSignatureValidator.MatchesDeclaredType(Jpeg, null));
}
