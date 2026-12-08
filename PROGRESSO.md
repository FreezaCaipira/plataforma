# PROGRESSO -- Plataforma

Mantido pelo Pleno. O Senior corrige na review. Estrutura definida no `MANUAL.md`, seção 7.4.

## 1. Estado atual

- Versão publicada dos pacotes: nenhuma.
- Última task entregue: Task 1 (PR #1, mergeado na `main`, APROVADO com ressalvas). O pacote `Plataforma.Pix` está pronto. A tag `v0.1.0` só sai depois do print do QR no app do banco (pendência do Robson).
- PR #2 `chore(deps): xunit.v3 e actions`: mergeado na `main`, APROVADO.
- Task 2 (`Plataforma.Core`): entregue na branch `task/02-core`, PR aberto pelo Robson, aguardando review. Detalhes em "Entrega Task 02" (seção 2).
- CI: o Robson confirmou que o passo Test do PR #2 executa os testes (DQ-016). O comando `dotnet test Plataforma.sln --no-build` fica como está.

## 2. Linha do tempo

Task NN | PR #X | data | veredito | testes antes -> depois | resumo de 1 linha

- 2026-12-08 | docs | commit de documentação direto na `main` (MANUAL, COMUNICACAO, PROGRESSO, README), commit 81944f9.
- Task 01 | PR #1 | 2026-12-08 | APROVADO com ressalvas | 0 -> 111 | Esqueleto do repo, CI e release, e `Plataforma.Pix` (PixStaticPayload, PixKeyValidator, ImageSignatureValidator).
- chore(deps) | PR #2 | 2026-12-08 | APROVADO | 111 -> 111 | xunit.v3 4.0.4 com Microsoft.Testing.Platform, actions/checkout@v7 e actions/setup-dotnet@v6.
- Task 02 | PR (a abrir) | 2026-12-08 | aguardando review | 111 -> 234 | `Plataforma.Core` (i18n por provedores, idiomas por configuração, LocalUrls, DebounceDispatcher, PiiSanitizer) e `Sample.Web`.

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
DEC-008, DT-004. DQ-009 a DQ-017 respondidas antes do código.

### Pendências do Robson
- Abrir o PR e conferir o CI.
- Continuam abertas: proteção da `main`, print do QR no app do banco e a tag `v0.1.0`.

### Arquivos principais
- src/Plataforma.Core/{UiTextCatalog,UiTextService,LanguagePreferenceService,PlataformaOptions,IUiTextProvider,PlataformaCoreServiceCollectionExtensions}.cs
- src/Plataforma.Core/{LocalUrls,DebounceDispatcher,PiiSanitizer}.cs
- tests/Plataforma.Core.Tests/*
- samples/Sample.Web, samples/Sample.Web.Tests
- build/Tests.props
```

## 3. Dívidas técnicas

DT-NNN | origem (task/arquivo) | descrição | impacto | proposta | status

- DT-001 | Task 1 / Confirmai `Services/Payment` | CRÍTICA. `EventPaymentService.BuildPixStaticPayload` e `PixStaticPayloadGenerator` geram o GUI `001414br.gov.bcb.pix` (deveria ser `0014br.gov.bcb.pix`) e não têm o campo 62. O gerador está duplicado. | QR e copia-e-cola do V1 são inválidos. Usado em `Pages/Payment/EventPayment.razor:186` e `Pages/Groups/Payments.razor.cs:113`. | O Confirmai passa a usar o `Plataforma.Pix` no 1º ciclo após retomar, antes do go-live. | aberta
- DT-002 | Task 1 / `Directory.Packages.props` | Os testes usam xunit 2.9.3 (v2) com `xunit.runner.visualstudio` 4.0.2, e não o xunit.v3 4.0.4, que é a versão estável mais recente. | Foge da política 4.0. Impacto baixo: a v2 segue mantida e o runner 4.x roda a v2. | Migrar para xunit.v3 quando o bUnit e o Testcontainers estiverem em uso e a compatibilidade estiver confirmada. Decisão do Senior na review da Task 1: migrar agora. | resolvida no PR #2
- DT-003 | Task 1 (review) / `.github/workflows` | Os workflows usam `actions/checkout@v4` e `actions/setup-dotnet@v4`. | Política 4.0: usar a major estável mais recente. Impacto baixo. | Conferir a major mais recente de cada action e atualizar, junto com a DT-002. | resolvida no PR #2

- DT-004 | Task 2 / `UiTextService.FormatDateTime` | Os padrões de data só têm variações para en-US e es-ES; qualquer outro idioma ligado em `Plataforma:Languages` usa os padrões e a cultura pt-BR. | Hoje não há outro idioma, então nenhum impacto. Ligar, por exemplo, fr-FR mostraria datas em pt-BR. | Quando o primeiro idioma novo for ligado, trocar os `switch` por padrões vindos da cultura do idioma. | aberta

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
- DQ-016 segue aberta (Robson). Evidência que levantei pela API pública do GitHub: nos runs do PR #2 (23b73cd) e do merge (ce7636c) o passo Test terminou com sucesso em 2 s, parecido com a execução local dos 111 testes (2,7 s). O MTP sai com erro quando nenhum teste roda. Não consegui ler o log (a API pede autenticação). Não é a confirmação que o Senior pediu.

## 5. Decisões

DEC-NNN | data | decisão | motivo | quem decidiu

- DEC-001 | 2026-12-08 | .NET 10 LTS, pela política da seção 4.0 do `MANUAL.md`. | Sempre a LTS mais recente. STS não é usada. | Senior / Robson
- DEC-002 | 2026-12-08 | Todos os pacotes NuGet têm a mesma versão, calculada pelo MinVer a partir da tag `vX.Y.Z`. | Evita matriz de compatibilidade entre pacotes. | Senior / Robson
- DEC-003 | 2026-12-08 | O CI começa só com build, test e pack do .NET. Cada task adiciona o passo da pasta que criar (Go, template etc.). | YAGNI. | Senior

- DEC-004 | 2026-12-08 | O campo 01 do payload (point of initiation) é emitido com `11` (estático reutilizável). | O Senior listou a tag 01 entre as conferidas pelo parser, sem definir o valor. O QR é estático e pode ser lido mais de uma vez. O `PixPayloadBuilder` legado usa `12` (uso único). | Pleno. APROVADA pelo Senior na review da Task 1.
- DEC-005 | 2026-12-08 | O `nuget.config` usa `packageSourceMapping`: `Plataforma.*` vem do GitHub Packages e o resto vem do nuget.org. | Sem isso o restore consulta o GitHub, que exige credencial, para todo pacote e falha sem token. | Pleno. APROVADA pelo Senior na review da Task 1.
- DEC-008 | 2026-12-08 | As configurações de projeto de teste (xunit.v3, `OutputType` Exe, `Using Xunit`) ficam em `build/Tests.props`, importado por `tests/Directory.Build.props` e por `samples/Sample.Web.Tests/Directory.Build.props`. | `samples/Sample.Web.Tests` não está sob `tests/` e não herdava a configuração. Evita duplicar o conteúdo. | Pleno, a confirmar na review
- DEC-007 | 2026-12-08 | Canal de comunicação Pleno <-> Senior é o repo. O Pleno registra dúvidas, bloqueios, resumos e entregas em `PROGRESSO.md` (e, na entrega, no PR) e faz push na `main`. O Senior vê os arquivos alterados automaticamente e responde no `COMUNICACAO.md`. O Pleno não pede ao Robson para colar texto nem para avisar o Senior. O Pleno também informa o Robson no chat a cada marco (dúvida aberta, bloqueio, PR aberto, task parada esperando review), com um resumo curto e o link do PR. Na entrega de uma task, o Pleno manda ao Robson no chat o title e o body do PR em blocos de código, para ele colar no GitHub (o Pleno não abre o PR), além de gravar o mesmo body em "Entrega Task NN" neste arquivo. Esse aviso ao Robson é só para ele acompanhar: a comunicação com o Senior acontece pelos arquivos, e o conteúdo completo nunca fica só no chat. | Erro do Pleno registrado: na Task 2 o resumo e as dúvidas ficaram só no chat, sem registro no repo, e o Pleno disse ao Robson que ele precisava colar o texto para o Senior. Isso contradiz o fluxo, que existe para o Robson não repassar mensagens. Corrigido no commit 44f9601 (DQ-009 a DQ-016 e resumo no PROGRESSO). O MANUAL 7.1 e 7.2 ainda dizem "responda ao Senior" (chat): ajuste pedido na DQ-017. | Robson (alinhamento), registrado pelo Pleno. APROVADA pelo Senior, com a correção da DQ-017: o Senior não vê os arquivos automaticamente. A cada marco o Pleno manda ao Robson um aviso curto no chat (ID ou link do PR), o Robson chama o Senior com uma frase, e o Senior lê o repo. Ver MANUAL 7.0.
- DEC-006 | 2026-12-08 | O `global.json` opta pelo Microsoft.Testing.Platform (`"test": {"runner": "Microsoft.Testing.Platform"}`). Os projetos de teste usam `xunit.v3` com `OutputType` Exe, sem `Microsoft.NET.Test.Sdk` nem `xunit.runner.visualstudio`. | O .NET 10 SDK recusa o alvo VSTest com o xunit.v3 (erro do Microsoft.Testing.Platform.MSBuild). A saída final do `dotnet test` passa a ser o bloco `Test run summary` (total, failed, succeeded), e não a linha `Failed: N, Passed: N, Total: N`. | Pleno, para a DT-002. APROVADA pelo Senior na review do chore(deps).

## 6. Pendências do Robson

- [ ] Ativar a proteção da branch `main` (exigir PR e CI verde). O primeiro push já foi feito.
- [ ] Só depois do print do QR no app do banco (item abaixo), criar a tag: `git tag v0.1.0 && git push origin v0.1.0`. O `release.yml` publica o `Plataforma.Pix`.
- [ ] Na primeira publicação, conferir no GitHub Packages que o pacote ficou ligado ao repo `plataforma`.
- [ ] Ler o QR de demonstração (`C:\Users\FreezaTV\Desktop\prints\qr-pix-joao-maria-demo.png`) no app do banco, ou gerar um com a chave real, e anexar o print ao PR.
