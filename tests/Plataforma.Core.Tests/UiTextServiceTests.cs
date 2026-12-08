namespace Plataforma.Core.Tests;

/// <summary>
/// Portado do Confirmai (UiTextServiceTests, UiTextServiceStaticTests e UiTextServiceRefactoringTests).
/// As chaves do Confirmai foram trocadas por provedores de teste; a estrutura e os asserts se mantêm.
/// </summary>
public class UiTextServiceTests
{
    // ---- Get / indexador -------------------------------------------------------------------------------------

    [Fact]
    public void Get_ReturnsPortugueseText_ByDefault()
        => Assert.Equal("Voce nao tem permissao para acessar esta pagina.", TestHost.NewUi()["App.NotAuthorized"]);

    [Fact]
    public void Get_ReturnsEnglishText_WhenLanguageIsEnglish()
        => Assert.Equal("You are not authorized to access this page.", TestHost.NewUi("en-US")["App.NotAuthorized"]);

    [Fact]
    public void Get_ReturnsSpanishText_WhenLanguageIsSpanish()
        => Assert.Equal("No tienes permiso para acceder a esta pagina.", TestHost.NewUi("es-ES")["App.NotAuthorized"]);

    [Fact]
    public void Get_ReturnsKey_WhenTranslationIsMissing()
    {
        // Chave que não existe em nenhum idioma: devolve o nome da própria chave (comportamento do Confirmai).
        var ui = TestHost.NewUi("en-US");

        Assert.Equal("Missing.Everywhere", ui["Missing.Everywhere"]);
    }

    [Fact]
    public void Get_WithMissingTranslation_FallsBackToPtBr()
    {
        // "Only.Portuguese" não existe em en-US nem em es-ES.
        Assert.Equal("So existe em portugues", TestHost.NewUi("en-US").Get("Only.Portuguese"));
        Assert.Equal("So existe em portugues", TestHost.NewUi("es-ES").Get("Only.Portuguese"));
    }

    [Fact]
    public void Get_WithUnknownKey_ReturnsKeyName()
        => Assert.Equal("Unknown.Key.That.Does.Not.Exist", TestHost.NewUi().Get("Unknown.Key.That.Does.Not.Exist"));

    [Fact]
    public void Get_WithUnknownKeyAndArgs_ReturnsKeyNameWithoutFormatting()
        => Assert.Equal("Unknown.Key", TestHost.NewUi().Get("Unknown.Key", "John"));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Get_WithBlankKey_ReturnsEmpty(string key)
        => Assert.Empty(TestHost.NewUi().Get(key));

    [Fact]
    public void Get_WithArguments_FormatsString()
    {
        Assert.Equal("Ola, Maria!", TestHost.NewUi().Get("Greeting.Format", "Maria"));
        Assert.Equal("Hello, Maria!", TestHost.NewUi("en-US").Get("Greeting.Format", "Maria"));
    }

    [Fact]
    public void Get_WithFormattingArgs_UsesInvariantCulture()
    {
        var provider = new FakeUiTextProvider()
            .Add("pt-BR", "Price.Format", "Total: {0}");
        var ui = TestHost.NewUi(null, provider);

        var previous = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("pt-BR");
            Assert.Equal("Total: 1234.5", ui.Get("Price.Format", 1234.5m));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Indexer_ReturnsSameAsGet()
    {
        var ui = TestHost.NewUi();

        Assert.Equal(ui.Get("Nav.Home"), ui["Nav.Home"]);
        Assert.Equal(ui.Get("Admin.Nav.Users"), ui["Admin.Nav.Users"]);
        Assert.Equal(ui.Get("Unknown.Key"), ui["Unknown.Key"]);
    }

    [Fact]
    public void Get_WithMultipleInstances_ReturnConsistentValues()
    {
        var language = TestHost.NewLanguage();
        var catalog = UiTextCatalog.Build([new BasicTexts()], TestHost.AllLanguages);

        var first = new UiTextService(language, catalog);
        var second = new UiTextService(language, catalog);

        Assert.Equal(first.Get("Nav.Home"), second.Get("Nav.Home"));
    }

    [Fact]
    public void Get_FollowsLanguageChangeOnTheSameInstance()
    {
        var language = TestHost.NewLanguage();
        var ui = new UiTextService(language, UiTextCatalog.Build([new BasicTexts()], TestHost.AllLanguages));

        Assert.Equal("Inicio", ui["Nav.Home"]);
        language.SetLanguage("en-US");
        Assert.Equal("Home", ui["Nav.Home"]);
    }

    // ---- Domínios vindos de vários provedores ----------------------------------------------------------------

    [Fact]
    public void Get_ReturnsValuesFromEveryProvider()
    {
        var ui = TestHost.NewUi();

        Assert.Equal("Inicio", ui.Get("Nav.Home"));
        Assert.Equal("Carregando...", ui.Get("Common.Loading"));
        Assert.Equal("Usuarios", ui.Get("Admin.Nav.Users"));
        Assert.Equal("Painel Administrativo", ui.Get("AdminDashboard.Title"));
    }

    // ---- ContainsKey / GetAllKeys / GetStatistics ------------------------------------------------------------

    [Fact]
    public void ContainsKey_ExistingKey_ReturnsTrue()
    {
        var ui = TestHost.NewUi();

        Assert.True(ui.ContainsKey("Nav.Home"));
        Assert.True(ui.ContainsKey("Admin.Nav.Users"));
    }

    [Fact]
    public void ContainsKey_NonExistingKey_ReturnsFalse()
        => Assert.False(TestHost.NewUi().ContainsKey("Non.Existing.Key"));

    [Fact]
    public void ContainsKey_KeyOnlyInPtBr_ReturnsTrueForOtherLanguage()
        => Assert.True(TestHost.NewUi("en-US").ContainsKey("Only.Portuguese"));

    [Fact]
    public void GetAllKeys_ReturnsKeysForLanguage()
    {
        var keys = TestHost.NewUi().GetAllKeys("pt-BR").ToList();

        Assert.Contains("Nav.Home", keys);
        Assert.Equal(8, keys.Count);
    }

    [Fact]
    public void GetAllKeys_UnknownLanguage_ReturnsEmpty()
        => Assert.Empty(TestHost.NewUi().GetAllKeys("unknown-XX"));

    [Fact]
    public void GetStatistics_ReturnsCountPerLanguage_AndPtBrHasTheMostKeys()
    {
        var stats = TestHost.NewUi().GetStatistics();

        Assert.Equal(8, stats["pt-BR"]);
        Assert.Equal(7, stats["en-US"]);
        Assert.Equal(3, stats["es-ES"]);
        Assert.True(stats["pt-BR"] >= stats["en-US"]);
        Assert.True(stats["pt-BR"] >= stats["es-ES"]);
    }

    // ---- FormatDateTime (inalterado em relação ao Confirmai) -------------------------------------------------

    private static readonly DateTime Monday = new(2026, 6, 22, 14, 30, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("DateDefault", "22/06")]
    [InlineData("TimeDefault", "14:30")]
    [InlineData("DateTimeDefault", "22/06 14:30")]
    [InlineData("DateTimeShortCompact", "22/06/26 14:30")]
    public void FormatDateTime_FixedPatterns(string format, string expected)
        => Assert.Equal(expected, TestHost.NewUi().FormatDateTime(Monday, format));

    [Theory]
    [InlineData("pt-BR", "seg")]
    [InlineData("en-US", "Mon")]
    [InlineData("es-ES", "lun")]
    public void FormatDateTime_DateTimeFullShort_WeekdayFollowsLanguage(string lang, string weekdayPrefix)
    {
        var result = TestHost.NewUi(lang).FormatDateTime(Monday, "DateTimeFullShort");

        Assert.StartsWith(weekdayPrefix, result, StringComparison.Ordinal);
        Assert.EndsWith(", 22/06 14:30", result, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("pt-BR", "Segunda-feira, 22 de junho")]
    [InlineData("en-US", "Monday, June 22")]
    [InlineData("es-ES", "Lunes, 22 de junio")]
    public void FormatDateTime_DateLong_ReturnsWeekdayAndFullDate(string lang, string expected)
        => Assert.Equal(expected, TestHost.NewUi(lang).FormatDateTime(Monday, "DateLong"));

    [Theory]
    [InlineData("pt-BR", "seg")]
    [InlineData("en-US", "Mon")]
    [InlineData("es-ES", "lun")]
    public void FormatDateTime_DateWeekday_ShowsAbbreviatedWeekday(string lang, string weekdayPrefix)
    {
        var result = TestHost.NewUi(lang).FormatDateTime(Monday, "DateWeekday");

        Assert.StartsWith(weekdayPrefix, result, StringComparison.Ordinal);
        Assert.EndsWith("22/06", result, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("pt-BR", "15/03/2026 às 14:30")]
    [InlineData("en-US", "03/15/2026 at 14:30")]
    [InlineData("es-ES", "15/03/2026 a las 14:30")]
    public void FormatDateTime_DateTimeFull_FollowsLanguage(string lang, string expected)
        => Assert.Equal(expected, TestHost.NewUi(lang).FormatDateTime(new DateTime(2026, 3, 15, 14, 30, 0), "DateTimeFull"));

    [Fact]
    public void FormatDateTime_UnknownFormat_UsesGeneralFormat()
    {
        var result = TestHost.NewUi().FormatDateTime(new DateTime(2026, 3, 15, 14, 30, 0), "UnknownFormat");

        Assert.Contains("2026", result, StringComparison.Ordinal);
        Assert.Contains("14:30", result, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatDateTime_DefaultDateTime_ReturnsEmpty()
        => Assert.Empty(TestHost.NewUi().FormatDateTime(default, "DateDefault"));

    [Fact]
    public void FormatDateTime_UsesEnglishPattern_WhenLanguageCameInLowercase()
    {
        var ui = TestHost.NewUi("en-us");

        Assert.Equal("03/15/2026 at 14:30", ui.FormatDateTime(new DateTime(2026, 3, 15, 14, 30, 0), "DateTimeFull"));
    }
}
