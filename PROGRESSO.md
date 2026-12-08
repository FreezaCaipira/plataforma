# PROGRESSO -- Plataforma

Mantido pelo Pleno. O Senior corrige na review. Estrutura definida no `MANUAL.md`, seção 7.4.

## 1. Estado atual

- Versão publicada dos pacotes: nenhuma.
- Última task entregue: nenhuma. Task 1 em andamento.
- CI: ainda não existe (entra com a Task 1).

## 2. Linha do tempo

Task NN | PR #X | data | veredito | testes antes -> depois | resumo de 1 linha

- 2026-12-08 | Task 1 iniciada | commit de documentação na `main` (MANUAL, COMUNICACAO, PROGRESSO, README).

## 3. Dívidas técnicas

DT-NNN | origem (task/arquivo) | descrição | impacto | proposta | status

- DT-001 | Task 1 / Confirmai `Services/Payment` | CRÍTICA. `EventPaymentService.BuildPixStaticPayload` e `PixStaticPayloadGenerator` geram o GUI `001414br.gov.bcb.pix` (deveria ser `0014br.gov.bcb.pix`) e não têm o campo 62. O gerador está duplicado. | QR e copia-e-cola do V1 são inválidos. Usado em `Pages/Payment/EventPayment.razor:186` e `Pages/Groups/Payments.razor.cs:113`. | O Confirmai passa a usar o `Plataforma.Pix` no 1º ciclo após retomar, antes do go-live. | aberta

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

## 5. Decisões

DEC-NNN | data | decisão | motivo | quem decidiu

- DEC-001 | 2026-12-08 | .NET 10 LTS, pela política da seção 4.0 do `MANUAL.md`. | Sempre a LTS mais recente. STS não é usada. | Senior / Robson
- DEC-002 | 2026-12-08 | Todos os pacotes NuGet têm a mesma versão, calculada pelo MinVer a partir da tag `vX.Y.Z`. | Evita matriz de compatibilidade entre pacotes. | Senior / Robson
- DEC-003 | 2026-12-08 | O CI começa só com build, test e pack do .NET. Cada task adiciona o passo da pasta que criar (Go, template etc.). | YAGNI. | Senior

## 6. Pendências do Robson

- [ ] Ativar a proteção da branch `main` (exigir PR e CI verde) logo depois do primeiro push.
