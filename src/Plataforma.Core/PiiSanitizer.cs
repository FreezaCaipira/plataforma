using System.Text.RegularExpressions;

namespace Plataforma.Core;

/// <summary>
/// Mascara dados pessoais (PII) antes de gravá-los em metadados de auditoria, conforme LGPD e GDPR.
/// Regra aplicada: o e-mail mantém o primeiro caractere da parte local e o domínio inteiro
/// (<c>john.doe@example.com</c> vira <c>j***@example.com</c>).
/// </summary>
public static partial class PiiSanitizer
{
    // Valor JSON cuja chave contém "email". Grupo 1: primeiro caractere da parte local. Grupo 2: resto da parte local.
    // Grupo 3: o domínio (de "@" até antes da aspa de fechamento).
    [GeneratedRegex(
        @"(?<=""[^""]*?email[^""]*?""\s*:\s*"")([A-Za-z0-9._%+\-])([A-Za-z0-9._%+\-]*)(@[A-Za-z0-9.\-]+\.[A-Za-z]{2,})(?="")",
        RegexOptions.IgnoreCase | RegexOptions.Compiled,
        matchTimeoutMilliseconds: 500)]
    private static partial Regex EmailInJsonValueByKeyRegex();

    // Valor JSON que parece um e-mail, qualquer que seja a chave ("user", "actor", "from"...).
    [GeneratedRegex(
        @"(?<="")([A-Za-z0-9._%+\-])([A-Za-z0-9._%+\-]+)(@[A-Za-z0-9.\-]+\.[A-Za-z]{2,})(?="")",
        RegexOptions.Compiled,
        matchTimeoutMilliseconds: 500)]
    private static partial Regex BareEmailInJsonValueRegex();

    /// <summary>Devolve <paramref name="json"/> com os e-mails mascarados.</summary>
    /// <param name="json">JSON serializado, por exemplo o <c>MetadataJson</c> de um log de auditoria.</param>
    /// <returns>
    /// O JSON com e-mails mascarados. <c>null</c> ou vazio voltam sem alteração. Se a regex estourar o tempo
    /// numa entrada patológica, devolve o original em vez de derrubar a gravação da auditoria.
    /// </returns>
    public static string? MaskEmailsInJson(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return json;
        }

        try
        {
            // 1º passe: campos cuja chave contém "email".
            var result = EmailInJsonValueByKeyRegex().Replace(json, m =>
                m.Groups[1].Value + "***" + m.Groups[3].Value);

            // 2º passe: qualquer valor restante que pareça um e-mail.
            result = BareEmailInJsonValueRegex().Replace(result, m =>
                m.Groups[1].Value + "***" + m.Groups[3].Value);

            return result;
        }
        catch (RegexMatchTimeoutException)
        {
            return json;
        }
    }

    /// <summary>Mascara um único endereço de e-mail.</summary>
    /// <param name="email">Endereço a mascarar.</param>
    /// <returns>O e-mail mascarado, ou a própria entrada se ela não parecer um e-mail.</returns>
    public static string MaskEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return email;
        }

        var atIndex = email.IndexOf('@', StringComparison.Ordinal);
        if (atIndex <= 0)
        {
            return email;
        }

        return email[0] + "***" + email[atIndex..];
    }
}
