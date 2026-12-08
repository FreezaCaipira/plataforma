namespace Plataforma.Core;

/// <summary>
/// Equivalente Blazor do <c>Url.IsLocalUrl</c> das Razor Pages. Só aceita caminho relativo à raiz
/// (<c>/x</c> ou <c>~/x</c>), nunca <c>//host</c> nem <c>/\host</c>, para evitar open redirect quando
/// o valor vem da query string.
/// </summary>
public static class LocalUrls
{
    /// <summary>Indica se <paramref name="url"/> é um caminho local seguro para redirecionar.</summary>
    /// <param name="url">URL recebida, geralmente de um parâmetro <c>returnUrl</c>.</param>
    /// <returns><c>true</c> apenas para caminhos relativos à raiz do próprio site.</returns>
    public static bool IsLocal(string? url)
    {
        if (string.IsNullOrEmpty(url))
        {
            return false;
        }

        return url.StartsWith('/')
            ? !url.StartsWith("//", StringComparison.Ordinal) && !url.StartsWith("/\\", StringComparison.Ordinal)
            : url.StartsWith("~/", StringComparison.Ordinal);
    }
}
