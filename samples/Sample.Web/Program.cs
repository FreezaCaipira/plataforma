using Microsoft.EntityFrameworkCore;
using Plataforma.Core;
using Plataforma.Data;
using Plataforma.Web;
using Plataforma.Data.Models;
using Sample.Web;
using Sample.Web.Components;
using Sample.Web.Data;

var builder = WebApplication.CreateBuilder(args);

builder.AddPlataformaWeb();
builder.Services.AddRazorComponents();
builder.Services.AddPlataformaCore(builder.Configuration);
builder.Services.AddUiTexts<SampleTexts>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddDbContextFactory<SampleDbContext>(options => options.UseNpgsql(connectionString));
    builder.Services.AddPlataformaData<SampleDbContext, PlataformaUser>(builder.Configuration);
}

var app = builder.Build();

app.UsePlataformaWeb();

if (!string.IsNullOrWhiteSpace(connectionString))
{
    await using var scope = app.Services.CreateAsyncScope();
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<SampleDbContext>>();
    await using var db = await factory.CreateDbContextAsync();
    await db.Database.MigrateAsync();
}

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
