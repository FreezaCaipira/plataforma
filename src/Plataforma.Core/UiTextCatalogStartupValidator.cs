using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Plataforma.Core;

/// <summary>
/// Resolve o <see cref="UiTextCatalog"/> quando o host inicia. Se os provedores de texto forem inválidos
/// (chave duplicada, provedor sem pt-BR, chave órfã), o host não sobe, com a lista de problemas na mensagem.
/// O catálogo é montado aqui, e não no <c>AddPlataformaCore</c>, porque <c>AddUiTexts</c> pode ser chamado depois dele.
/// </summary>
internal sealed class UiTextCatalogStartupValidator(IServiceProvider services) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        // A resolução monta o catálogo e lança UiTextCatalogException se ele for inválido.
        _ = services.GetRequiredService<UiTextCatalog>();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
