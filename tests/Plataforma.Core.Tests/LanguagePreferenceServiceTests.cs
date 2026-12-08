namespace Plataforma.Core.Tests;

public class LanguagePreferenceServiceTests
{
    // ---- Portados do Confirmai ------------------------------------------------------------------------------

    [Fact]
    public void SetLanguage_UsesDefault_WhenInputIsNullOrWhitespace()
    {
        var service = TestHost.NewLanguage("en-US");

        service.SetLanguage("   ");

        Assert.Equal(LanguagePreferenceService.DefaultLanguage, service.SelectedLanguage);
    }

    [Fact]
    public void SetLanguage_UsesDefault_WhenLanguageIsUnsupported()
    {
        var service = TestHost.NewLanguage();

        service.SetLanguage("fr-FR");

        Assert.Equal(LanguagePreferenceService.DefaultLanguage, service.SelectedLanguage);
    }

    [Fact]
    public void SetLanguage_TrimsAndAppliesSupportedLanguage()
    {
        var service = TestHost.NewLanguage();

        service.SetLanguage("  es-ES  ");

        Assert.Equal("es-ES", service.SelectedLanguage);
    }

    [Theory]
    [InlineData("en-us", "en-US")]
    [InlineData("EN-US", "en-US")]
    [InlineData("ES-es", "es-ES")]
    [InlineData("pt-br", "pt-BR")]
    public void SetLanguage_NormalizesCasingToCanonicalCode(string input, string expected)
    {
        var service = TestHost.NewLanguage();

        service.SetLanguage(input);

        Assert.Equal(expected, service.SelectedLanguage);
    }

    [Fact]
    public void SetLanguage_RaisesChangedOnlyWhenLanguageActuallyChanges()
    {
        var service = TestHost.NewLanguage();
        var changedCount = 0;
        service.Changed += () => changedCount++;

        service.SetLanguage("en-US");
        service.SetLanguage("EN-us");

        Assert.Equal(1, changedCount);
    }

    // ---- Novos: idiomas ligados pela configuração -------------------------------------------------------------

    [Fact]
    public void SetLanguage_DisabledLanguage_FallsBackToPtBr_WithoutThrowing()
    {
        var service = new LanguagePreferenceService(["pt-BR", "en-US"]);
        service.SetLanguage("en-US");

        service.SetLanguage("es-ES");

        Assert.Equal("pt-BR", service.SelectedLanguage);
    }

    [Fact]
    public void SetLanguage_OnlyPtBrEnabled_RejectsEveryOtherLanguage()
    {
        var service = new LanguagePreferenceService(["pt-BR"]);

        service.SetLanguage("en-US");

        Assert.Equal("pt-BR", service.SelectedLanguage);
    }

    [Fact]
    public void SupportedLanguages_ListsOnlyEnabledLanguages_WithNativeNameLabels()
    {
        var service = new LanguagePreferenceService(["pt-BR", "en-US"]);

        Assert.Equal(["pt-BR", "en-US"], service.SupportedLanguages.Select(l => l.Code));
        Assert.All(service.SupportedLanguages, l => Assert.False(string.IsNullOrWhiteSpace(l.Label)));
        Assert.Equal(char.ToUpperInvariant(service.SupportedLanguages[0].Label[0]), service.SupportedLanguages[0].Label[0]);
        Assert.Contains("English", service.SupportedLanguages[1].Label, StringComparison.Ordinal);
    }

    [Fact]
    public void Constructor_WithoutPtBr_Throws()
        => Assert.Throws<ArgumentException>(() => new LanguagePreferenceService(["en-US"]));

    [Fact]
    public void Constructor_NormalizesCodesAndIgnoresDuplicates()
    {
        var service = new LanguagePreferenceService(["pt-br", "EN-us", "en-US"]);

        Assert.Equal(["pt-BR", "en-US"], service.SupportedLanguages.Select(l => l.Code));
    }
}
