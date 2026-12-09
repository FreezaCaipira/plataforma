# COMUNICACAO -- Senior <-> Pleno

Escrito pelo Senior. Contém o plano de cada task, as respostas às dúvidas (`DQ-NNN`) e as reviews. As regras estão no `MANUAL.md`. O estado vivo está no `PROGRESSO.md`.

## Plano de execução

### Task 1: Esqueleto do repo + documentos + `Plataforma.Pix`

- **Pré-requisitos (feitos):** o repo `FreezaCaipira/plataforma` existe e o SDK do .NET 10 está instalado.
- **Ler:** `Services/Payment/PixStaticPayloadGenerator.cs`; `Services/Payment/EventPaymentService.cs` (método `BuildPixStaticPayload`); `Services/Payment/ImageSignatureValidator.cs`; `Enums/PixKeyType.cs`; `Confirmai.Tests/PixStaticPayloadGeneratorTests.cs`; `Confirmai.Tests/PixPayloadBuilderTests.cs`; `.github/workflows/ci.yml`; `global.json`.
- **Fazer:**
  1. Clonar o repo em `c:\Users\FreezaTV\Documents\Dev\plataforma`.
  2. **Primeiro commit, só documentação, direto na `main`:**
     - `MANUAL.md` com as seções 0 a 5 e 7;
     - `COMUNICACAO.md` com a seção 6 inteira, mais a seção vazia "Reviews";
     - `PROGRESSO.md` com a estrutura da seção 7.4, já com `DEC-001` (.NET 10 LTS, seção 4.0) e `DEC-002` (mesma versão para todos os pacotes);
     - `README.md` curto.
  3. Na branch `task/01-esqueleto-pix`: criar a estrutura da seção 4.1, `ci.yml` e `release.yml`.
  4. Criar `Plataforma.Pix`:
     - `PixStaticPayload.Build(pixKey, receiverName, city, amount, txid = "***")`;
     - `PixKeyValidator` (CPF, CNPJ, email, telefone +55 e chave aleatória EVP);
     - `ImageSignatureValidator`.
  5. Escrever testes de caracterização com saídas reais do código atual. Depois, a correção, em um commit separado:
     - incluir o campo 62/05;
     - medir os tamanhos dos campos em bytes UTF-8;
     - remover acentos e limitar a caracteres válidos no nome (até 25) e na cidade (até 15).
     (Alterado pela resposta à DQ-001: sem caracterização. Ver "Respostas -- Task 1".)
  6. Registrar no `PROGRESSO.md` a `DT-001`: o Confirmai tem o gerador de Pix duplicado e sem o campo 62. A correção fica para a migração dele.
- **Testes:**
  - Vetores do Manual de Padrões para Iniciação do Pix (BCB).
  - Nome com acento e `&`, nome longo, cidade vazia, valor com 2 casas e CRC.
  - Chaves válidas e inválidas de cada tipo.
  - Assinaturas jpeg, png e webp, e um arquivo `.png` falso.
- **Aceite:** a tag `v0.1.0` publica o `Plataforma.Pix`, e um QR gerado com "João & Maria" lê corretamente num app de banco (print no PR).

### Task 2: `Plataforma.Core`

- **Ler:** `Services/Core/UiTextService.cs`; `Services/Core/UiText/*`; `Services/User/LanguagePreferenceService.cs`; `Services/Utility/PiiSanitizer.cs`; `Services/Core/LocalUrls.cs`; `Services/Core/DebounceDispatcher.cs`; e os testes correspondentes em `Confirmai.Tests` (`UiTextService*`, `LanguagePreferenceServiceTests`, `PiiSanitizerTests`, `LocalUrlsTests`, `DebounceDispatcherTests`).
- **Fazer:**
  - Portar o i18n conforme a seção 4.4 e as utilidades.
  - Criar o `samples/Sample.Web` mínimo, usando o Core.
- **Testes:** os testes portados, mais merge de N provedores, chave duplicada entre provedores (falha no boot), chave ausente e idioma desligado.
- **Aceite:** o sample mostra o mesmo texto em pt-BR e en-US.

### Task 3: `Plataforma.Data`

- **Ler:** `Data/AppDbContext.cs` (só os DbSets base, Identity e DataProtection); `Models/Admin/AppLog.cs`; `Models/AppSetting.cs`; `Models/ApplicationUser.cs`; `Services/Core/LogService.cs`; `Services/Core/AuditEvents.cs`; `Services/Core/LogRetentionService.cs`; `Confirmai.Tests/IntegrationTestWebAppFactory.cs`; `Confirmai.Tests/PostgresTestBackend.cs`; testes `LogService*` e `LogRetentionServiceTests`.
- **Fazer:**
  - `PlataformaUser : IdentityUser`, com FullName e CreatedAt.
  - `PlataformaDbContext<TUser> : IdentityDbContext<TUser>, IDataProtectionKeyContext`, com `Logs` e `AppSettings`.
  - `LogService` com `AuditAsync`, e `AuditEvents` extensível pelo app.
  - `LogRetentionService`.
- **Testes:** integração em Postgres com um schema por factory, auditoria gravada e retenção.
- **Aceite:** o sample aplica a migration e grava uma auditoria.

### Task 4: `Plataforma.Web`, parte 1 (hospedagem, segurança, observabilidade, storage)

- **Ler:** `Program.cs` (rate limiter, CSP com nonce, headers, ForwardedHeaders, HSTS, compressão, `/health`, Serilog e OTel); `SerilogExtensions.cs`; `Configuration/OtelOptions.cs`; `Services/Core/OperationalMetrics.cs`; `Services/Payment/PixProofUploadService.cs` (referência de validação de upload); testes `SecurityHeadersIntegrationTests`, `OtelOptionsTests` e `SerilogExtensionsTests`.
- **Fazer:**
  - `AddPlataformaWeb` e `UsePlataformaWeb`. As fontes extras da CSP ficam configuráveis por `Plataforma:Csp:*`, e o nome do serviço do OTel vem da configuração.
  - Storage conforme a seção 4.5.
- **Testes:**
  - Headers e CSP, com nonce diferente a cada request.
  - Rate limit retornando 429.
  - Storage: path traversal (`../`), tamanho acima do limite, assinatura falsa e chave gerada pelo sistema.
- **Aceite:** `curl -I` no sample mostra os headers, `/health` responde 200 e um upload é gravado fora do `wwwroot`.

### Task 5: `Plataforma.Web`, parte 2 (Identity + Google + email)

- **Ler:**
  - `Areas/Identity/**`;
  - `RevalidatingIdentityAuthenticationStateProvider.cs`;
  - `Services/Identity/*`;
  - `Services/User/ExternalLoginClaimsExtractor.cs` e `Services/User/CustomClaimsPrincipalFactory.cs`;
  - `Configuration/SecurityPolicyDefaults.cs` e `Configuration/EmailOptions.cs`;
  - `Services/Utility/IdentityEmailSender.cs` e `Services/Utility/EmailTemplateService.cs`;
  - `Program.cs` (AddIdentity, cookie, Google);
  - `wwwroot/css/identity.css` e `wwwroot/js/identity-register.js`;
  - o `WORK_PLAN.md`, seção "Google OAuth e email: onde validar" e C46, item 1.0(e);
  - os testes `ExternalLogin*`, `IdentityEmailSenderTests`, `ResetPasswordModelTests` e `AuthenticationIntegrationTests`.
- **Fazer:**
  - `AddPlataformaIdentity<TUser,TContext>`. O nome do cookie vem da configuração. O Google só é registrado quando as duas variáveis existem.
  - **Logout só por POST com antiforgery.** O GET apenas mostra a página de confirmação.
  - Email via Brevo. O fallback grava fora do web root.
- **Testes:**
  - Os 3 caminhos do OAuth: já vinculado, email existente vincula, email novo cria.
  - Logout por GET não desloga.
  - `RequireConfirmedEmail` ligado.
  - Reset de senha.
- **Aceite:** o sample faz cadastro, confirmação e login com Google em dev.

### Task 6: `Plataforma.Web`, parte 3 (layout e design system)

- **Ler:**
  - `wwwroot/css/` → `tokens.css`, `site.css`, `buttons.css`, `components.css`, `shell.css` e `tables.css`;
  - `Shared/Components/` → `MainLayout`, `Header`, `Footer`, `Breadcrumb`, `Toast`, `Skeleton`, `QRCode` e `CookieConsent` (.razor, .razor.cs e .razor.css);
  - `App.razor` e `Pages/_Host.cshtml`;
  - `wwwroot/js/` → `site.js`, `nav-progress.js`, `modal-a11y.js`, `session-keepalive.js` e `privacy-prefs.js`;
  - `docs/design-system.md`;
  - os testes `Css*Tests`, `DesignTokensContrastTests` e `MkBtnConventionTests`.
- **Fazer:**
  - `PlataformaLayoutOptions` com marca, rodapé e links institucionais.
  - `INavItemsProvider` para o menu.
  - Coluna lateral opcional via `RenderFragment`.
  - **Nenhuma consulta ao banco dentro do layout.**
  - Remover tudo o que vem do marketplace: ticker, moeda e os prefixos `servers`, `marketplace` e `payments`.
- **Testes:**
  - Os guardiões de CSS rodando sobre a RCL.
  - Teste bUnit com menu customizado.
  - Teste de que o layout não injeta DbContext.
- **Aceite:** o sample aparece com outra marca e outro menu. Prints em 390px e em 1366px.

### Task 7: `Plataforma.Testing`

- **Ler:** os testes `AntiHardcodeI18nTests`, `I18nKeyParityTests`, `CssScopedOrphanClassesTests`, `SecurityHeadersIntegrationTests`, `IntegrationTestWebAppFactory`, `PostgresTestBackend` e `TestAuthHandler`.
- **Fazer:**
  - Classes base com parâmetros (assembly e pastas do app consumidor).
  - `IntegrationTestWebAppFactory<TProgram,TContext>`, resolvendo o Postgres por variável de ambiente, user-secrets ou Testcontainers.
  - `TestAuthHandler`.
- **Testes:** o `Sample.Web.Tests` passa a usar as classes base. Um texto fixo colocado de propósito deixa o teste vermelho (evidência no PR) e é removido no mesmo PR.
- **Aceite:** o sample tem todos os guardiões verdes.

### Task 8: Template `plataforma-app`

- **Pré-requisito do Robson:** um PAT (classic) com `read:packages`, configurado como build arg `NUGET_TOKEN` nos apps do EasyPanel.
- **Ler:** `Dockerfile`, `.github/workflows/ci.yml`, `docs/deploy.md` e `docs/production-checklist.md`.
- **Fazer:**
  - O `dotnet new plataforma-app -n X` gera:
    - `Program.cs` mínimo, com cerca de 30 linhas;
    - `XDbContext` e a migration `InitialCreate`;
    - `nuget.config`;
    - CI;
    - projeto de testes com os guardiões;
    - Dockerfile com `ARG NUGET_TOKEN` só no build;
    - `appsettings` sem segredos;
    - `MANUAL.md`, `COMUNICACAO.md` e `PROGRESSO.md` em versão curta, apontando para o `MANUAL.md` da plataforma.
  - Escrever `docs/novo-app.md`, cobrindo:
    - criar o banco e o usuário no Postgres do EasyPanel;
    - o build arg;
    - o volume em `/data`;
    - as variáveis de ambiente.
- **Testes:** o CI gera um app pelo template, faz o build e roda os testes dele.
- **Aceite:** um app gerado pelo template sobe no EasyPanel com login funcionando. O Robson faz o deploy, e você entrega o passo a passo.

### Task 9: Portfólio

- **Fazer:**
  - `apps/portfolio`, gerado pelo template e **sem login**.
  - A lista de projetos vem de `Portfolio:Projects`: nome, descrição, logo, URL e status ("no ar" ou "em breve").
  - i18n em pt-BR e en-US.
- **Testes:** renderização a partir da configuração, links externos com `rel="noopener noreferrer"` e os guardiões.
- **Aceite:** uma URL pública lista o Confirmai, o Casamento, o Tibia e o WikiPoker.

### Task 10: Casamento, parte 1 (casal e página pública)

- **Pré-requisito do Robson:** criar o repo `FreezaCaipira/casamento`.
- **Ler:** no Confirmai, `Services/Groups/GroupAccess.cs` (padrão de autorização no service) e o endpoint `/api/pix-proof` no `Program.cs` (padrão de arquivo privado).
- **Fazer:**
  - Criar o repo pelo template.
  - Entidades `Wedding` e `WeddingOwner`, conforme a seção 4.7.
  - Telas `/meu-casamento` (criar e editar o casamento, com upload da capa) e `/c/{slug}`.
  - Validação da chave Pix com o `PixKeyValidator`.
- **Testes:**
  - Slug duplicado.
  - Chave Pix inválida.
  - IDOR: outro usuário tenta editar, recebe negado e nada é gravado.
  - Casamento não publicado retorna 404 na página pública.
- **Aceite:** um usuário loga com Google, cria o casamento e abre o link público numa janela anônima.

### Task 11: Casamento, parte 2 (presentes)

- **Fazer:**
  - CRUD de `Gift` só para os donos, com foto, ordenação e ativar/desativar.
  - A página pública lista os presentes ativos com o botão "Presentear".
- **Testes:** autorização, valor maior que zero, foto com assinatura inválida recusada e presente inativo fora da lista.
- **Aceite:** a lista aparece na página pública com as fotos.

### Task 12: Casamento, parte 3 (convidado presenteia)

- **Fazer:**
  - A rota `/c/{slug}/presente/{giftId}` exige login. Ela mostra o QR e o copia-e-cola (valor = `Gift.Amount`).
  - O botão "presenteei" cria uma `GiftContribution` (Pending), com a cópia do valor, a mensagem e o comprovante opcional (categoria privada).
  - Endpoint do comprovante: só o convidado que enviou e os donos acessam.
  - **Sem reserva, sem limite e sem worker.**
- **Testes:**
  - O valor do QR é igual ao `Amount`.
  - O mesmo presente pode ser dado N vezes.
  - Mensagem com mais de 500 caracteres é recusada.
  - Comprovante de outra pessoa retorna 403.
  - Presente inativo ou casamento não publicado são recusados.
- **Aceite:** o fluxo funciona de ponta a ponta no celular e o QR abre no app do banco (print).

### Task 13: Casamento, parte 4 (painel dos noivos) e go-live

- **Fazer:**
  - Em `/meu-casamento`, a aba de contribuições: lista com filtro por status, comprovante, mensagem, confirmar ou rejeitar (com auditoria) e o total confirmado.
  - Checklist de produção no `PROGRESSO.md` do casamento, cobrindo:
    - variáveis de ambiente;
    - OAuth com a URL de produção;
    - Brevo;
    - volume em `/data`;
    - banco novo.
  - Mudar o portfólio para "no ar".
- **Testes:** as transições de estado (só a partir de Pending), a autorização e o total igual à soma das confirmadas.
- **Aceite:** o amigo do Robson confirma um presente real em produção.

### Task 14: Gateway de WhatsApp para vários projetos

- **Ler:** `whatsapp-bridge/*` inteiro (código, testes, Dockerfile e README); `docs/production-checklist.md`, seção WhatsApp; `WORK_PLAN.md`, seções "Ciclo 41" e "Fase 0 do WhatsApp".
- **Fazer:**
  - Trazer o bridge para `services/whatsapp-gateway` preservando o histórico (`git subtree` ou `git filter-repo` do subdiretório). Se não conseguir, copie e registre uma `DEC` no `PROGRESSO.md`.
  - Implementar a seção 4.6 do `MANUAL.md`.
  - `docker-compose.yml` local com Postgres.
- **Testes (Go, com o `fakeClient` estendido):**
  - O projeto B recebe 403 ao enviar para um JID do projeto A.
  - A mesma `idempotencyKey` envia só uma vez (`duplicate:true`).
  - Key revogada ou rotacionada antiga recebe 401.
  - Allowlist editada vale sem reiniciar.
  - Sessão sem login retorna 409.
  - O limite de vazão retorna 429 com `Retry-After`.
  - A resposta de erro não contém o texto da mensagem.
  - Testes das migrations.
- **Aceite:** com o compose rodando, dois projetos de teste enviam pelo cliente falso e cada um vê só o que é seu.

### Task 15: `Plataforma.WhatsApp.Client`

- **Ler:** `Services/Notification/*`; `Configuration/WhatsAppOptions.cs`; o guard de WhatsApp no `Program.cs`; `Confirmai.Tests/C31WhatsApp*Tests.cs`; `Confirmai.Tests/WhatsAppTestDoubles.cs`.
- **Fazer:**
  - `IWhatsAppSender.SendGroupTextAsync(jid, text, idempotencyKey, ct)`, retornando `WhatsAppSendResult` (`Sent`, `Duplicate`, `DryRun` ou `Failed(code)`).
  - `GatewayWhatsAppSender`, com HttpClient tipado e timeout de 10 segundos.
  - `DryRunWhatsAppSender`.
  - `AddPlataformaWhatsApp`, com o guard de boot.
  - **Nada de regra de quando enviar.**
- **Testes:**
  - Unitários com `HttpMessageHandler` falso, cobrindo o mapeamento de cada status HTTP.
  - Teste de contrato no CI contra o gateway em container.
- **Aceite:** o sample envia em dry-run e, com o gateway falso, o envio aparece no log do gateway.

### Task 16: Deploy do gateway e runbook

- **Ler:** `scripts/smoke-*.ps1`.
- **Fazer:**
  - Escrever `docs/whatsapp-runbook.md`, cobrindo:
    - substituir o serviço `whatsapp-bridge` no EasyPanel (o Confirmai está em DryRun e não chama o serviço);
    - criar o banco;
    - criar o projeto Confirmai e a key dele;
    - parear por código;
    - listar os grupos e liberar o JID;
    - rotacionar a key;
    - o que fazer se o número for banido.
  - Escrever `scripts/smoke-whatsapp-gateway.ps1`, cobrindo health, admin autenticado e 401 sem token.
- **Aceite:** o gateway está no ar com uma sessão "aguardando pareamento". O Robson faz o deploy, e você entrega o passo a passo.

### Task 17: O Confirmai passa a usar o gateway (só quando o Robson retomar o Confirmai)

- **Fazer, no repo Confirmai, seguindo o `WORK_PLAN.md` dele:**
  - Subir o Confirmai para .NET 10, pela política da seção 4.0.
  - Trocar o `BridgeWhatsAppSender` pelo `Plataforma.WhatsApp.Client`.
  - O `WhatsAppDispatchService` passa a enviar a chave que já calcula: `{eventId}:{kind}:{slot}` por evento e `{groupId}:PaymentPending:{yyyyMMdd}` por grupo.
  - A remoção da allowlist do .NET é decisão do Robson. Pergunte antes.
- **Testes:** os `C31WhatsApp*` verdes com o novo sender, e um teste novo de que a chave de idempotência é repassada.
- **Aceite:** com o chip pareado, a mensagem "nova partida" chega ao grupo real.

### Fora do escopo agora

- Serviço de pagamentos (modo automático e repasse manual).
- Marketplace Tibia: telas do zero. O repo `otservmarket` serve só para consultar regras de negócio, não como base de código.
- WikiPoker.
- Migração do Confirmai para os pacotes base.

Cada um recebe plano próprio no `COMUNICACAO.md` quando chegar a vez.

## Respostas -- Task 1

Respostas do Senior às dúvidas da Task 1 (DQ-001 a DQ-008).

**Leitura adicional:** `Pages/Payment/PixPayloadBuilder.cs` e `Confirmai.Tests/PixPayloadBuilderTests.cs`. É o builder do marketplace legado e está CORRETO (GUI `00`, campo 62/05, sanitização). Use como referência de implementação. Não use o `PixStaticPayloadGenerator` nem o `EventPaymentService.BuildPixStaticPayload`, que têm o bug.

**DQ-001, caracterização do "0014": não caracterize a saída inválida.**

Caracterização serve para preservar comportamento ao refatorar código no mesmo lugar. Aqui você está criando um pacote novo, então os testes saem direto da especificação, com os vetores do BCB. Registre no PROGRESSO.md:

    DT-001 | CRÍTICA | Confirmai: EventPaymentService.BuildPixStaticPayload e
    PixStaticPayloadGenerator geram GUI "001414br.gov.bcb.pix" (deveria ser
    "0014br.gov.bcb.pix") e não têm o campo 62. QR e copia-e-cola do V1 são inválidos.
    Usado em Pages/Payment/EventPayment.razor:186 e Pages/Groups/Payments.razor.cs:113.
    Proposta: o Confirmai passa a usar o Plataforma.Pix no 1º ciclo após retomar,
    antes do go-live.

Com isso, o item 5 da Task 1 fica assim: um commit para o builder com testes de especificação, sem a etapa de "caracterizar e depois corrigir".

**DQ-002, sanitização: siga o `PixPayloadBuilder.SanitizePixText`, com uma restrição a mais.**

- Remover acentos (FormD sem NonSpacingMark), converter para MAIÚSCULAS e manter **só ASCII `[A-Z0-9 ]`**. O original usa `char.IsLetterOrDigit`, que deixa passar letras não-ASCII como `ß` e `ø`. O `&`, o ponto e o hífen saem.
- Juntar espaços repetidos e fazer trim. **Limpar primeiro e cortar depois:** nome com até 25 caracteres e cidade com até 15.
- "João & Maria" vira "JOAO MARIA".
- Cidade vazia depois da limpeza: fallback "BRASIL".
- Nome vazio depois da limpeza: `ArgumentException` (DQ-003).

**DQ-003, entradas inválidas: sim, lance exceção.** Use `ArgumentException`, ou `ArgumentOutOfRangeException` para o valor.

- Chave vazia ou inválida: o `Build` chama o `PixKeyValidator` e usa a chave normalizada.
- Valor menor ou igual a zero, ou **com mais de 2 casas decimais**: recusar. Nunca arredondar dinheiro em silêncio.
- Valor que gere o campo 54 com mais de 13 caracteres: recusar.
- Nome vazio depois da limpeza: recusar.
- txid: o padrão é `***`. Se for informado, precisa casar com `^[A-Za-z0-9]{1,25}$`.
- O campo 54 é sempre emitido. QR sem valor está fora do escopo.
- Os campos de tamanho fixo podem continuar usando o tamanho em caracteres, mas a montagem dos TLV mede **bytes UTF-8**. Depois da limpeza tudo é ASCII, então bytes e caracteres coincidem. Escreva um teste que garanta isso.
- O CRC16-CCITT é calculado sobre os bytes ASCII, como no `PixPayloadBuilder`.

**DQ-004, PixKeyValidator: aprovado, com estes ajustes.**

- Retorne `PixKeyValidationResult(bool IsValid, PixKeyType? Type, string? Normalized)`. A chave que vai para o payload é sempre a normalizada.
- **CPF:** aceitar com ou sem máscara. Normalizar para 11 dígitos e validar os dígitos verificadores. Recusar sequências repetidas (`11111111111`).
- **CNPJ:** aceitar com ou sem máscara e normalizar. **Suporte também o CNPJ alfanumérico**, que a Receita Federal emite desde julho/2026 (IN RFB 2.229/2024): as 12 primeiras posições são `[0-9A-Z]` e os 2 dígitos verificadores são numéricos, calculados com o valor de cada caractere = código ASCII − 48. Inclua testes com CNPJ numérico e alfanumérico. Se não achar um vetor oficial, registre a fonte que usou.
- **Telefone:** só com o prefixo `+55` explícito, seguido de DDD e 8 ou 9 dígitos (10 ou 11 dígitos depois do +55). Aceitar com espaços, parênteses e hífen, e normalizar para `+55DDNNNNNNNNN`. Sem o `+55`, 11 dígitos são tratados como CPF. Com isso não há ambiguidade.
- **E-mail:** até 77 caracteres, com formato básico `local@dominio.tld`, normalizado em minúsculas.
- **EVP:** qualquer UUID no formato 8-4-4-4-12 hexadecimal, normalizado em minúsculas. Não exija o nibble de versão 4: o padrão do BCB não garante isso para chaves antigas.

**DQ-005, estrutura: sim.** Crie só o que tem conteúdo. Ajuste: **não** coloque passos de Go nem de template condicionados no CI agora. Cada task adiciona o próprio passo de CI quando criar a pasta (YAGNI). Registre essa decisão como DEC-003.

**DQ-006, vetores do BCB: sim.** Além disso:

- Escreva um teste independente que **interpreta** o payload gerado (parser TLV simples no projeto de testes). Ele confere cada tag (00, 01, 26.00, 26.01, 52, 53, 54, 58, 59, 60, 62.05, 63) e recalcula o CRC.
- O print do app de banco lendo o QR com "João & Maria" continua obrigatório no PR.
- Registre a fonte de cada vetor num comentário do teste.

**DQ-007, release: correto.** O `release.yml` usa `permissions: contents: read, packages: write`.

- Para o pacote ficar ligado ao repo no GitHub Packages, coloque `<RepositoryUrl>https://github.com/FreezaCaipira/plataforma</RepositoryUrl>` e `<RepositoryType>git</RepositoryType>` no `Directory.Build.props`.
- O Robson cria a tag `v0.1.0` depois do merge. Você entrega no PR o comando exato: `git tag v0.1.0 && git push origin v0.1.0`.

**DQ-008, primeiro commit na main: sim.** Pode fazer o push direto, porque o commit só tem os quatro documentos. Coloque em "Pendências do Robson": ativar a proteção da branch `main` (exigir PR e CI verde) logo depois desse push.

## Respostas -- Task 2

Respostas do Senior às DQ-009 a DQ-015 e à DQ-017. A DQ-016 continua aberta até o Robson confirmar o log do CI.

**Ação do Pleno:** marque as DQ-009 a DQ-015 e a DQ-017 como "respondida em COMUNICACAO.md" e a DEC-007 como "APROVADA pelo Senior, com a correção da DQ-017". O MANUAL já foi ajustado pelo Senior (seções 0, 7.0, 7.1 e 7.2). Depois, comece a Task 2.

**DQ-009, catálogo: APROVADO.** `UiTextCatalog` singleton e imutável (`FrozenDictionary`), montado a partir de `IEnumerable<IUiTextProvider>`. `UiTextService` scoped, lendo o idioma do `LanguagePreferenceService`, com o construtor `UiTextService(language, catalog)`. O `ClearCache` sai. O `GetStatistics` devolve idioma -> contagem.

**DQ-010, contrato do provedor: APROVADO, com um ajuste.**

- Erro no boot nestes casos: provedor sem pt-BR; chave duplicada entre provedores (sem diferenciar maiúsculas, em idioma ligado); e **chave órfã**, que existe num idioma ligado mas não existe em pt-BR no mesmo provedor. A órfã vira erro no boot porque é o mesmo tipo de checagem da duplicata: os dados são estáticos e o erro aparece no CI, nunca só em produção.
- Tradução faltando (chave em pt-BR sem en-US) **não** é erro no boot. Em tempo de execução cai no texto pt-BR, e o guardião da Task 7 é quem reprova no CI.
- Chave inexistente em tempo de execução: manter o comportamento atual do Confirmai. Fixe com teste de caracterização.
- Não exija prefixo de domínio nas chaves. As chaves do Confirmai não seguem um prefixo por arquivo, e exigir isso atrapalharia a migração dele.

**DQ-011, `Plataforma:Languages`: APROVADO.** Lista de códigos validada no boot (pt-BR obrigatório, sem repetição, cultura válida). Sem configuração, só pt-BR. Rótulo pelo `NativeName`. O rótulo exibido na interface é assunto da Task 6. `FormatDateTime` mantém os padrões atuais.

**DQ-012, idioma desligado no `SetLanguage`: APROVADO.** Volta para pt-BR, como acontece hoje com idioma desconhecido. Sem exceção, porque o valor vem de cookie ou URL controlados pelo usuário.

**DQ-013, registro: APROVADO, com um ajuste de mecanismo.** `AddPlataformaCore(this IServiceCollection, IConfiguration)` lê a seção `Plataforma`. Como `AddUiTexts<T>()` pode ser chamado depois do `AddPlataformaCore`, **não** monte o catálogo dentro do `AddPlataformaCore`. Registre o catálogo como singleton lazy e force a montagem no boot com um `IHostedService` (`UiTextCatalogStartupValidator`) que resolve o catálogo no `StartAsync`. Erro de catálogo derruba o host. As options de `Languages` usam `ValidateOnStart`. Os testes unitários usam o builder do catálogo direto, sem host.

**DQ-014, Sample.Web: APROVADO.** Blazor Server com SSR estático agora. Ele passa a ser interativo na Task 6, quando entra o layout. O middleware de `?lang=` fica só no sample; a persistência de idioma (cookie) é da Task 4 ou 6. Testes com `WebApplicationFactory`.

**DQ-015, chaves nos testes portados: APROVADO.** Provedor de teste, mantendo estrutura e asserts. O Core não traz texto próprio.

**Achado do DebounceDispatcher: APROVADO.** Use `catch (TaskCanceledException) { return; }` e `catch (ObjectDisposedException) { return; }`, cada um com um comentário de uma linha explicando que o cancelamento é o comportamento esperado do debounce. Isso é fluxo de controle documentado, não catch mudo. O teste de caracterização vem antes.

**Demais achados (BaseTexts fora, testes de LogService indo para a Task 3, paridade de chaves na Task 7): de acordo.**

**DQ-017 e DEC-007, canal pelo repo: APROVADO, com uma correção de fato.** O Senior não vê os arquivos automaticamente. O Robson avisa o Senior com uma frase ("tem retorno do Pleno") e o Senior lê o repo. O MANUAL foi ajustado: seção 7.0 (canal) e textos das seções 7.1 e 7.2.

**DQ-016 (pendente do Robson):** se o log do CI do PR #2 mostrar que o passo Test não executou os 111 testes, o primeiro commit da Task 2 troca, no `ci.yml` e no `release.yml`, para `dotnet test --solution Plataforma.sln --no-build --configuration Release`. O Senior registra a confirmação aqui quando o Robson responder.

## Reviews

## Review Task 01 -- APROVADO com ressalvas

- Escopo: branch task/01-esqueleto-pix, 111 testes (0 -> 111). O CI é conferido pelo Robson no PR.
- Payload: GUI correto, campo 62/05, limpeza antes do corte, saída ASCII, TLV medido em bytes e CRC com vetores do BCB. Dinheiro não arredonda. CNPJ alfanumérico implementado. Atende DQ-001 a DQ-008.
- DEC-004 (campo 01 = "11"): APROVADA. "11" é QR estático reutilizável. O casamento usa o mesmo QR para N presentes. "12" indicaria uso único.
- DEC-005 (packageSourceMapping): APROVADA.
- O aceite continua pendente: print do app do banco lendo o QR "João & Maria" (pendência do Robson). A tag v0.1.0 só sai depois disso.

### Ressalvas (não bloqueantes) -> PR "chore(deps)" ANTES da Task 2

1. DT-002, decisão: migrar AGORA para xunit.v3 (a versão estável mais recente), enquanto são só 111 testes. Fica mais barato do que depois de entrarem bUnit e Testcontainers. Ajustar o Directory.Packages.props e o tests/Directory.Build.props. Os 111 testes continuam verdes.
2. DT-003, nova: os workflows usam actions/checkout@v4 e actions/setup-dotnet@v4. Conferir a major estável mais recente de cada action e atualizar (política 4.0).
3. Fazer as duas num único PR `chore(deps): xunit.v3 e actions`, branch `chore/deps-01`, com o mesmo formato de entrega da seção 7.1. Depois, marcar DT-002 e DT-003 como resolvidas.

### Próximo passo

Depois do PR chore(deps) ser mergeado, a Task 2 (Plataforma.Core) está liberada. Comece pela leitura indicada na task e responda com resumo e dúvidas antes de escrever código.

## Review chore(deps) -- APROVADO

- xunit.v3 4.0.4 em todos os testes, sem os pacotes do VSTest. DT-002 resolvida.
- actions/checkout@v7 e actions/setup-dotnet@v6 são as majors mais recentes (conferido nas releases do GitHub). DT-003 resolvida.
- DEC-006 (Microsoft.Testing.Platform via global.json): APROVADA.
- Verificação pedida ao Robson: no modo MTP do .NET 10, o `dotnet test` exige `--solution`. Se o log do CI mostrar que o passo Test não executou os 111 testes, o PRIMEIRO commit da Task 2 troca, no ci.yml e no release.yml, para `dotnet test --solution Plataforma.sln --no-build --configuration Release`. O Robson confirma qual dos dois casos aconteceu.

## Task 2 liberada

Comece pela leitura indicada na Task 2 do COMUNICACAO.md e responda com resumo e dúvidas antes de escrever código.

## Review Task 02 -- APROVADO com ressalvas

- Escopo: PR #3 (branch `task/02-core`), mergeado na `main` em `eb1157b`. Testes 111 -> 234 e build 0/0, conforme a entrega. O CI é conferido pelo Robson no PR.
- **Arquitetura: atende o plano.**
  - O `UiTextCatalog` é imutável (`FrozenDictionary`) e lista todos os erros de uma vez: provedor sem pt-BR, chave em branco, duplicada e órfã.
  - O catálogo é lazy e montado pelo `UiTextCatalogStartupValidator`, então `AddUiTexts` funciona antes ou depois do `AddPlataformaCore` (DQ-013).
  - `LanguagePreferenceService` aceita qualquer caixa e devolve o código canônico (bom achado: `en-us` vindo de cookie cairia em pt-BR no `FormatDateTime`).
  - O Core só depende de `Microsoft.Extensions.*`, sem ASP.NET. As dependências entre pacotes da seção 4.2 estão respeitadas.
- DQ-009 a DQ-015: atendidas. O `DebounceDispatcher` ficou sem catch mudo.
- Remoção do `try/catch` genérico do `FormatDateTime`: APROVADA.
- **DEC-008 (`build/Tests.props`): APROVADA.**
- **DT-004:** de acordo, fica aberta.

### Ressalvas (não bloqueantes)

1. **Artefato commitado:** `UiTextCatalogTests.cs` na **raiz** do repo é a saída de console de um `dotnet test` (148 testes), não código. Não compila porque não há projeto na raiz, mas é lixo no repo. **Primeiro commit da Task 3:** `git rm UiTextCatalogTests.cs`. Antes de cada commit, confira o `git status` e não use `git add .` sem revisar a lista.
2. **DEC-007 ficou contraditória.** O texto ainda diz "O Senior vê os arquivos alterados automaticamente", e a correção está só no fim. Reescreva a DEC-007 no `PROGRESSO.md` de forma limpa, com o fluxo do MANUAL 7.0. Inclua a regra nova, que está aprovada: na entrega, o Pleno manda ao Robson no chat o title e o body do PR em bloco de código, e o Robson abre o PR. Registre também essa regra no MANUAL 7.1 (o Senior já ajustou o texto do MANUAL).
3. **`PROGRESSO.md` desatualizado:** na linha do tempo e no "Estado atual", troque "PR (a abrir)" por `PR #3`, com o veredito desta review.
4. **DT-005, nova:** `UiTextService.Get(key, args)` chama `string.Format`. Se uma tradução tiver placeholders diferentes do pt-BR (ex.: `{1}` só no en-US), a tela quebra com `FormatException` em tempo de execução. O comportamento atual do Confirmai foi mantido e está correto para o porte. Proposta: o guardião de paridade da Task 7 também confere que os índices de placeholder `{n}` de cada chave são os mesmos em todos os idiomas ligados. Registre como `DT-005 | planejada na Task 7`.

As ressalvas 2, 3 e 4 vão num commit de documentação direto na `main`. A ressalva 1 é o primeiro commit da Task 3.

### Task 3 liberada

Comece pela leitura indicada na Task 3. Grave o resumo e as dúvidas no `PROGRESSO.md` antes de escrever código (MANUAL 7.0).

## Respostas -- Task 3

Respostas do Senior às DQ-018 a DQ-022, mais a DQ-023, aberta pelo Senior. Os achados do resumo conferem com o código do Confirmai: retenção 30/90 dias com `payment.` e `order.` preservados, e o `LogRetentionService` usando escopo.

**Ação do Pleno:**
1. Marque as DQ-018 a DQ-023 como "respondida em COMUNICACAO.md". Registre a DQ-023 no `PROGRESSO.md`, com o texto abaixo.
2. Em "Pendências do Robson" da entrega da Task 2, tire "Abrir o PR #3 e conferir o CI", porque o PR já foi mergeado.
3. Comece a Task 3. O primeiro commit é o `git rm UiTextCatalogTests.cs`.

**DQ-018, API do LogService: opção (B), serviços não genéricos.**
- O `Plataforma.Data` define a interface `IPlataformaDbContext`, com `DbSet<AppLog> Logs`, `DbSet<AppSetting> AppSettings` e `SaveChangesAsync`. O `PlataformaDbContext<TUser>` implementa essa interface.
- O `AddPlataformaData<TContext,TUser>` registra o `IDbContextFactory<TContext>` do app e um adaptador interno `IPlataformaDbContextFactory`, que cria o `TContext` e devolve como `IPlataformaDbContext`.
- `LogService` e `LogRetentionService` não são genéricos e usam o `IPlataformaDbContextFactory`.
- Motivo: no Confirmai, dezenas de services e páginas injetam `LogService`. Com o tipo não genérico, a migração dele não muda nenhuma dessas assinaturas. O genérico espalharia `<TContext>` por todo o código do app.
- Sempre `CreateDbContextAsync` e `SaveChangesAsync`. O Confirmai usa `CreateDbContext()` síncrono no `AuditAsync`, e isso não deve ser portado.

**DQ-019, AuditEvents: opção (C) com constantes base, sem catálogo.**
- O shared tem uma `static class AuditEvents` só com eventos universais: `user.*` (registro, login, bloqueio, senha, papéis, login externo) e `settings.changed`. Também tem uma `AuditEntities` mínima (`user`, `setting`).
- **Nada** de `product.*`, `payment.*`, `group.*` etc. O Confirmai tem 79 constantes e a maioria é de produto.
- Cada app cria a sua própria classe de constantes. Um `IAuditEventCatalog` não teria uso agora (YAGNI).
- `AuditAsync` aceita qualquer string. Recusa vazio e texto acima do tamanho da coluna, com `ArgumentException`, e não valida contra um catálogo.

**DQ-020, retenção: configurável, com os padrões de hoje.**
- `Plataforma:Data:LogRetention` tem `AnonymizeIpAfterDays` (padrão 30), `PurgeAfterDays` (padrão 90) e `ProtectedEventPrefixes` (padrão `["payment.", "order."]`). Valida no boot que os dias são maiores que 0 e que `AnonymizeIpAfterDays` não passa de `PurgeAfterDays`.
- Motivo: os prefixos protegidos são regra de quem usa o pacote. Deixar fixo no shared seria colocar regra de produto ali.
- Use `ExecuteUpdateAsync` e `ExecuteDeleteAsync`. O original carrega tudo em memória antes de anonimizar.
- O intervalo do worker também fica nas options, com o padrão atual.

**DQ-021, migration e sample: APROVADO, com dois ajustes.**
- `SampleDbContext : PlataformaDbContext<PlataformaUser>` e a migration `InitialCreate` ficam no `Sample.Web`.
- **O pacote não aplica migration sozinho.** Quem decide é o app: o sample chama `MigrateAsync` no próprio `Program.cs`.
- Não crie endpoint ou hook de teste no app para gravar auditoria. O aceite é um teste de integração que resolve o `LogService`, grava uma auditoria e lê de volta do banco.
- A migration do sample não pode ter nenhuma tabela além de Identity, `DataProtectionKeys`, `Logs` e `AppSettings`. Faça um teste que liste as tabelas do schema e falhe se aparecer outra.

**DQ-022, factory de integração: APROVADO, factory mínima no `Sample.Web.Tests`.**
- A connection string vem da variável `PLATAFORMA_TEST_POSTGRES`. Sem ela, o teste usa Testcontainers (`Testcontainers.PostgreSql`, versão estável mais recente).
- Um schema por factory, com nome `t_<guid curto>`, criado e apagado pela factory.
- **CI:** adicione um service container `postgres` (imagem da major mais recente) no `ci.yml` e passe a `PLATAFORMA_TEST_POSTGRES` no passo de teste. Assim o CI não depende de Docker-in-Docker.
- A generalização para o `Plataforma.Testing` fica na Task 7.
- Se a sua máquina não tiver Docker nem Postgres local, abra uma DQ antes de pular testes. Teste de integração "skipado" não vale como verde.

**DQ-023 (aberta pelo Senior): contexto HTTP e métricas no LogService.**

O `LogService` do Confirmai depende de duas coisas que **não podem** entrar no `Plataforma.Data`:
- `IHttpContextAccessor`, para pegar IP e `TraceIdentifier`. O Data só pode depender do Core (seção 4.2) e não pode referenciar ASP.NET.
- `PaymentDomainMetrics` (`_paymentMetrics?.Track(log)`), que é métrica de produto.

Decisão:
- O Data define `IAuditContextAccessor`, com `string? IpAddress` e `string? CorrelationId`. A implementação padrão é nula e o Data a registra com `TryAdd`.
- A implementação HTTP entra no `Plataforma.Web` na Task 4. Ela respeita os limites atuais: IP com até 64 caracteres e correlação com até 80.
- No lugar das métricas, entra um gancho opcional: `IEnumerable<IAuditSink>`, chamado depois de gravar cada auditoria. Exceção de um sink é logada e não interrompe a gravação. O Confirmai vai registrar o sink de métricas dele na migração.
- Opcional, a seu critério e com teste: quando não houver contexto HTTP (por exemplo, num worker), a implementação padrão pode preencher a correlação com o `Activity.Current?.TraceId`.
- Testes: auditoria sem contexto HTTP grava `IpAddress` nulo; com um accessor falso, grava os valores cortados nos limites; sink que lança exceção não impede a gravação.

Essa dúvida não estava na sua lista e é a principal decisão de arquitetura da Task 3. Nas próximas leituras, confira sempre as dependências do código portado contra a seção 4.2 do MANUAL.

## Review Task 03 -- APROVADO com ressalvas (uma delas bloqueia a Task 4)

- Escopo: PR #4 (branch `task/03-data`), mergeado na `main` em `80a010d`. Testes 234 -> 258 e build 0/0, segundo o `PROGRESSO.md`. O CI é conferido pelo Robson no PR.
- **Arquitetura: atende o plano e as respostas DQ-018 a DQ-023.**
  - O `Plataforma.Data` depende só do Core e de EF, Identity e Data Protection, sem ASP.NET hosting. O `IAuditContextAccessor` nulo é o padrão, e o `IAuditSink` fica isolado com try/catch e log.
  - `LogService` e `LogRetentionService` não são genéricos e usam `IPlataformaDbContextFactory`. Tudo é assíncrono.
  - A retenção usa `ExecuteUpdateAsync`/`ExecuteDeleteAsync` com prefixos configuráveis.
  - O teste que lista as tabelas do schema garante que o banco base só tem Identity, Data Protection, `Logs` e `AppSettings`.
  - O CI ganhou o service container Postgres 18 e a `PLATAFORMA_TEST_POSTGRES`.
  - O `SaveChanges` do contexto base não tem regra. Nada de produto foi portado (`PaymentDomainMetrics`, eventos de produto).

### Ressalvas

1. **BLOQUEANTE: teste de retenção em Postgres apagado na sua cópia local.** Na `main`, o `samples/Sample.Web.Tests/SampleDataIntegrationTests.cs` tem o teste `Sample_RetentionAnonymizesAndPurgesLogsInPostgres`. Na sua cópia local (`c:\Users\FreezaTV\Documents\Dev\plataforma`), esse teste está **removido e não commitado**. É o único teste que prova que a consulta com a lista de prefixos (`ProtectedEventPrefixes.Any(prefix => EventType.StartsWith(prefix))`) vira SQL no Postgres. Os testes de unidade usam SQLite e não provam isso.
   - Abra a `DQ-024` explicando por que o teste foi removido, com a saída literal do `dotnet test` dessa classe rodando no Postgres.
   - **Não** commite a remoção. Se o teste falha no Postgres, o problema está no `LogRetentionService` e precisa ser corrigido no código, não no teste.
   - A Task 4 só começa depois da resposta à DQ-024.
2. **Processo: faltou a seção `### Entrega Task 03` no `PROGRESSO.md`** com o body do PR (MANUAL 7.1). Sem ela, os números de build e teste não ficam registrados no repo, e a linha do tempo ainda diz "PR (a abrir)". Corrija num commit de documentação direto na `main`: grave a entrega, com o bloco literal `Test run summary` e a linha de build, troque para `PR #4` com o veredito desta review e atualize o "Estado atual". Isso vale para toda task.
3. **Falha silenciosa em `LogService.SerializeMetadata`:** o `catch (Exception) { return null; }` engole o erro sem log. Manter a auditoria gravando está certo, mas registre um `LogWarning` com o tipo da metadata, sem o conteúdo. Para isso, o método deixa de ser `static`. Teste: metadata que não serializa (por exemplo, com ciclo) grava a auditoria com `MetadataJson` nulo e emite o warning.
4. **Imagem do Postgres diferente:** o Testcontainers usa `postgres:17-alpine` e o CI usa `postgres:18`. Use a mesma major nos dois (a 18, política 4.0), numa constante com um comentário apontando o `ci.yml`.
5. **Registro em dobro:** `AddSingleton<IHostedService>` não é idempotente. Se o app chamar `AddPlataformaData` duas vezes, sobem dois workers de retenção. Use `TryAddEnumerable` (ou confira se já está registrado) e teste chamando duas vezes.
6. **Dependência a mais nos testes:** o `Plataforma.Data.Tests` usa o provider InMemory só no `DataRegistrationTests`, e o resto usa SQLite. Troque esse teste para SQLite e remova o pacote `Microsoft.EntityFrameworkCore.InMemory`.
7. **DT-006, nova (registre no `PROGRESSO.md`):** o `DbContextFactoryAdapter` é singleton e exige que o `IDbContextFactory<TContext>` do app também seja singleton (o padrão do `AddDbContextFactory`). O Confirmai registra a factory como `Scoped`. Na migração dele, a factory passa para o padrão singleton, senão o registro falha na validação de escopo. Documente isso no XML do `AddPlataformaData` e crie um teste com `ValidateScopes = true` que prove que o registro padrão resolve. Status: `planejada na migração do Confirmai`.

**Ordem:** primeiro a DQ-024 (ressalva 1). Depois, a ressalva 2, num commit de documentação. As ressalvas 3 a 6 e o teste da 7 são o primeiro commit da Task 4 (`chore(task04): ressalvas da review da Task 3`).

### Task 4 (liberada depois da resposta à DQ-024)

A Task 4 foi refinada pelo Senior para execução com modelo leve. O plano está em "Task 4 refinada", logo abaixo, e substitui o plano original da Task 4. Siga o MANUAL seção 8.

## Task 4 refinada -- `Plataforma.Web`, parte 1

Três partes, cada uma com **1 branch e 1 PR, na ordem**: 4a, depois 4b, depois 4c. Cada parte só começa depois da review da anterior. Não é preciso gravar resumo antes do código: o plano já está fechado. Se algo não estiver definido aqui, abra uma `DQ`.

**Fora da Task 4 (não portar):** CSP do Google Maps; mTLS e webhook da EfiBank; mapeamento `.lua` do `UseStaticFiles`; limiter `integration` e `ApiKeyAuth`; `PaymentDomainMetrics` e `OperationalMetrics`; Identity, cookie e Google (Task 5); layout (Task 6); endpoints de produto (`/api/pix-proof` e similares); seed.

### Parte 4a -- ressalvas da Task 3 (branch `chore/task03-ressalvas`)

Faça exatamente as ressalvas 3 a 7 da "Review Task 03". Testes obrigatórios, em `tests/Plataforma.Data.Tests`:
- `AuditAsync_MetadataQueNaoSerializa_GravaComMetadataNulaEEmiteWarning`: metadata com ciclo de referência. A auditoria é gravada, `MetadataJson` fica nulo e o logger recebe um warning com o nome do tipo.
- `AddPlataformaData_ChamadoDuasVezes_RegistraUmWorkerDeRetencao`: conta os `IHostedService` do tipo `LogRetentionService`, que devem ser 1.
- `AddPlataformaData_ComValidateScopes_ResolveAFactory`: `BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true })` com `AddDbContextFactory` padrão resolve `IPlataformaDbContextFactory`.
- `DataRegistrationTests` passa a usar SQLite, e o pacote InMemory sai.

### Parte 4b -- hospedagem, segurança e observabilidade (branch `task/04b-web-host`)

**Projeto:** `src/Plataforma.Web/Plataforma.Web.csproj`, com `Sdk="Microsoft.NET.Sdk.Razor"`, `<FrameworkReference Include="Microsoft.AspNetCore.App" />` e referências a `Plataforma.Core` e `Plataforma.Data`. Testes em `tests/Plataforma.Web.Tests`.

**Pacotes** (versão estável mais recente no `Directory.Packages.props`): `Serilog.AspNetCore`, `Serilog.Sinks.File`, `Serilog.Sinks.OpenTelemetry`, `OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Exporter.OpenTelemetryProtocol`, `OpenTelemetry.Instrumentation.AspNetCore` e `OpenTelemetry.Instrumentation.Http`.

**Options** (`Plataforma:Web`, classe `PlataformaWebOptions`, com `ValidateOnStart`):

| Propriedade | Padrão | Validação |
|---|---|---|
| `ServiceName` | nenhum | obrigatório, não vazio |
| `Csp.ScriptSources`, `Csp.StyleSources`, `Csp.FontSources`, `Csp.ImgSources`, `Csp.ConnectSources`, `Csp.FormActions` | listas vazias | cada item começa com `https://` e não tem espaço nem `;` |
| `ForwardedHeaders.TrustAllProxies` | `false` | nenhuma |
| `RateLimit.Auth.PermitLimit` / `RateLimit.Auth.WindowSeconds` | 20 / 60 | maior que 0 |
| `RateLimit.Webhook.PermitLimit` / `RateLimit.Webhook.WindowSeconds` | 30 / 60 | maior que 0 |
| `Compression.EnableForHttps` | `false` | nenhuma |
| `Otel.Endpoint`, `Otel.Headers`, `Otel.Environment`, `Otel.Meters` (lista) | vazio, vazio, `production`, vazia | `Endpoint` vazio ou URI absoluta |

Motivos dos padrões diferentes do Confirmai:
- `TrustAllProxies` vem `false`, porque confiar em qualquer proxy é decisão do app que roda atrás do proxy do EasyPanel. O template (Task 8) liga.
- `EnableForHttps` vem `false`, porque compressão em HTTPS de página com token antiforgery abre o ataque BREACH. Os arquivos estáticos já saem comprimidos pelo `MapStaticAssets`.

**API pública:**
- `WebApplicationBuilder AddPlataformaWeb(this WebApplicationBuilder builder)`: registra as options, o Serilog (Console, File em `logs/{ServiceName}-.log` com 30 dias, e OTLP só com `Endpoint`), o OTel (traces e métricas só com `Endpoint`, com os meters de `Otel.Meters`, e o filtro de `/health`, `/_framework` e `/_blazor`), o rate limiter (políticas `"auth"` e `"webhook"`, 429, `QueueLimit` 0), a compressão, o `AddHealthChecks()` e o `HttpAuditContextAccessor`.
- `WebApplication UsePlataformaWeb(this WebApplication app)`: monta o pipeline na ordem abaixo.
- `string? HttpContext.GetCspNonce()`: extensão que lê `Items["csp-nonce"]`.
- Constantes públicas `PlataformaRateLimitPolicies.Auth = "auth"` e `PlataformaRateLimitPolicies.Webhook = "webhook"`.

**`HttpAuditContextAccessor`:** registre com `services.Replace(ServiceDescriptor.Singleton<IAuditContextAccessor, HttpAuditContextAccessor>())`. Assim ele vence o `TryAdd` do Data em qualquer ordem de chamada. `IpAddress` vem de `Connection.RemoteIpAddress` e `CorrelationId` de `TraceIdentifier`. Os limites de 64 e 80 caracteres já são aplicados pelo `LogService`.

**Ordem do pipeline em `UsePlataformaWeb`** (não mude):
1. Fora de Development: `UseExceptionHandler("/error")` e `UseHsts()`.
2. `UseForwardedHeaders` com `XForwardedFor | XForwardedProto`. Com `TrustAllProxies`, limpa `KnownNetworks` e `KnownProxies`.
3. Fora de Development: `UseHttpsRedirection()`.
4. Fora de Development: `UseResponseCompression()`.
5. Middleware de headers, abaixo.
6. `UseRateLimiter()`.
7. `MapHealthChecks("/health")`.

O app continua responsável por `UseStaticFiles`, autenticação, mapeamento de rotas e a página `/error`.

**Middleware de headers** (copie os valores do `Program.cs` do Confirmai, seção "S-2"):
- Nonce de 16 bytes aleatórios em base64 em `Items["csp-nonce"]`, um por requisição.
- `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin` e `Permissions-Policy: camera=(), microphone=(), geolocation=()`.
- CSP base:
  - `default-src 'self'`;
  - `script-src 'self' 'nonce-{n}'` + `ScriptSources`;
  - `style-src 'self' 'unsafe-inline'` + `StyleSources`;
  - `font-src 'self'` + `FontSources`;
  - `img-src 'self' data: blob:` + `ImgSources`;
  - `connect-src 'self' wss:` (+ `ws:` só em Development) + `ConnectSources`;
  - `frame-ancestors 'none'`;
  - `base-uri 'self'`;
  - `form-action 'self'` + `FormActions`.
- Nenhuma origem externa é fixa no código. O Google Fonts e o cdnjs que o Confirmai usa entram pela configuração do app.

**Testes obrigatórios** em `tests/Plataforma.Web.Tests`, com `WebApplicationFactory` sobre um host mínimo de teste dentro do próprio projeto, sem usar o `Sample.Web`:
- `Headers_ResponseTemOsQuatroHeadersDeSeguranca`
- `Csp_TemNonceDiferenteACadaRequisicao`
- `Csp_NonceDoHeaderIgualAoDeGetCspNonce`
- `Csp_IncluiOrigensConfiguradas`
- `Csp_SemConfiguracao_NaoTemOrigemExterna`
- `Csp_WsSoEmDevelopment`
- `Options_SemServiceName_DerrubaOBoot`
- `Options_OrigemSemHttps_DerrubaOBoot`
- `Options_OrigemComPontoEVirgula_DerrubaOBoot`
- `RateLimit_Auth_DevolveHttp429AposOLimite` (configure `PermitLimit` 2 no teste)
- `Health_Devolve200`
- `ForwardedHeaders_SemTrustAll_IgnoraXForwardedProto`
- `ForwardedHeaders_ComTrustAll_UsaXForwardedProto`
- `AuditContext_RegistradoAntesOuDepoisDoData_UsaOHttp` (duas ordens de chamada)
- `AuditContext_PreencheIpECorrelacaoDaRequisicao`
- `Otel_SemEndpoint_NaoRegistraExportador`

**Sample:** `Sample.Web` passa a chamar `builder.AddPlataformaWeb()` e `app.UsePlataformaWeb()`, com `ServiceName` no `appsettings.json`. Os testes atuais do sample continuam verdes.

**Não fazer:** cookie de idioma, Identity, páginas e layout; nenhuma origem externa fixa; nenhum `catch` mudo.

### Parte 4c -- storage (branch `task/04c-storage`)

Implemente a seção 4.5 do MANUAL, com estes detalhes fechados:
- **Pacote de imagem:** `SixLabors.ImageSharp` (versão estável mais recente). Registre a `DEC-009`: a licença Six Labors Split permite uso gratuito com receita bruta anual abaixo de US$ 1 milhão. Se isso mudar, troca-se por SkiaSharp.
- **Options** `Plataforma:Storage` (`StorageOptions`, com `ValidateOnStart`):
  - `RootPath`: obrigatório e caminho absoluto. Fora de Development, não pode estar dentro do `WebRootPath`.
  - `MaxBytes`: padrão 5242880, maior que 0.
  - `MaxImageSide`: padrão 1600, maior que 0.
- **API:**
  - `IFileStorage` com `Task<StoredFile> SaveAsync(Stream content, string contentType, string category, CancellationToken ct)`, `Task<Stream?> OpenAsync(string key, CancellationToken ct)` e `Task DeleteAsync(string key, CancellationToken ct)`.
  - `public sealed record StoredFile(string Key, string ContentType, long Size)`.
  - `AddPlataformaStorage(this IServiceCollection, IConfiguration)`.
  - `IEndpointRouteBuilder MapPublicFiles(this IEndpointRouteBuilder, string prefix, params string[] allowedCategories)`.
- **`category`:** casa com `^[a-z0-9-]{1,40}$`, senão `ArgumentException`.
- **Tipos aceitos:** só `image/jpeg`, `image/png` e `image/webp`. A checagem usa o `ImageSignatureValidator`. A extensão sai do tipo, nunca do nome do arquivo.
- **Gravação:**
  1. Lê até `MaxBytes + 1` bytes. Se passar, lança `InvalidDataException`.
  2. Confere a assinatura.
  3. Recodifica a imagem sempre, mesmo pequena. Isso remove os metadados (EXIF com GPS). Reduz se o lado maior passar de `MaxImageSide`.
  4. Grava em `{category}/{yyyy}/{MM}/{guid:N}.{ext}`.
- **Leitura e remoção:** resolvem o caminho com `Path.GetFullPath(Path.Combine(RootPath, key))` e exigem que o resultado comece com `RootPath` + separador. Senão, `OpenAsync` devolve `null` e `DeleteAsync` não faz nada, e os dois registram um warning.
- **`MapPublicFiles`:** `GET {prefix}/{**key}` serve só chaves cuja categoria (primeiro segmento) está em `allowedCategories`. Devolve 404 para o resto, com `Content-Type` do arquivo, `Cache-Control: public, max-age=31536000, immutable` e `X-Content-Type-Options: nosniff`.

**Testes obrigatórios** em `tests/Plataforma.Web.Tests`, com pasta temporária por teste:
- `Save_GeraChaveNoFormatoEsperado`
- `Save_IgnoraONomeOriginalDoArquivo` (a API nem recebe o nome; o teste confere a chave)
- `Save_AcimaDoLimite_LancaEDeixaAPastaVazia`
- `Save_AssinaturaFalsa_Lanca`
- `Save_TipoNaoPermitido_Lanca`
- `Save_CategoriaInvalida_Lanca`
- `Save_ImagemGrande_ReduzParaOLadoMaximo`
- `Save_RemoveMetadadosExif`
- `Open_PathTraversal_DevolveNull` (casos `../x`, `..\\x`, caminho absoluto e `%2e%2e/x`)
- `Delete_PathTraversal_NaoApagaNadaForaDaRaiz`
- `Options_RootPathDentroDoWebRoot_DerrubaOBootForaDeDevelopment`
- `PublicFiles_CategoriaPermitida_Devolve200ComCache`
- `PublicFiles_CategoriaNaoPermitida_Devolve404`
- `PublicFiles_PathTraversal_Devolve404`

**Aceite da 4c:** o sample grava um upload em uma pasta fora do `wwwroot`, num teste de integração.

### Modelo e revisão

As três partes estão escritas para o Haiku. O Senior revisa cada PR conferindo a lista de testes pelo nome, a ordem do pipeline e a lista de verificação do MANUAL 8.3.

## Resposta -- DQ-024

**Resolvida. A Task 4a está liberada.** O teste `Sample_RetentionAnonymizesAndPurgesLogsInPostgres` está na `main` e passa no Postgres 18 (`total: 1, failed: 0`). A suite completa tem 258 testes verdes, e nenhum código de produção mudou. A cópia local foi restaurada da versão commitada. A `Entrega Task 03` agora está registrada, e a ressalva 2 foi atendida.

Marque a DQ-024 como "respondida em COMUNICACAO.md" e comece a **parte 4a** da "Task 4 refinada", seguindo o MANUAL seção 8. Na entrega da 4a, cole o resultado da lista de verificação (MANUAL 8.3) na `### Entrega Task 04a`.

## Review Task 04a -- APROVADO

- Escopo: PR #5 (branch `chore/task03-ressalvas`), mergeado na `main` em `ee8b54d`. Testes 258 -> 261, build 0/0. A lista de verificação do MANUAL 8.3 veio completa e limpa.
- Ressalvas 3 a 7 da Task 3: todas atendidas. Os 3 testes pedidos existem com os nomes exatos. O pacote InMemory saiu.
- **Desvio aprovado:** tirar a exceção do warning da metadata foi uma boa decisão, porque a mensagem da exceção pode trazer valores da metadata.
- **Desvio aprovado:** um commit por ressalva.
- **Observação, sem ação agora:** o worker registrado no `IHostedService` e o `LogRetentionService` resolvido pelo DI são instâncias diferentes. O serviço não guarda estado, então não há efeito prático. Não mude.

**Ação do Pleno:** na linha do tempo do `PROGRESSO.md`, registre `Task 04a | PR #5 | APROVADO | 258 -> 261` e tire "Abrir o PR" das pendências do Robson.

**Parte 4b liberada.** Siga a "Parte 4b" da "Task 4 refinada" e o MANUAL seção 8. São 16 testes obrigatórios, com os nomes do plano.

## Resposta -- DQ-025

**Opção (B) aprovada.** A dúvida está certa: o `WebApplicationFactory` precisa de um ponto de entrada próprio, e o projeto de testes já tem o `Main` do Microsoft.Testing.Platform. Este texto substitui, na Parte 4b, a frase "com `WebApplicationFactory` sobre um host mínimo de teste dentro do próprio projeto".

**Como montar o host** (pacote `Microsoft.AspNetCore.TestHost`, versão estável mais recente):
- Crie `tests/Plataforma.Web.Tests/TestWebHost.cs` com `static Task<TestWebHost> CreateAsync(string environment = "Production", IDictionary<string, string?>? config = null, Action<WebApplication>? map = null)`.
- Por dentro, o método:
  1. chama `WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment })`;
  2. chama `builder.WebHost.UseTestServer()`;
  3. adiciona `config` com `AddInMemoryCollection`, sempre com `Plataforma:Web:ServiceName = "test"`, a não ser que o teste remova;
  4. chama `builder.AddPlataformaWeb()` e `builder.Build()`;
  5. chama `app.UsePlataformaWeb()` e `map?.Invoke(app)`;
  6. chama `app.MapGet("/ping", () => "ok")`;
  7. chama `await app.StartAsync()`.
- O `TestWebHost` é `IAsyncDisposable`. Ele expõe `HttpClient Client` (de `app.GetTestClient()`) e `IServiceProvider Services`.
- **`Client.BaseAddress = new Uri("https://localhost")`.** Fora de Development, o `UseHttpsRedirection` redirecionaria uma requisição `http` com 307, e os testes de header falhariam por um motivo errado.

**Detalhes dos testes que dependem disso:**
- `Options_*_DerrubaOBoot`: o `CreateAsync` lança `OptionsValidationException`, porque o `ValidateOnStart` roda no `StartAsync`. Use `Assert.ThrowsAsync`.
- `Csp_WsSoEmDevelopment`: crie dois hosts, um em `Development` e outro em `Production`. Só o primeiro tem `ws:` no `connect-src`.
- `Csp_NonceDoHeaderIgualAoDeGetCspNonce`: mapeie `/nonce`, que devolve `ctx.GetCspNonce()`, e compare com o `nonce-...` do header da mesma resposta.
- `RateLimit_Auth_DevolveHttp429AposOLimite`: mapeie `/auth-ping` com `.RequireRateLimiting(PlataformaRateLimitPolicies.Auth)` e configure `PermitLimit` 2. A terceira chamada devolve 429.
- `ForwardedHeaders_*`: use o ambiente `Development`, para o `UseHttpsRedirection` ficar fora. Mapeie `/scheme`, que devolve `ctx.Request.Scheme`. Chame com base `http://localhost` e o header `X-Forwarded-Proto: https`. Sem `TrustAllProxies`, o resultado é `http`, porque o TestServer não tem IP remoto confiável. Com `TrustAllProxies`, o resultado é `https`.
- `AuditContext_PreencheIpECorrelacaoDaRequisicao`: o TestServer não define o IP remoto. Defina `ctx.Connection.RemoteIpAddress` num middleware do próprio teste, antes do endpoint. O endpoint resolve o `IAuditContextAccessor` e devolve os dois valores.
- `Otel_SemEndpoint_NaoRegistraExportador`: confira que nenhum serviço do tipo `TracerProvider` ou `MeterProvider` foi registrado.

**Ação do Pleno no `PROGRESSO.md`:**
- A linha da DQ-025 está grudada na da DQ-024. Separe as duas.
- Na DQ-024, deixe só o status "respondida em COMUNICACAO.md".
- Marque a DQ-025 como respondida.
- Depois, siga a 4b.
