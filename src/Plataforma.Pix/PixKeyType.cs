namespace Plataforma.Pix;

/// <summary>Tipo de uma chave Pix.</summary>
public enum PixKeyType
{
    /// <summary>CPF (11 dígitos).</summary>
    Cpf = 1,

    /// <summary>CNPJ, numérico ou alfanumérico (14 caracteres).</summary>
    Cnpj = 2,

    /// <summary>E-mail.</summary>
    Email = 3,

    /// <summary>Telefone celular ou fixo, no formato <c>+55DDNNNNNNNNN</c>.</summary>
    Phone = 4,

    /// <summary>Chave aleatória (EVP), um UUID gerado pelo banco.</summary>
    Random = 5,
}
