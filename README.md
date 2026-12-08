# Plataforma

Código compartilhado dos produtos de Robson (FreezaCaipira). O repo não tem regra de produto.

- **Pacotes NuGet** (GitHub Packages, todos com a mesma versão): `Plataforma.Core`, `.Data`, `.Web`, `.Pix`, `.Testing` e `.WhatsApp.Client`.
- **Serviço** `services/whatsapp-gateway` (Go, whatsmeow): atende vários projetos com 1 chip.
- **Template** `dotnet new plataforma-app` e o app `apps/portfolio`.

Cada produto fica em um repo próprio e consome os pacotes.

## Documentos

| Arquivo | Conteúdo |
|---|---|
| `MANUAL.md` | Papéis, regras e padrões técnicos. |
| `COMUNICACAO.md` | Plano das tasks, reviews e respostas às dúvidas. |
| `PROGRESSO.md` | Estado atual, linha do tempo, dívidas, dúvidas, decisões e pendências. |

## Plataforma.Pix

Pix estático (BR Code), sem dependências.

```csharp
using Plataforma.Pix;

var key = PixKeyValidator.Validate("529.982.247-25"); // IsValid, Type, Normalized
var payload = PixStaticPayload.Build(key.Normalized!, "João & Maria", "São Paulo", 50.00m);
// payload é o copia-e-cola. O QR é desenhado a partir dele.
```

- `Build` limpa o nome e a cidade (maiúsculas, ASCII, até 25 e 15 caracteres). Lança exceção para chave inválida, valor menor ou igual a zero ou com mais de 2 casas, nome vazio e txid inválido.
- `ImageSignatureValidator.MatchesDeclaredType` confere jpeg, png e webp pela assinatura.

## Desenvolvimento

```powershell
dotnet build --no-incremental
dotnet test
```

Os pacotes ainda não foram publicados. A tag `v0.1.0` publica o `Plataforma.Pix`.
