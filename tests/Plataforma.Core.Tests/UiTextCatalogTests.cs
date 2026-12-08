namespace Plataforma.Core.Tests;

public class UiTextCatalogTests
{
    private static readonly string[] PtAndEn = ["pt-BR", "en-US"];

    [Fact]
    public void Build_MergesTextsFromNProviders()
    {
        var third = new FakeUiTextProvider().Add("pt-BR", "Third.Key", "Terceiro").Add("en-US", "Third.Key", "Third");

        var catalog = UiTextCatalog.Build([new BasicTexts(), new AdminTexts(), third], TestHost.AllLanguages);

        Assert.True(catalog.TryGetText("pt-BR", "Nav.Home", out var home));
        Assert.Equal("Inicio", home);
        Assert.True(catalog.TryGetText("pt-BR", "Admin.Nav.Users", out var users));
        Assert.Equal("Usuarios", users);
        Assert.True(catalog.TryGetText("en-US", "Third.Key", out var thirdEn));
        Assert.Equal("Third", thirdEn);
    }

    [Fact]
    public void Build_KeyLookupIgnoresCase()
    {
        var catalog = UiTextCatalog.Build([new BasicTexts()], TestHost.AllLanguages);

        Assert.True(catalog.TryGetText("PT-br", "nav.HOME", out var text));
        Assert.Equal("Inicio", text);
    }

    [Fact]
    public void Build_DuplicateKeyAcrossProviders_Throws()
    {
        var ex = Assert.Throws<UiTextCatalogException>(() =>
            UiTextCatalog.Build([new BasicTexts(), new ConflictingTexts()], TestHost.AllLanguages));

        var error = Assert.Single(ex.Errors);
        Assert.Contains("common.loading", error, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(nameof(BasicTexts), error, StringComparison.Ordinal);
        Assert.Contains(nameof(ConflictingTexts), error, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_DuplicateKeyInsideOneProviderDifferingOnlyInCase_Throws()
    {
        var provider = new FakeUiTextProvider().Add("pt-BR", "A.Key", "um").Add("pt-BR", "a.key", "dois");

        Assert.Throws<UiTextCatalogException>(() => UiTextCatalog.Build([provider], PtAndEn));
    }

    [Fact]
    public void Build_DuplicateOnlyInDisabledLanguage_IsIgnored()
    {
        var first = new FakeUiTextProvider().Add("pt-BR", "A.Key", "um").Add("es-ES", "A.Key", "uno");
        var second = new FakeUiTextProvider().Add("pt-BR", "B.Key", "dois").Add("es-ES", "A.Key", "otro");

        var catalog = UiTextCatalog.Build([first, second], PtAndEn);

        Assert.False(catalog.TryGetText("es-ES", "A.Key", out _));
    }

    [Fact]
    public void Build_ProviderWithoutPtBr_Throws()
    {
        var provider = new FakeUiTextProvider().Add("en-US", "Only.English", "English");

        var ex = Assert.Throws<UiTextCatalogException>(() => UiTextCatalog.Build([provider], PtAndEn));

        Assert.Contains("pt-BR", Assert.Single(ex.Errors), StringComparison.Ordinal);
    }

    [Fact]
    public void Build_OrphanKeyInEnabledLanguage_Throws()
    {
        // A chave existe em en-US e não existe em pt-BR no mesmo provedor.
        var provider = new FakeUiTextProvider().Add("pt-BR", "A.Key", "um").Add("en-US", "Orphan.Key", "orphan");

        var ex = Assert.Throws<UiTextCatalogException>(() => UiTextCatalog.Build([provider], PtAndEn));

        Assert.Contains("Orphan.Key", Assert.Single(ex.Errors), StringComparison.Ordinal);
    }

    [Fact]
    public void Build_OrphanKeyInDisabledLanguage_IsIgnored()
    {
        var provider = new FakeUiTextProvider().Add("pt-BR", "A.Key", "um").Add("es-ES", "Orphan.Key", "huerfana");

        var catalog = UiTextCatalog.Build([provider], PtAndEn);

        Assert.False(catalog.TryGetText("es-ES", "Orphan.Key", out _));
    }

    [Fact]
    public void Build_MissingTranslation_IsNotAnError()
    {
        // "Only.Portuguese" não existe em en-US: quem reprova isso é o guardião de paridade (Task 7).
        var catalog = UiTextCatalog.Build([new BasicTexts()], TestHost.AllLanguages);

        Assert.True(catalog.TryGetText("pt-BR", "Only.Portuguese", out _));
        Assert.False(catalog.TryGetText("en-US", "Only.Portuguese", out _));
    }

    [Fact]
    public void Build_BlankKey_Throws()
    {
        var provider = new FakeUiTextProvider().Add("pt-BR", "  ", "texto");

        Assert.Throws<UiTextCatalogException>(() => UiTextCatalog.Build([provider], PtAndEn));
    }

    [Fact]
    public void Build_ReportsEveryProblemInOneException()
    {
        var noPtBr = new FakeUiTextProvider().Add("en-US", "X.Key", "x");

        var ex = Assert.Throws<UiTextCatalogException>(() =>
            UiTextCatalog.Build([new BasicTexts(), new ConflictingTexts(), noPtBr], TestHost.AllLanguages));

        Assert.Equal(2, ex.Errors.Count);
        Assert.Contains("common.loading", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("pt-BR", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_WithoutProviders_ProducesEmptyCatalog()
    {
        var catalog = UiTextCatalog.Build([], PtAndEn);

        Assert.Empty(catalog.GetKeys("pt-BR"));
        Assert.Equal(0, catalog.Statistics["pt-BR"]);
    }

    [Fact]
    public void Statistics_CountsKeysPerEnabledLanguage()
    {
        var catalog = UiTextCatalog.Build([new BasicTexts(), new AdminTexts()], TestHost.AllLanguages);

        Assert.Equal(8, catalog.Statistics["pt-BR"]);
        Assert.Equal(7, catalog.Statistics["en-US"]);
        Assert.Equal(3, catalog.Statistics["es-ES"]);
    }

    [Fact]
    public void GetKeys_UnknownLanguage_ReturnsEmpty()
    {
        var catalog = UiTextCatalog.Build([new BasicTexts()], TestHost.AllLanguages);

        Assert.Empty(catalog.GetKeys("unknown-XX"));
    }
}
