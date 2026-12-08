using Plataforma.Core;
using Sample.Web;
using Sample.Web.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents();
builder.Services.AddPlataformaCore(builder.Configuration);
builder.Services.AddUiTexts<SampleTexts>();

var app = builder.Build();

// Só no sample: o idioma vem de ?lang=. A persistência (cookie) é assunto do Plataforma.Web.
app.Use(async (context, next) =>
{
    var language = context.RequestServices.GetRequiredService<LanguagePreferenceService>();
    language.SetLanguage(context.Request.Query["lang"]);
    await next();
});

app.UseAntiforgery();
app.MapRazorComponents<App>();

app.Run();

/// <summary>Ponto de entrada visível para o <c>WebApplicationFactory</c> dos testes.</summary>
public partial class Program;
