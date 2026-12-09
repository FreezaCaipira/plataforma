# PROGRESSO -- Plataforma

Mantido pelo Pleno. O Senior corrige na review. Estrutura definida no `MANUAL.md`, seção 7.4.

## 1. Estado atual

- Versão publicada dos pacotes: nenhuma.
- Última task entregue: Task 3 (`Plataforma.Data`), PR #4, mergeado na `main`, APROVADO com ressalvas. Testes 234 -> 258, build 0/0. DQ-024 resolvida. Task 4a (PR #5, ressalvas da Task 3) mergeada e APROVADA. Task 4b liberada. A tag `v0.1.0` só sai depois do print do QR no app do banco (pendência do Robson).
- PR #2 `chore(deps): xunit.v3 e actions`: mergeado na `main`, APROVADO.
- Task 2 (`Plataforma.Core`): PR #3 mergeado na `main`, APROVADO com ressalvas.
- Task 3 (`Plataforma.Data`): PR #4 mergeado, APROVADO com ressalvas. Ressalva 2 atendida. Ressalvas 3 a 7 em revisão na Task 4a.
- CI: o Robson confirmou que o passo Test do PR #2 executa os testes (DQ-016). O comando `dotnet test Plataforma.sln --no-build` fica como está.

## 2. Linha do tempo

Task NN | PR #X | data | veredito | testes antes -> depois | resumo de 1 linha

- 2026-12-08 | docs | commit de documentação direto na `main` (MANUAL, COMUNICACAO, PROGRESSO, README), commit 81944f9.
- Task 01 | PR #1 | 2026-12-08 | APROVADO com ressalvas | 0 -> 111 | Esqueleto do repo, CI e release, e `Plataforma.Pix` (PixStaticPayload, PixKeyValidator, ImageSignatureValidator).
- chore(deps) | PR #2 | 2026-12-08 | APROVADO | 111 -> 111 | xunit.v3 4.0.4 com Microsoft.Testing.Platform, actions/checkout@v7 e actions/setup-dotnet@v6.
- Task 02 | PR #3 | 2026-12-08 | APROVADO com ressalvas | 111 -> 234 | `Plataforma.Core` (i18n por provedores, idiomas por configuração, LocalUrls, DebounceDispatcher, PiiSanitizer) e `Sample.Web`.
- Task 03 | PR #4 | 2026-12-08 | APROVADO com ressalvas (ressalva 1 bloqueia a Task 4 até a DQ-024) | 234 -> 258 | `Plataforma.Data`, auditoria, retenção, migration do sample e integração Postgres por schema.
Task 04a | PR #5 | 2026-12-08 | APROVADO | 258 -> 261 | Ressalvas 3 a 7 da Task 3: warning de metadata não serializável, imagem Postgres 18 igual ao CI, worker de retenção idempotente, testes do registro em SQLite e `ValidateScopes`.

### Entrega Task 02

Title: `feat(task02): Plataforma.Core (i18n por provedores) e Sample.Web`

```
## Task 02 -- Plataforma.Core

### O que foi feito
- feat(task02): Plataforma.Core com LocalUrls (porte com teste).
- feat(task02): DebounceDispatcher portado, sem catch vazio.
- feat(task02): PiiSanitizer portado (os 2 testes de LogService ficam para a Task 3).
- feat(task02): i18n por provedores: IUiTextProvider, UiTextCatalog (imutável, valida no boot), LanguagePreferenceService com idiomas de `Plataforma:Languages`, UiTextService, AddPlataformaCore e AddUiTexts<T>.
- feat(task02): Sample.Web (Blazor SSR) com pt-BR e en-US, e Sample.Web.Tests (WebApplicationFactory).

### Build
0 Warning(s) / 0 Error(s)
(`dotnet build --no-incremental`, Debug e Release.)

### Testes
Antes: Test run summary: Passed! total: 111, failed: 0, succeeded: 111, skipped: 0
Depois: Test run summary: Passed! total: 234, failed: 0, succeeded: 234, skipped: 0
(Pix 111, Core 117, Sample.Web 6.)

### Falhas ambientais
nenhuma

### Verificação visual
Sample.Web em 390px e 1366px, em pt-BR e en-US, com Edge headless. Prints em C:\Users\FreezaTV\Desktop\prints\task02-sample-{390,1366}px-{pt-BR,en-US}.png. O sample é HTML sem estilo (o layout e o CSS entram na Task 6). Os links de idioma estão em lista.

### Desvios do plano
- Testes do `UiTextService` portados com provedores de teste no lugar das chaves do Confirmai; os três arquivos de teste viraram um só, sem repetir os casos de `FormatDateTime`. `GetStatistics` devolve idioma -> contagem (DQ-009).
- `FormatDateTime`: removi o `try/catch` genérico do original. Os padrões são constantes e o formato não falha; o catch nunca era exercitado e engolia qualquer erro.
- `PiiSanitizer`, `DebounceDispatcher` e `LocalUrls`: só mudaram namespace, comentários (XML em português) e os dois `catch` do debounce, conforme aprovado.
- `Microsoft.Extensions.*` 10.0.16 e `Microsoft.AspNetCore.Mvc.Testing` 10.0.16 (versões estáveis mais recentes).
- Props de teste compartilhadas em `build/Tests.props`: `samples/` não herda o `tests/Directory.Build.props`. Registrado como DEC-008.

### Registros no PROGRESSO.md
DEC-008 (APROVADA), DT-004, DT-005. DQ-009 a DQ-023 respondidas antes do código.

### Pendências do Robson
- Task 3 mergeada (PR #4). O primeiro commit removeu `UiTextCatalogTests.cs`.
- Continuam abertas: proteção da `main`, print do QR no app do banco e a tag `v0.1.0`.

### Arquivos principais
- src/Plataforma.Core/{UiTextCatalog,UiTextService,LanguagePreferenceService,PlataformaOptions,IUiTextProvider,PlataformaCoreServiceCollectionExtensions}.cs
- src/Plataforma.Core/{LocalUrls,DebounceDispatcher,PiiSanitizer}.cs
- tests/Plataforma.Core.Tests/*
- samples/Sample.Web, samples/Sample.Web.Tests
- build/Tests.props
```

### Task 3: resumo do Pleno e dúvidas antes do código

Entendimento: `Plataforma.Data` porta a base compartilhada de Identity, Data Protection, logs e configurações. O contexto novo será `PlataformaDbContext<TUser> : IdentityDbContext<TUser>, IDataProtectionKeyContext`, contendo apenas `Logs`, `AppSettings` e os DbSets de Identity; regras de produto e entidades do Confirmai não entram. `PlataformaUser` herda `IdentityUser` e tem `FullName` e `CreatedAt`. O acesso a dados usa `IDbContextFactory<TContext>`, inclusive no `LogService` e no `LogRetentionService`. A auditoria grava `EventType`, `EntityType`, `EntityId`, ator, contexto HTTP e metadata JSON com e-mails mascarados. A retenção anonimiza IPs após 30 dias e remove logs não financeiros após 90 dias, preservando `payment.*` e `order.*`. Os testes usam Postgres real com um schema isolado por factory. O sample precisa aplicar a migration e gravar uma auditoria.

Leitura feita: `AppDbContext`, `AppLog`, `AppSetting`, `ApplicationUser`, `LogService`, `AuditEvents`, `LogRetentionService`, `IntegrationTestWebAppFactory`, `PostgresTestBackend`, `LogService*` e `LogRetentionServiceTests` do Confirmai.

Achados:
- O `AppDbContext` do Confirmai mistura entidades de produto e regras em `SaveChanges`; nada disso será portado para o contexto base.
- O `LogRetentionService` original injeta `AppDbContext` via escopo. No shared, será adaptado para `IDbContextFactory<TContext>` conforme o padrão permanente.
- Os testes atuais usam InMemory para `LogService`, mas a Task 3 exige Postgres para integração. O teste de caracterização fixa os campos e o teste de integração grava e lê em schema isolado.
- O artefato `UiTextCatalogTests.cs` está na raiz e será removido no primeiro commit da branch da Task 3, como pediu a review.

Respostas das DQ-018 a DQ-023 incorporadas do `COMUNICACAO.md` (commit 1f1d532). A Task 3 está liberada. Decisões incorporadas: serviços usam `IPlataformaDbContextFactory`; retenção usa options configuráveis e operações em lote; o sample aplica a migration; a factory de integração fica no sample nesta task; contexto HTTP e métricas ficam desacoplados por accessor e sinks.
### Entrega Task 03

Registro feito pelo Pleno a pedido da review (ressalva 2). O PR #4 foi mergeado em `80a010d`.

```
## Task 03 -- Plataforma.Data

### O que foi feito
- chore(task03): removido o artefato `UiTextCatalogTests.cs` da raiz (review da Task 2).
- test(task03): testes de modelo, auditoria, retenção, options, registro e integração.
- feat(task03): `Plataforma.Data` com `PlataformaUser`, `PlataformaDbContext<TUser>`, `AppLog`, `AppSetting`, `IPlataformaDbContextFactory`, `LogService`, `AuditEvents` universais e `LogRetentionService`.
- feat(task03): auditoria desacoplada de ASP.NET por `IAuditContextAccessor` e `IAuditSink`; retenção configurável em `Plataforma:Data:LogRetention`, com operações em lote.
- feat(task03): `SampleDbContext`, migration `InitialCreate`, auditoria e retenção verificadas no Postgres com schema isolado por factory.
- chore(task03): CI e release com service container Postgres 18 e `PLATAFORMA_TEST_POSTGRES`.

### Build
0 Warning(s) / 0 Error(s)

### Testes
Antes: Test run summary: Passed! total: 234, failed: 0, succeeded: 234, skipped: 0
Depois: Test run summary: total: 258, failed: 0, succeeded: 258, skipped: 0
(Conferido de novo na `main` em 258 testes, com Postgres 18 local via `PLATAFORMA_TEST_POSTGRES`.)

### Falhas ambientais
A primeira execução da integração tentou Testcontainers e falhou porque o Docker não estava disponível. A execução final usou o Postgres 18 local. O CI usa o service container Postgres 18.

### Verificação visual
Sem UI nesta task.

### Desvios do plano
- A factory genérica fica para a Task 7. Esta task criou a factory mínima em `Sample.Web.Tests` (DQ-022).
- O pacote não aplica migration sozinho. O `Sample.Web` chama `MigrateAsync` (DQ-021).
- `LogService` e `LogRetentionService` não são genéricos (DQ-018).
- `AuditEvents` tem só eventos universais (DQ-019).

### Registros no PROGRESSO.md
DQ-018 a DQ-024, DT-004, DT-005, DT-006, DEC-008.

### Pendências do Robson
- Nenhuma específica da Task 3. Continuam abertas: proteção da `main`, print do QR no app do banco e a tag `v0.1.0`.

### Arquivos principais
- src/Plataforma.Data/*, tests/Plataforma.Data.Tests/*
- samples/Sample.Web/Data/*, samples/Sample.Web.Tests/{SampleDataWebAppFactory,SampleDataIntegrationTests}.cs
- .github/workflows/{ci,release}.yml
```

### Entrega Task 04a

Lista de verificação do MANUAL 8.3, rodada na branch `chore/task03-ressalvas`:

```
== build (Release)
    0 Warning(s)
    0 Error(s)
== test (Release, Postgres 18 via PLATAFORMA_TEST_POSTGRES)
Test run summary: Passed!
  total: 261
  failed: 0
  succeeded: 261
  skipped: 0
== git diff --stat origin/main...HEAD
 Directory.Packages.props                           |  1 -
 samples/Sample.Web.Tests/SampleDataWebAppFactory.cs |  5 ++-
 src/Plataforma.Data/PlataformaDataServiceCollectionExtensions.cs | 9 ++++-
 src/Plataforma.Data/Services/LogService.cs          | 11 ++++--
 tests/Plataforma.Data.Tests/CapturingLogger.cs     | 16 ++++++++
 tests/Plataforma.Data.Tests/DataRegistrationTests.cs | 44 +++++++++++++++++++++-
 tests/Plataforma.Data.Tests/LogServiceTests.cs     | 35 +++++++++++++++++
 tests/Plataforma.Data.Tests/Plataforma.Data.Tests.csproj | 1 -
 8 files changed, 114 insertions(+), 8 deletions(-)
== git grep (catch vazio, Console.Write, !important) -> sem resultados
== git ls-files --others --exclude-standard -> vazio
```

### O que foi feito
- fix(task04): metadata não serializável grava a auditoria com `MetadataJson` nulo e emite warning com o tipo da metadata e o tipo da exceção (sem conteúdo). Teste `AuditAsync_MetadataQueNaoSerializa_GravaComMetadataNulaEEmiteWarning`.
- chore(task04): imagem do Testcontainers `postgres:18-alpine`, constante comentada, igual ao `ci.yml`.
- fix(task04): warning sem a mensagem da exceção (a mensagem pode trazer valores da metadata).
- chore(task04): `AddPlataformaData` dedup do worker com `TryAddEnumerable` por tipo de implementação. Testes `AddPlataformaData_ChamadoDuasVezes_RegistraUmWorkerDeRetencao` e `AddPlataformaData_ComValidateScopes_ResolveAFactory`. `DataRegistrationTests` passa a usar SQLite e o pacote InMemory saiu. XML documenta DT-006.

### Testes
Antes: 258. Depois: 261 (+3 testes exigidos pela review).

### Desvios do plano
- Commits: o plano sugeria um único commit `chore(task04): ressalvas`. Separei por ressalva (regra de 1 assunto por commit).
- O warning passou a não incluir a exceção. O plano pedia "sem o conteúdo"; a exceção foi retirada da chamada de log por precaução.

### Registros no PROGRESSO.md
DQ-024 resolvida. DT-006 com o teste criado; a migração do Confirmai segue planejada.

### Pendências do Robson
- Nenhuma específica da 4a. Continuam abertas: proteção da `main`, print do QR no app do banco e a tag `v0.1.0`.
- Continuam abertas: proteção da `main`, print do QR no app do banco e a tag `v0.1.0`.

### Arquivos principais
- src/Plataforma.Data/Services/LogService.cs
- src/Plataforma.Data/PlataformaDataServiceCollectionExtensions.cs
- tests/Plataforma.Data.Tests/{LogServiceTests,DataRegistrationTests,CapturingLogger}.cs
- samples/Sample.Web.Tests/SampleDataWebAppFactory.cs
- Directory.Packages.props, tests/Plataforma.Data.Tests/Plataforma.Data.Tests.csproj
```
## 3. Dívidas técnicas

DT-NNN | origem (task/arquivo) | descrição | impacto | proposta | status

- DT-001 | Task 1 / Confirmai `Services/Payment` | CRÍTICA. `EventPaymentService.BuildPixStaticPayload` e `PixStaticPayloadGenerator` geram o GUI `001414br.gov.bcb.pix` (deveria ser `0014br.gov.bcb.pix`) e não têm o campo 62. O gerador está duplicado. | QR e copia-e-cola do V1 são inválidos. Usado em `Pages/Payment/EventPayment.razor:186` e `Pages/Groups/Payments.razor.cs:113`. | O Confirmai passa a usar o `Plataforma.Pix` no 1º ciclo após retomar, antes do go-live. | aberta
- DT-002 | Task 1 / `Directory.Packages.props` | Os testes usam xunit 2.9.3 (v2) com `xunit.runner.visualstudio` 4.0.2, e não o xunit.v3 4.0.4, que é a versão estável mais recente. | Foge da política 4.0. Impacto baixo: a v2 segue mantida e o runner 4.x roda a v2. | Migrar para xunit.v3 quando o bUnit e o Testcontainers estiverem em uso e a compatibilidade estiver confirmada. Decisão do Senior na review da Task 1: migrar agora. | resolvida no PR #2
- DT-003 | Task 1 (review) / `.github/workflows` | Os workflows usam `actions/checkout@v4` e `actions/setup-dotnet@v4`. | Política 4.0: usar a major estável mais recente. Impacto baixo. | Conferir a major mais recente de cada action e atualizar, junto com a DT-002. | resolvida no PR #2

- DT-004 | Task 2 / `UiTextService.FormatDateTime` | Os padrões de data só têm variações para en-US e es-ES; qualquer outro idioma ligado em `Plataforma:Languages` usa os padrões e a cultura pt-BR. | Hoje não há outro idioma, então nenhum impacto. Ligar, por exemplo, fr-FR mostraria datas em pt-BR. | Quando o primeiro idioma novo for ligado, trocar os `switch` por padrões vindos da cultura do idioma. | aberta
- DT-006 | Task 3 (review) / `DbContextFactoryAdapter` e `AddPlataformaData` | O adaptador é singleton e exige que o `IDbContextFactory<TContext>` do app também seja singleton. O Confirmai registra a factory como `Scoped`. | Na migração do Confirmai, o registro falha na validação de escopo. | Documentado no XML do `AddPlataformaData`. Teste com `ValidateScopes = true` criado na Task 4a. O que falta é a migração do Confirmai. | planejada na migração do Confirmai
- DT-005 | Task 2 / `UiTextService.Get` | Placeholders diferentes entre idiomas podem causar `FormatException` em tempo de execução quando `string.Format` recebe argumentos. | Uma tradução inconsistente pode quebrar a tela. | O guardião de paridade da Task 7 confere que os índices `{n}` de cada chave são iguais em todos os idiomas ligados. | planejada na Task 7

## 4. Dúvidas técnicas e bloqueios

DQ-NNN | task | pergunta | opções | recomendação | status

- DQ-001 | Task 1 | Caracterizar a saída atual do gerador de Pix (que tem o bug do "0014") antes de corrigir? | Caracterizar e depois corrigir; ou testes de especificação direto. | Testes de especificação direto, com vetores do BCB. | respondida em COMUNICACAO.md
- DQ-002 | Task 1 | Conjunto de caracteres, caixa e fallback na sanitização de nome e cidade. | Seguir `PixPayloadBuilder.SanitizePixText`, com ASCII `[A-Z0-9 ]`. | Maiúsculas, só `[A-Z0-9 ]`, limpar antes de cortar, cidade vazia vira BRASIL. | respondida em COMUNICACAO.md
- DQ-003 | Task 1 | Comportamento de `Build` com entradas inválidas. | Retornar vazio ou lançar exceção. | Lançar `ArgumentException` / `ArgumentOutOfRangeException`. Nunca arredondar dinheiro. | respondida em COMUNICACAO.md
- DQ-004 | Task 1 | Regras do `PixKeyValidator`. | Várias (dígitos verificadores, telefone, e-mail, EVP). | Conforme resposta do Senior, incluindo CNPJ alfanumérico. | respondida em COMUNICACAO.md
- DQ-005 | Task 1 | Estrutura de pastas e passos de CI na Task 1. | Criar todas as pastas e passos condicionados; ou só o que tem conteúdo. | Só o que tem conteúdo (DEC-003). | respondida em COMUNICACAO.md
- DQ-006 | Task 1 | Fonte dos vetores de teste do Pix. | Manual do BCB; vetores conhecidos. | Manual do BCB, parser TLV independente e fonte no comentário. | respondida em COMUNICACAO.md
- DQ-007 | Task 1 | Permissões do release e vínculo do pacote com o repo. | `packages: write` e RepositoryUrl. | Conforme resposta do Senior. | respondida em COMUNICACAO.md
- DQ-008 | Task 1 | Push direto do primeiro commit na `main`. | Direto ou via PR. | Direto, só com os quatro documentos. | respondida em COMUNICACAO.md
- DQ-009 | Task 2 | Substituir o cache `static` do `UiTextService`. | Manter o static (impede N provedores independentes e testes isolados); ou `UiTextCatalog` singleton montado dos `IUiTextProvider`, com construtor novo `UiTextService(language, catalog)`, `ClearCache` removido e `GetStatistics` devolvendo idioma→contagem. | Catálogo singleton. | respondida em COMUNICACAO.md
- DQ-010 | Task 2 | Contrato do provedor de textos. | Cada provedor exige pt-BR (senão erro no boot). Idiomas desligados são ignorados. Chave duplicada entre provedores (sem diferenciar maiúsculas, em idioma ligado) falha o boot. Chave só em en-US, sem pt-BR no mesmo provedor: erro agora, ou deixar para o guardião da Task 7. | Aceitar no Core e deixar para o guardião da Task 7. | respondida em COMUNICACAO.md
- DQ-011 | Task 2 | Formato de `Plataforma:Languages`. | Lista de códigos, validada no boot (pt-BR obrigatório, sem repetição, código válido no `CultureInfo`); ou lista de objetos {código, rótulo}. Sem configuração: só pt-BR. Rótulo via `NativeName`. `FormatDateTime` mantém os padrões atuais de en-US e es-ES. | Lista de códigos, rótulo pelo `NativeName`. | respondida em COMUNICACAO.md
- DQ-012 | Task 2 | Idioma desligado em `SetLanguage`. | Voltar para pt-BR (como idioma desconhecido hoje); ou lançar exceção. | Voltar para pt-BR. | respondida em COMUNICACAO.md
- DQ-013 | Task 2 | Assinatura do registro. | `AddPlataformaCore(IServiceCollection, IConfiguration)` com `ValidateOnStart` e construção eager do catálogo (duplicata derruba o boot); ou só `IServiceCollection` com `Action<>`. | Com `IConfiguration`. | respondida em COMUNICACAO.md
- DQ-014 | Task 2 | Forma do `Sample.Web`. | Blazor Server com SSR estático e middleware de `?lang=` só no sample, testado com `WebApplicationFactory` (Mvc.Testing 10.x); ou minimal API. | Blazor Server com SSR estático. | respondida em COMUNICACAO.md
- DQ-015 | Task 2 | Chaves nos testes portados. | Trocar as chaves do Confirmai por um provedor de teste, mantendo estrutura e asserts. O Core não traz texto próprio. | Provedor de teste. | respondida em COMUNICACAO.md
- DQ-016 | Task 2 | Resultado do passo Test do CI (`dotnet test` posicional com MTP). | Robson confirma no log do CI se os 111 testes rodaram. Se não rodaram, o primeiro commit da Task 2 usa `--solution`. | Aguardar a confirmação do Robson. | respondida pelo Robson: o log do passo Test do CI mostra o mesmo resultado da execucao local (111 testes). O comando `dotnet test Plataforma.sln --no-build` fica como esta.

- DQ-017 | processo | O `MANUAL.md` (7.1, 7.2 e a seção 8 do prompt original) manda o Pleno "responder ao Senior" e "abrir PR e responder com title/body/link", sem dizer que o canal é o repo. | Deixar como está (o Pleno entrega no chat e o Robson repassa, o que o Robson recusou); ou o Senior ajusta o MANUAL: pré-código e bloqueios vão para o `PROGRESSO.md` (DQ) com push na `main`; na entrega, o body do PR vale como resposta e o Pleno também o grava no `PROGRESSO.md`; o Senior responde no `COMUNICACAO.md`. | Ajustar o MANUAL (texto do Senior). Entre tanto, o Pleno segue a DEC-007. | respondida em COMUNICACAO.md

- DQ-018 | Task 3 | API do `LogService` e do `LogRetentionService` com contexto genérico. | (A) `LogService<TContext>`/`LogRetentionService<TContext>` com `IDbContextFactory<TContext>`; (B) serviços não genéricos usando uma interface de contexto/logs; (C) registrar uma implementação fechada no app. | Proponho serviços genéricos, com `where TContext : PlataformaDbContext<TUser>` ou uma abstração mínima que preserve `IDbContextFactory<TContext>`. | respondida em COMUNICACAO.md
- DQ-019 | Task 3 | Como tornar `AuditEvents` extensível pelo app sem colocar eventos de produto no shared. | (A) `AuditEvents` com constantes base e `IAuditEventCatalog`/provedores registrados pelo app; (B) classe parcial; (C) somente strings livres no app. | Proponho manter constantes universais no shared e expor `IAuditEventCatalog` para o app registrar seus eventos; `LogService` aceita qualquer string e não valida contra um catálogo fechado. | respondida em COMUNICACAO.md
- DQ-020 | Task 3 | Regras de retenção financeira. | Preservar exatamente os prefixos `payment.` e `order.` do Confirmai; ou tornar os prefixos configuráveis. | Preservar os prefixos nesta task e deixar configuração para uma task de options futura, sem inventar regra. | respondida em COMUNICACAO.md
- DQ-021 | Task 3 | Migration e sample da aceitação. | Adicionar `SampleDbContext : PlataformaDbContext<PlataformaUser>` e migration `InitialCreate` no `Sample.Web`; ou criar um sample separado de Data. | Adicionar o contexto e a migration no `Sample.Web`, aplicar `Database.MigrateAsync` no boot de teste e gravar uma auditoria em um endpoint/test hook. | respondida em COMUNICACAO.md
- DQ-022 | Task 3 | Infraestrutura de integração Postgres. | Factory específica de `Sample.Web.Tests` agora; ou já criar a `IntegrationTestWebAppFactory<TProgram,TContext>` genérica da Task 7. | Nesta task, criar somente a factory mínima necessária ao sample e ao schema isolado; generalizar para `Plataforma.Testing` na Task 7. | respondida em COMUNICACAO.md
- DQ-023 | Task 3 | Dependências do `LogService` que não podem entrar no `Plataforma.Data`. | Manter `IHttpContextAccessor` e `PaymentDomainMetrics`; ou separar contexto HTTP em `IAuditContextAccessor` e métricas em `IEnumerable<IAuditSink>`. | `IAuditContextAccessor` com implementação nula no Data, implementação HTTP no Web (Task 4), e sinks opcionais chamados depois da gravação, sem deixar falha do sink impedir a auditoria. | respondida em COMUNICACAO.md
- DQ-025 | Task 4b | O plano pede `WebApplicationFactory` sobre um host de teste "dentro do próprio projeto", mas o `WebApplicationFactory<TEntryPoint>` exige um ponto de entrada (`Main`) diferente do test runner. Em `Plataforma.Web.Tests`, o `Main` é gerado pelo Microsoft.Testing.Platform (`OutputType` Exe em `build/Tests.props`). | (A) Projeto separado `tests/Plataforma.Web.TestHost` (Exe, SDK Web), com `Program.cs` mínimo; os testes usam `WebApplicationFactory<Program>` daquele projeto. Acrescenta um projeto fora da estrutura da seção 4.1. (B) Sem `WebApplicationFactory`: o `Plataforma.Web.Tests` monta o host com `WebApplication.CreateBuilder` + `UseTestServer` (pacote `Microsoft.AspNetCore.TestHost`) e expõe um `HttpClient`. Dentro do próprio projeto, sem projeto novo. Desvio do texto do plano. | Recomendo (B): não cria projeto novo e cumpre "dentro do próprio projeto". Os testes são os mesmos, só muda a forma de subir o host. Preciso da sua confirmação antes de escrever os testes de HTTP. | aberta (aguarda resposta do Senior no COMUNICACAO.md)- DQ-024 | Task 3 | Teste de retenção em Postgres apareceu ausente na cópia local (ressalva 1 da review). | (A) manter o teste `Sample_RetentionAnonymizesAndPurgesLogsInPostgres` e tratar a ausência como erro de cópia local; (B) remover o teste e cobrir só com SQLite (não recomendado: SQLite não prova a tradução da lista de prefixos em SQL). | Opção A. O teste está restaurado do commit e passa no Postgres. Pergunta: com essa evidência, confirmo o bloqueio resolvido e a Task 4a pode começar? | aberta resolvida pela resposta do Senior no COMUNICACAO.md (commit 2dd1868). Task 4a liberada.
  - O que estava fazendo: conferindo a ressalva 1 da review da Task 3 antes de abrir a Task 4.
  - O que tentei: `git status` e `git diff` na cópia local mostraram `SampleDataIntegrationTests.cs` sem o teste de retenção. O mesmo arquivo tem o teste no commit `72b2afa` e na `main` (`80a010d`). Não removi o teste de propósito e não sei dizer como a cópia local ficou sem ele. Restaurei com `git checkout -- samples/Sample.Web.Tests/SampleDataIntegrationTests.cs`, que é a versão commitada. Não houve alteração no código de produção.
  - Saída literal no Postgres 18 local (`PLATAFORMA_TEST_POSTGRES`), com o teste restaurado:
    - `dotnet test samples\Sample.Web.Tests\Sample.Web.Tests.csproj --no-build --filter "FullyQualifiedName~Sample_RetentionAnonymizesAndPurgesLogsInPostgres"` -> `total: 1`, `failed: 0`, `succeeded: 1`.
    - Classe `SampleDataIntegrationTests` (2 testes) -> `total: 2`, `failed: 0`, `succeeded: 2`.
  - Suite completa na `main`, depois do restauro: `Test run summary` com `total: 258`, `failed: 0`, `succeeded: 258`, `skipped: 0`. Build Release: `0 Warning(s)` / `0 Error(s)`.
  - Não comecei a Task 4a. Aguardo a resposta à DQ-024.
### Task 2: resumo do Pleno e achados da leitura (antes de qualquer código)

Entendimento: o `Plataforma.Core` não referencia outro pacote Plataforma e usa só `Microsoft.Extensions.*`. Porta `UiTextService`, `LanguagePreferenceService`, `PiiSanitizer`, `LocalUrls` e `DebounceDispatcher`, com os mesmos nomes e o mesmo uso (`@Ui["X.Y"]`, `_ui.Get`, indexador, `FormatDateTime`, `ContainsKey`, `GetAllKeys`). Cada pacote e cada app registra seus textos com `AddUiTexts<TProvider>()`. Os idiomas ligados vêm de `Plataforma:Languages`, com pt-BR como base. O `Sample.Web` mostra o mesmo texto em pt-BR e en-US. TDD: caracterização primeiro no código portado, teste primeiro no código novo.

Achados:
- O `UiTextService` atual ignora chave duplicada com `Debug.WriteLine` e descarta o provedor inteiro que não tem pt-BR. Passa a ser erro no boot.
- `BaseTexts` é infraestrutura sem uso e não será portada. Os textos de produto (`AdminTexts`, `GroupTexts` etc.) ficam no Confirmai.
- O `DebounceDispatcher` tem dois `catch` vazios (`TaskCanceledException` e `ObjectDisposedException`), que a regra 3 proíbe. Proposta: `catch (...) { return; }`, com o mesmo comportamento, depois do teste de caracterização. Não é uma DQ: é o jeito de portar sem violar a regra. O Senior pode vetar.
- O `PiiSanitizerTests` do Confirmai tem 2 testes de `LogService`. Eles vão para a Task 3 (Data), não para a Task 2.
- O `I18nKeyParityTests` é da Task 7. O guardião de lá só verifica os idiomas ligados.

Respostas do Senior (COMUNICACAO.md, "Respostas -- Task 2", commit 93bd093) incorporadas ao plano da Task 2:
- DQ-010 mudou em relação à minha recomendação: chave órfã (existe num idioma ligado e não existe em pt-BR no mesmo provedor) também derruba o boot. Tradução faltando continua sendo só guardião da Task 7. Sem exigir prefixo de domínio nas chaves. Chave inexistente em tempo de execução mantém o comportamento atual do Confirmai, fixado com teste de caracterização.
- DQ-009: `UiTextCatalog` singleton imutável (`FrozenDictionary`), montado de `IEnumerable<IUiTextProvider>`.
- DQ-013: o catálogo não é montado dentro do `AddPlataformaCore`. Singleton lazy e um `IHostedService` (`UiTextCatalogStartupValidator`) que resolve o catálogo no `StartAsync` e derruba o host. As options de `Languages` usam `ValidateOnStart`. Testes unitários usam o builder do catálogo direto.
- Debounce: `catch (TaskCanceledException) { return; }` e `catch (ObjectDisposedException) { return; }`, cada um com comentário de uma linha. Teste de caracterização antes.
- DQ-016 foi respondida pelo Robson: o log do CI mostra os mesmos 111 testes da execução local; o comando posicional permanece.

## 5. Decisões

DEC-NNN | data | decisão | motivo | quem decidiu

- DEC-001 | 2026-12-08 | .NET 10 LTS, pela política da seção 4.0 do `MANUAL.md`. | Sempre a LTS mais recente. STS não é usada. | Senior / Robson
- DEC-002 | 2026-12-08 | Todos os pacotes NuGet têm a mesma versão, calculada pelo MinVer a partir da tag `vX.Y.Z`. | Evita matriz de compatibilidade entre pacotes. | Senior / Robson
- DEC-003 | 2026-12-08 | O CI começa só com build, test e pack do .NET. Cada task adiciona o passo da pasta que criar (Go, template etc.). | YAGNI. | Senior

- DEC-004 | 2026-12-08 | O campo 01 do payload (point of initiation) é emitido com `11` (estático reutilizável). | O Senior listou a tag 01 entre as conferidas pelo parser, sem definir o valor. O QR é estático e pode ser lido mais de uma vez. O `PixPayloadBuilder` legado usa `12` (uso único). | Pleno. APROVADA pelo Senior na review da Task 1.
- DEC-005 | 2026-12-08 | O `nuget.config` usa `packageSourceMapping`: `Plataforma.*` vem do GitHub Packages e o resto vem do nuget.org. | Sem isso o restore consulta o GitHub, que exige credencial, para todo pacote e falha sem token. | Pleno. APROVADA pelo Senior na review da Task 1.
- DEC-008 | 2026-12-08 | As configurações de projeto de teste (xunit.v3, `OutputType` Exe, `Using Xunit`) ficam em `build/Tests.props`, importado por `tests/Directory.Build.props` e por `samples/Sample.Web.Tests/Directory.Build.props`. | `samples/Sample.Web.Tests` não está sob `tests/` e não herdava a configuração. Evita duplicar o conteúdo. | Pleno. APROVADA pelo Senior na review da Task 2.
- DEC-007 | 2026-12-08 | Canal de comunicação Pleno <-> Senior é o repo. O Pleno registra dúvidas, bloqueios, resumos e entregas no `PROGRESSO.md` e faz push. O Senior responde no `COMUNICACAO.md`. O Senior não monitora o repo: em cada marco, o Pleno manda ao Robson um aviso curto, e o Robson chama o Senior para ler o repo. Na entrega, o Pleno manda ao Robson o title, o body em bloco de código e o link de criação do PR; o Robson abre o PR. O conteúdo completo fica nos arquivos, não só no chat. | Erro do Pleno na Task 2: disse ao Robson que ele precisava colar texto para o Senior. Corrigido pelo registro das DQ-009 a DQ-016 e do resumo no `PROGRESSO.md`. APROVADA pelo Senior na review da Task 2, conforme MANUAL 7.0 e 7.1.
- DEC-006 | 2026-12-08 | O `global.json` opta pelo Microsoft.Testing.Platform (`"test": {"runner": "Microsoft.Testing.Platform"}`). Os projetos de teste usam `xunit.v3` com `OutputType` Exe, sem `Microsoft.NET.Test.Sdk` nem `xunit.runner.visualstudio`. | O .NET 10 SDK recusa o alvo VSTest com o xunit.v3 (erro do Microsoft.Testing.Platform.MSBuild). A saída final do `dotnet test` passa a ser o bloco `Test run summary` (total, failed, succeeded), e não a linha `Failed: N, Passed: N, Total: N`. | Pleno, para a DT-002. APROVADA pelo Senior na review do chore(deps).

## 6. Pendências do Robson

- [ ] Ativar a proteção da branch `main` (exigir PR e CI verde). O primeiro push já foi feito.
- [ ] Só depois do print do QR no app do banco (item abaixo), criar a tag: `git tag v0.1.0 && git push origin v0.1.0`. O `release.yml` publica o `Plataforma.Pix`.
- [ ] Na primeira publicação, conferir no GitHub Packages que o pacote ficou ligado ao repo `plataforma`.
- [ ] Ler o QR de demonstração (`C:\Users\FreezaTV\Desktop\prints\qr-pix-joao-maria-demo.png`) no app do banco, ou gerar um com a chave real, e anexar o print ao PR.
