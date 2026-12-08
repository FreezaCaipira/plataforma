# MANUAL -- Plataforma

Escrito pelo Senior. Muda pouco. O plano de cada task e as reviews ficam em `COMUNICACAO.md`. O estado vivo fica em `PROGRESSO.md`.

## 0. Quem é quem

- **Robson**: dono do produto. Decide regra de negócio, cria os repos no GitHub, cuida das credenciais e do EasyPanel, e faz o merge dos PRs.
- **Senior**: planeja, orienta e revisa. Escreve só o `MANUAL.md` e o `COMUNICACAO.md`, com commit direto na `main`, e nunca mexe em código. Não roda a suite completa.
- **Pleno**: executa. Escreve código e testes com TDD, roda o build e a suite completa, entrega 1 PR por task com os números e mantém o `PROGRESSO.md` em dia.

O modelo de trabalho vem do Confirmai `WORK_PLAN.md` (seções "Deveres do Senior x Deveres do Pleno", "Manual do Pleno" e "Regras para o Pleno (OBRIGATORIO)"). Tudo o que vale lá vale aqui, com as adaptações deste manual. **Exceção:** a regra 20 do Confirmai (tudo num único documento) não vale aqui. Este repo usa três documentos (seção 1.1).

## 1. Contexto

O Confirmai (`c:\Users\FreezaTV\Documents\Dev\Confirmai`) está **PAUSADO** até o Robson aquecer um chip de WhatsApp. **Não modifique nada no repo Confirmai** até a Task 17. Use o repo apenas para ler e copiar código.

O repo `plataforma` (https://github.com/FreezaCaipira/plataforma) é o "shared". Ele terá:

- **Pacotes NuGet** no GitHub Packages, todos com a mesma versão: `Plataforma.Core`, `Plataforma.Data`, `Plataforma.Web` (RCL), `Plataforma.Pix`, `Plataforma.Testing` e `Plataforma.WhatsApp.Client`.
- **Serviço** `services/whatsapp-gateway`, em Go com whatsmeow. Atende vários projetos com 1 chip.
- **Template** `dotnet new plataforma-app` e o app **portfólio** (`apps/portfolio`).

Cada produto fica num repo próprio e consome os pacotes. O primeiro produto é o **casamento**:

- a lista de presentes é só opções de Pix, sem limite e sem reserva;
- o convidado entra com Google, paga por Pix estático direto aos noivos e deixa uma mensagem;
- os noivos confirmam no painel.

**Regra de ouro:** o shared não tem nenhuma regra de produto. Grupos, partidas, presentes e anúncios ficam no repo de cada produto.

### 1.1 Documentos do repo `plataforma`

| Arquivo | Quem escreve | Conteúdo |
|---|---|---|
| `MANUAL.md` | Senior | Papéis, deveres, regras, padrões técnicos (seção 4), definição de pronto e formato de resposta. Muda pouco. |
| `COMUNICACAO.md` | Senior | Plano de cada task (seção 6 do plano), reviews (`## Review Task NN -- APROVADO / APROVADO com ressalva / REPROVADO`) e respostas às dúvidas, sempre citando o ID `DQ-NNN`. |
| `PROGRESSO.md` | Pleno (o Senior corrige na review) | Estado atual, linha do tempo, dívidas técnicas, dúvidas técnicas, decisões e pendências do Robson (estrutura na seção 7.4). |

O `README.md` descreve o repo para quem chega. Os únicos outros `.md` permitidos são `docs/novo-app.md` e `docs/whatsapp-runbook.md`.

## 2. Leitura obrigatória

**Antes de qualquer task:**

1. No Confirmai, o `WORK_PLAN.md`, estas seções:
   - "Deveres do Senior x Deveres do Pleno"
   - "Manual do Pleno"
   - "Regras de Comunicacao Senior <-> Pleno"
   - "Regras para o Pleno (OBRIGATORIO)" (regras 1 a 28)
   - "CSS Vars Permitidas"
   - "Comandos de Validacao Completos"
2. No Confirmai, `CONTRIBUTING.md` e `README.md`.
3. Este manual inteiro.

**A cada task nova:** `MANUAL.md` (se mudou), a task em `COMUNICACAO.md`, a última review, e o "Estado atual" e as `DQ` abertas no `PROGRESSO.md`. Do Confirmai, leia apenas os arquivos listados na task.

## 3. Deveres do Pleno

1. Executar **uma task por vez, na ordem**, em uma branch `task/NN-nome`, com 1 assunto por commit e TDD:
   - em código portado, o teste de caracterização vem antes e fixa o comportamento atual;
   - em código novo, o teste vem primeiro.
2. Rodar `dotnet build --no-incremental` com **0 warning e 0 erro** (`TreatWarningsAsErrors` está ligado).
3. Rodar a **suite completa** (`dotnet test`) e, nas tasks com Go, também `go test ./...`. Classificar qualquer falha. Falha que não for ambiental impede abrir o PR.
4. Verificar visualmente toda mudança de interface, em 390px e em 1366px, e listar as telas no PR.
5. Aplicar i18n em todo texto visível: nada de string fixa em `.razor` nem em mensagem de service.
6. Manter o `PROGRESSO.md` em dia: linha do tempo, dívidas técnicas que criou ou encontrou, dúvidas, bloqueios e decisões tomadas dentro do que o plano permitiu. **Não conserte nada fora do escopo da task.**
7. Se um passo exigir decidir uma regra de negócio ou de arquitetura que o plano não define, **PARE**, abra uma `DQ-NNN` e responda no formato da seção 7.2.
8. **Terminou a task: abra o PR e PARE.** A próxima só começa depois da review no `COMUNICACAO.md`.

**Não faça:**

- mexer no Confirmai antes da Task 17;
- colocar regra de produto no shared;
- adicionar feature que não está no plano;
- `!important`, cor fixa em CSS isolado, `var()` com fallback, `Console.Write` ou `catch` vazio;
- commitar credencial;
- fazer push direto na `main` com código. Mudanças só no `PROGRESSO.md`, entre tasks, podem ir direto para a `main`.

## 4. Padrões técnicos do repo `plataforma`

### 4.0 Política de versões (regra permanente)

- **.NET: sempre a LTS mais recente.** Hoje é o .NET 10 (`net10.0`, SDK fixado no `global.json`). Quando sair uma LTS nova, a plataforma migra em até 3 meses, e cada app migra antes de consumir a versão nova dos pacotes. As versões STS não são usadas.
- **Pacotes NuGet de terceiros:** a versão estável mais recente compatível com a LTS, centralizada no `Directory.Packages.props`. Atualizações ficam numa task ou em um PR próprio, nunca misturadas com feature.
- **Go:** a versão estável mais recente, no `go.mod` e na imagem do Dockerfile.
- **Postgres:** a major mais recente suportada pelo EasyPanel.
- Atualização de versão pendente é registrada como dívida técnica no `PROGRESSO.md`.

### 4.1 Estrutura

```
plataforma/
  README.md  MANUAL.md  COMUNICACAO.md  PROGRESSO.md
  global.json              # SDK .NET 10 (LTS)
  Directory.Build.props    # net10.0, Nullable, ImplicitUsings, TreatWarningsAsErrors, MinVer
  Directory.Packages.props # Central Package Management
  nuget.config             # nuget.org + GitHub Packages (FreezaCaipira)
  Plataforma.sln
  src/        Plataforma.Core | .Data | .Web | .Pix | .Testing | .WhatsApp.Client
  tests/      Plataforma.<X>.Tests (um por pacote)
  samples/    Sample.Web + Sample.Web.Tests (app que usa os pacotes; host dos testes de integração)
  templates/  plataforma-app (+ .template.config/template.json) -> pacote Plataforma.Templates
  apps/       portfolio
  services/   whatsapp-gateway (Go)
  docs/       novo-app.md, whatsapp-runbook.md
  .github/workflows/ ci.yml (PR e main), release.yml (tag v*)
```

Cada pasta só existe quando tem conteúdo. Cada task cria as suas (DEC-003).

### 4.2 Convenções dos pacotes

- Namespace raiz `Plataforma.<Pacote>`. O `PackageId` é o mesmo nome.
- **Todos os pacotes têm a mesma versão.** O MinVer calcula a versão a partir da tag `vX.Y.Z`.
- Cada pacote expõe **uma** extensão de registro, no namespace `Microsoft.Extensions.DependencyInjection`:
  - `AddPlataformaCore`, `AddPlataformaData<TContext,TUser>`, `AddPlataformaWeb`, `AddPlataformaIdentity<TUser,TContext>`, `AddPlataformaStorage` e `AddPlataformaWhatsApp`;
  - mais `UsePlataformaWeb` no `WebApplication`.
- As options usam `AddOptions<T>().Bind(...).Validate(...).ValidateOnStart()`. Configuração errada derruba o boot, com mensagem clara.
- Tudo é `internal` por padrão. A API pública tem comentário XML.
- **Nenhum pacote referencia outro "para cima".** As dependências permitidas são:
  - Core: nenhuma;
  - Data → Core;
  - Web → Core e Data;
  - Pix: nenhuma;
  - Testing → Web e Data;
  - WhatsApp.Client → Core.
- Acesso a dados sempre por `IDbContextFactory<TContext>`. Consultas só de leitura usam `AsNoTracking`. Nada de sync-over-async.
- **Nenhuma regra no `SaveChanges` do DbContext base.**
- Testes usam xUnit, Moq, bUnit (componentes) e Testcontainers.PostgreSql (integração). O CI tem um service container Postgres.
- Para CSS, valem as regras do Confirmai: mobile-first, breakpoint único de 768px e tokens CSS.

### 4.3 CI e release

- `ci.yml`:
  - `dotnet build`, `dotnet test` e `dotnet pack` (só valida, não publica);
  - `go test ./...` em `services/whatsapp-gateway`;
  - a partir da Task 8, gera um app pelo template e roda o build e os testes dele.
  - Cada task adiciona o próprio passo de CI quando cria a pasta (DEC-003).
- `release.yml`: na tag `v*`, faz `dotnet pack` e `dotnet nuget push` para `https://nuget.pkg.github.com/FreezaCaipira/index.json` usando o `GITHUB_TOKEN`, com `permissions: contents: read, packages: write`.
- Os apps consumidores usam `ARG NUGET_TOKEN` **apenas no estágio de build** do Dockerfile, para o restore. O token não pode aparecer na imagem final.

### 4.4 i18n (Plataforma.Core)

- Preserve o uso `@Ui["Dominio.Chave"]` e `_ui.Get("...")`, para que o código portado compile sem mudança.
- Cada pacote e cada app registra seus textos com `AddUiTexts<TProvider>()`. Não pode existir merge fixo de domínios, como acontece hoje no `UiTextService` do Confirmai.
- Os idiomas ligados vêm da configuração (`Plataforma:Languages`), com pt-BR como base. O guardião de paridade verifica só os idiomas ligados.

### 4.5 Storage (Plataforma.Web)

- Contrato:
  - `IFileStorage.SaveAsync(stream, contentType, category, ct)` retorna `StoredFile(Key, ContentType, Size)`;
  - `OpenAsync(key)`;
  - `DeleteAsync(key)`.
- `DiskFileStorage` grava em `Storage:RootPath`. Em produção é `/data/uploads`, um volume do EasyPanel. **Nunca grave dentro do `wwwroot`.**
- A chave tem o formato `{category}/{yyyy}/{MM}/{guid}.{ext}` e é gerada pelo sistema. O nome original do arquivo é ignorado.
- Antes de abrir qualquer arquivo, valide que o caminho resolvido continua dentro do `RootPath` (proteção contra path traversal).
- Na gravação:
  - conferir o tamanho máximo (`Storage:MaxBytes`, padrão 5 MB);
  - conferir a assinatura do arquivo com o `ImageSignatureValidator` do `Plataforma.Pix`;
  - reduzir imagens grandes (lado maior de até 1600px).
- O pacote só oferece o helper `MapPublicFiles(prefix, allowedCategories)`. **Arquivos privados**, como comprovantes, são servidos por um endpoint do app que faz a própria checagem de autorização.

### 4.6 Gateway de WhatsApp (Go)

- **Banco:** Postgres próprio. O sqlstore do whatsmeow usa dialect `postgres`, e as tabelas próprias levam o prefixo `gw_`, com migrations em SQL embutido e tabela de versão.
- **Tabelas:**
  - `gw_tenants`: id uuid, name, `api_key_prefix` (8 caracteres), `api_key_hash` (sha256), `session_id`, created_at, revoked_at;
  - `gw_allowlist`: tenant_id, jid, created_at, com PK composta;
  - `gw_sessions`: id, label, device_jid (preenchido depois do pareamento), created_at;
  - `gw_idempotency`: tenant_id, key, message_id, created_at, com PK `(tenant_id, key)` e limpeza depois de 7 dias.
- **Sessões:** várias por processo, usando `GetAllDevices`, `NewDevice` e `GetDevice`. **Não use `GetFirstDevice`.**
- **API key:** 32 bytes aleatórios em base64url, mostrada **uma única vez** quando é criada. A busca é pelo prefixo e a comparação do hash é em tempo constante.
- **Admin:** header `Authorization: Bearer $GATEWAY_ADMIN_TOKEN`. Endpoints:
  - `POST /admin/tenants`, que retorna a key;
  - `POST /admin/tenants/{id}/rotate-key` e `DELETE /admin/tenants/{id}` (revoga);
  - `PUT` e `DELETE /admin/tenants/{id}/allowlist/{jid}`;
  - `POST /admin/sessions`;
  - `GET /admin/sessions`, com status `connected` e `loggedIn`;
  - `GET /admin/sessions/{id}/qr` (PNG);
  - `POST /admin/sessions/{id}/pair-code`, com body `{phone}`, que retorna `{code}`. Gere o código logo depois de conectar, porque a janela é de cerca de 160 segundos;
  - `DELETE /admin/sessions/{id}` (logout).
  - Pareamento **nunca** exige reiniciar o processo.
- **Projeto:** header `Authorization: Bearer <api key do projeto>`. Endpoints:
  - `POST /v1/messages/group-text`, com body `{jid, text, idempotencyKey}`. Respostas: 200 com `{messageId, duplicate}`; 400 para JID ou texto inválido; 401; 403 para JID fora da allowlist **daquele projeto**; 409 quando a sessão não está logada; 429 com `Retry-After`; 502 quando o envio falha;
  - `GET /v1/groups`, que retorna os grupos da sessão do projeto;
  - `GET /v1/health`.
- **Limite de vazão por sessão:** intervalo mínimo de 2 a 5 segundos com variação aleatória, configurável por variável de ambiente. Se a espera passar de 10 segundos, responder 429.
- **Nunca registre o texto da mensagem em log e nunca o devolva em resposta de erro.**

### 4.7 Casamento (repo `casamento`, gerado pelo template)

- **Entidades:**
  - `Wedding`: Id, Slug único (`^[a-z0-9-]{3,60}$`), PartnerName1, PartnerName2, EventDate, VenueText, Story, CoverImageKey, PixKey, PixReceiverName, PixCity, IsPublished, CreatedAt;
  - `WeddingOwner`: WeddingId, UserId;
  - `Gift`: Id, WeddingId, Title, Description, ImageKey, Amount, SortOrder, IsActive;
  - `GiftContribution`: Id, WeddingId, GiftId, GuestUserId, **Amount** (cópia do valor do presente no momento em que foi dado), Message (até 500 caracteres), ProofKey (opcional), Status (`Pending`, `Confirmed` ou `Rejected`), CreatedAt, ReviewedAt, ReviewedByUserId.
- **Rotas:**
  - `/`: apresentação simples do produto;
  - `/c/{slug}`: página pública, acessível sem login;
  - `/c/{slug}/presente/{giftId}`: exige login e mostra o QR, o copia-e-cola, o botão "presenteei", a mensagem e o comprovante;
  - `/meu-casamento`: só para os donos. Tem os dados do casamento, os presentes e as contribuições.
- **Autorização sempre no service**, nunca só na interface (lição do C46 1.1).
- Toda alteração dos donos e toda confirmação ou rejeição geram auditoria.
- **Pix:** o QR é gerado pelo `Plataforma.Pix`, com a chave do casal, o PixReceiverName e o PixCity. O valor do QR é **exatamente** o `Amount` da contribuição.

## 5. Definição de pronto (vale para toda task)

- Build com 0 warning e 0 erro, e a suite completa verde. Nas tasks com Go, `go test` também verde.
- Testes novos cobrem o caminho feliz, a autorização negada e os casos de borda do plano.
- Interface com i18n e verificada visualmente em 390px e em 1366px.
- `PROGRESSO.md` atualizado: entrada nova na linha do tempo, "Estado atual" revisado, e as dívidas e dúvidas novas registradas com ID.
- PR aberto e a resposta ao Senior no formato da seção 7.

## 7. Como o Pleno responde ao Senior

### 7.0 Canal (DEC-007)

- A comunicação Senior <-> Pleno acontece **só pelos arquivos do repo**. O Pleno escreve no `PROGRESSO.md` (e no PR, na entrega). O Senior responde no `COMUNICACAO.md`. O conteúdo completo nunca fica só no chat.
- O Senior não monitora o repo. A cada marco, o Pleno manda ao Robson no chat um **aviso curto** (uma ou duas linhas, com o ID ou o link do PR). O Robson chama o Senior com uma frase ("tem retorno do Pleno"), e o Senior lê o repo.
- Ninguém pede ao Robson para colar texto de um lado para o outro.
- **Antes de escrever código de uma task:** grave o resumo do entendimento e as dúvidas no `PROGRESSO.md`, faça push na `main` e avise o Robson.
- **Ao começar a sessão:** `git pull` na `main` e leia o `COMUNICACAO.md` a partir da última seção de respostas ou review.

### 7.1 Ao entregar uma task

Faça push da branch e grave o body no formato abaixo no `PROGRESSO.md`, numa seção `### Entrega Task NN`. No chat, mande ao Robson o title e o body em blocos de código e o link de criação do PR. **O Robson abre o PR.**

**(a) Title**, em bloco de código: `feat(taskNN): <resumo>`, `refactor(taskNN): ...` ou `docs(taskNN): ...`.

**(b) Body**, em bloco de código, com exatamente estas seções:

- `## Task NN -- <nome>`
- `### O que foi feito`: uma linha por commit, na ordem.
- `### Build`: a linha literal `N Warning(s) / N Error(s)`.
- `### Testes`: o bloco literal `Test run summary` do `dotnet test` (total, failed, succeeded, skipped), antes e depois da task (DEC-006). Se houver Go, a saída resumida do `go test ./...`.
- `### Falhas ambientais`: quais falharam e por quê, ou "nenhuma".
- `### Verificação visual`: telas, viewports e como verificou (prints), ou "sem UI".
- `### Desvios do plano`: o que mudou e por quê, ou "nenhum".
- `### Registros no PROGRESSO.md`: os IDs novos (`DT`, `DQ`, `DEC`), ou "nenhum".
- `### Pendências do Robson`: ações fora do código, ou "nenhuma".
- `### Arquivos principais`: lista.

**(c) Link** de criação do PR, a URL que o `git push` devolve.

Depois disso, **PARE** e aguarde a review.

### 7.2 Ao travar ou precisar de decisão

1. Abra uma `DQ-NNN` no `PROGRESSO.md`, com quatro partes:
   - o que estava fazendo;
   - o que tentou, com comandos e erros literais;
   - as opções que você vê, com prós e contras;
   - qual você recomenda.
2. Faça push na `main` (só o `PROGRESSO.md`) e mande ao Robson no chat só o aviso curto: `DQ-NNN aberta na Task NN`.
3. Não siga por conta própria. A resposta vem no `COMUNICACAO.md`, citando a `DQ`.

### 7.3 Estilo

- Português e objetivo.
- Números e saídas literais, nunca "passou tudo" sem a linha do teste.
- Não declare nada como "mergeado" sem fonte confiável.

### 7.4 Estrutura do `PROGRESSO.md`

1. **Estado atual**: versão publicada dos pacotes, última task entregue e o status do CI. É atualizado a cada task.
2. **Linha do tempo**: `Task NN | PR #X | data | veredito | testes antes -> depois | resumo de 1 linha`.
3. **Dívidas técnicas**: `DT-NNN | origem (task/arquivo) | descrição | impacto | proposta | status (aberta / planejada na Task NN / resolvida no PR #X)`.
4. **Dúvidas técnicas e bloqueios**: `DQ-NNN | task | pergunta | opções | recomendação | status (aberta / respondida em COMUNICACAO.md)`.
5. **Decisões**: `DEC-NNN | data | decisão | motivo | quem decidiu`.
6. **Pendências do Robson**: um checklist de ações fora do código.

## 8. Execução com modelo leve (regra permanente)

O Pleno roda num modelo leve para economizar. Por isso, a partir da Task 4, o Senior entrega cada task **já refinada**, e o Pleno **não toma decisão de arquitetura**.

### 8.1 O que o Senior entrega em cada task

- A task dividida em **partes pequenas (4a, 4b, ...), cada uma com 1 branch e 1 PR**.
- Para cada parte:
  - os arquivos a criar ou alterar, com nome e caminho;
  - as classes e assinaturas públicas;
  - a ordem de execução no pipeline;
  - os valores padrão das options;
  - **a lista de testes por nome**, com o que cada um prova;
  - o que **não** fazer.
- A lista de verificação da seção 8.3.

### 8.2 O que o Pleno faz

1. Implementa **exatamente** o que está escrito. Se o plano não define algo, **não decida**: abra uma `DQ`. Juntar todas as dúvidas numa leva só economiza uma rodada.
2. Não renomeia, não reorganiza e não "melhora" nada fora do que foi pedido.
3. Cria **todos** os testes listados, com os nomes indicados. Teste a mais é permitido. Teste a menos reprova o PR.
4. **Nunca apaga nem desliga um teste que já existe.** Se um teste falha, o problema é do código ou do ambiente: abra uma `DQ` com a saída literal.
5. Antes de cada commit, roda `git status` e confere arquivo por arquivo. Nada de `git add .` sem revisar a lista.
6. Na entrega, roda a lista de verificação da seção 8.3 e cola o resultado no `### Entrega Task NN` do `PROGRESSO.md`.

### 8.3 Lista de verificação da entrega (o Pleno roda e cola o resultado)

```powershell
dotnet build Plataforma.sln --no-incremental -c Release 2>&1 | Select-String "Warning\(s\)|Error\(s\)"
dotnet test Plataforma.sln -c Release 2>&1 | Select-String -Context 0,6 "Test run summary"
git diff --stat origin/main...HEAD
git grep -n -E "catch \([A-Za-z.]*Exception[a-z ]*\)\s*\{\s*\}|Console\.Write|!important" -- src samples
git ls-files --others --exclude-standard
```

- O build tem 0 warning e 0 erro, e o `Test run summary` não tem falha.
- O `git diff --stat` só tem arquivos do plano.
- O `git grep` não acha nada.
- `git ls-files --others` vem vazio: nada ficou fora do commit.
- O número de testes subiu pelo menos a quantidade de testes listados no plano.
