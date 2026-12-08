namespace Plataforma.Core.Tests;

/// <summary>Portado do Confirmai (C38 F5): o returnUrl nunca pode virar open redirect.</summary>
public class LocalUrlsTests
{
    [Theory]
    [InlineData("/grupo/entrar?id=3", true)]
    [InlineData("/c/casal/presente/2", true)]
    [InlineData("~/meu-casamento", true)]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("https://evil.com/x", false)]
    [InlineData("http://evil.com", false)]
    [InlineData("//evil.com/x", false)]
    [InlineData("/\\evil.com", false)]
    [InlineData("futsal/create", false)]
    [InlineData("javascript:alert(1)", false)]
    public void IsLocal_OnlyRelativePaths(string? url, bool expected)
        => Assert.Equal(expected, LocalUrls.IsLocal(url));
}
