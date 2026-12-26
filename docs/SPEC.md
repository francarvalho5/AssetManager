# Especificação Funcional e Técnica — AssetManager

Este documento consolida os requisitos funcionais, regras de negócio, contratos de API e requisitos não-funcionais do sistema **AssetManager**.

---

## 1. Requisitos Funcionais

### RF-01 — Autenticação
- O usuário deve autenticar-se via `POST /api/auth/login` informando `username` e `password`.
- Credenciais válidas retornam `200 OK` com `token` (JWT) e `expiresAtUtc`.
- Credenciais inválidas retornam `401 Unauthorized`.
- Todas as rotas sob `/api/ativos` exigem header `Authorization: Bearer <token>`.

### RF-02 — Gestão de Ativos (CRUD)
- **Listar (`GET /api/ativos`):** retorna todos os ativos (incluindo `quantidade`) ordenados por `Id`, com suporte a filtro opcional por tipo (`?tipo=Acao`).
- **Consultar por ID (`GET /api/ativos/{id}`):** retorna `200 OK` com o ativo (incluindo `quantidade`) ou `404 Not Found`.
- **Cadastrar (`POST /api/ativos`):** cria um novo ativo com `ticker`, `nome`, `tipo`, `quantidade` e `precoAtual` opcional (`decimal?`), retornando `201 Created` com header `Location`. Quando `precoAtual` é omitido (`null`), consulta automaticamente a `AssetManagerQuotesApi` após validar os campos e a unicidade do `ticker` (`409 Conflict`), retornando `422 Unprocessable Entity` se a cotação não for encontrada/válida ou `503 Service Unavailable` se o serviço de cotações estiver indisponível (`ProblemDetails`).
- **Atualizar (`PUT /api/ativos/{id}`):** atualiza dados, preço (obrigatório) e quantidade de um ativo existente retornando `204 No Content` (ou `404 Not Found`).
- **Remover (`DELETE /api/ativos/{id}`):** remove o ativo retornando `204 No Content` (ou `404 Not Found`).

### RF-03 — Consulta e Sincronização de Cotações Reais (Multi-Mercado e Câmbio BRL)
- `GET /api/ativos/cotacao/{ticker}` (autenticado via JWT) consulta a cotação atual de um ticker (B3 ou internacional) na `AssetManagerQuotesApi` via `IQuotesClient`, retornando `200 OK` com `{ ticker, price, currency, source, updatedAtUtc, originalPrice, originalCurrency, exchangeRate }` (sempre consolidado em `BRL`, com metadados de câmbio preenchidos quando houve conversão), `400 Bad Request` para ticker vazio/espaços, `404 Not Found` quando não encontrado, moeda não-BRL ou preço `< 0.01`, e `503 Service Unavailable` em caso de indisponibilidade (`ProblemDetails`).
- `POST /api/ativos/atualizar-cotacoes` consulta a `AssetManagerQuotesApi` (`GET /api/quotes/{ticker}`) para cada ativo cadastrado (B3 ou internacional) e atualiza `PrecoAtual` em `BRL` no SQL Server preservando `Quantidade` (rejeitando qualquer resposta fora de `BRL` ou `< 0.01`).
- Retorna `200 OK` com o resumo `{ totalAtivos, atualizados, naoEncontrados }`.
- Em caso de indisponibilidade do serviço de cotações, retorna `503 Service Unavailable` preservando os preços existentes.

### RF-04 — Interface Web (`AssetManagerWeb`)
- Login JWT com persistência local e redirecionamento automático ao receber `401 Unauthorized`.
- Listagem formatada em BRL (`Intl.NumberFormat`) exibindo `Quantidade` e `Valor Total`, filtro por tipo, formulário controlado de cadastro/edição com `Quantidade` (no cadastro, `Preço Atual` é opcional com botão **"Buscar cotação"** para pré-visualização/preenchimento sob demanda em `BRL` — exibindo também o valor original na moeda estrangeira e a taxa de câmbio quando convertido — ou envio em branco para precificação automática no backend; na edição, permanece manual e obrigatório), exclusão com confirmação, botão de sincronização de cotações, painel analítico (patrimônio, total de ativos, maior posição, HHI e barras de alocação por tipo) e alternância entre tema claro e escuro.

### RF-05 — Analytics da Carteira (`AssetManagerAnalyticsApi`)
- `GET /api/ativos/analytics` (autenticado via JWT) lê os ativos no SQL Server e envia o payload para a `AssetManagerAnalyticsApi` (`POST /api/analytics/portfolio`), que processa as métricas com **Pandas**.
- Retorna `200 OK` com `valorTotal`, `totalAtivos`, `posicoes` ordenadas por valor decrescente, `alocacaoPorTipo` e `concentracao` (`maiorPosicao`, `indiceHhi` na escala `0..10000` e `nivel`: `Baixa`, `Moderada`, `Alta` ou `N/A`).
- Para carteira vazia, retorna `200 OK` determinístico com valores zerados e `nivel = "N/A"`.
- Em caso de indisponibilidade, erro HTTP ou timeout da `AssetManagerAnalyticsApi`, retorna `503 Service Unavailable` com `ProblemDetails` (RFC 9457), mantendo login, CRUD e sincronização de cotações operacionais.

---

## 2. Regras de Negócio e Validações

| Regra | Comportamento Esperado | Status HTTP |
| :--- | :--- | :---: |
| **Campos obrigatórios** | `Ticker`, `Nome` e `Tipo` não podem ser vazios | `400 Bad Request` |
| **Preço positivo / precificação automática** | Em `PUT /api/ativos/{id}`, `PrecoAtual` é obrigatório (`>= 0.01`). Em `POST /api/ativos`, `PrecoAtual` é opcional: quando informado, deve ser `>= 0.01` (`400`) e não consulta a `QuotesApi`; quando omitido (`null`), obtém a cotação automaticamente (`422` se inexistente/inválida, `503` se indisponível) | `400` / `422` / `503` |
| **Quantidade positiva** | `Quantidade` é obrigatória em `POST`/`PUT` e deve ser maior ou igual a `0.0001` (até 4 casas decimais; registros legados recebem default `1` via migration) | `400 Bad Request` / `422` |
| **Normalização de entrada** | `Ticker` é salvo em maiúsculas e sem espaços nas bordas (`Trim().ToUpperInvariant()`); `Nome` e `Tipo` aplicam `Trim()` | — |
| **Unicidade de Ticker** | Não é permitido cadastrar ou alterar um ativo para um `Ticker` já utilizado por outro registro (comparação *case-insensitive*) | `409 Conflict` |
| **Resolução multi-mercado e câmbio (BRL)** | Na `QuotesApi`, símbolos explícitos (`.`, `-` ou `=`) consultam o símbolo exato sem fallback; tickers no padrão B3 (`^[A-Z]{4}\d{1,2}[A-Z]?$`) tentam `{ticker}.SA` primeiro com fallback para `{ticker}` apenas em `404`/vazio; demais tickers tentam `{ticker}` primeiro com fallback para `{ticker}.SA`. Cotações em moeda estrangeira ISO (`^[A-Z]{3}$`) são convertidas automaticamente para `BRL` via `{MOEDA}BRL=X` com cache (`fx:{MOEDA}BRL`); se o câmbio não existir ou a moeda for inválida (ex.: `GBp`), a cotação é rejeitada (`404`/`422`) e nunca persistida sem conversão | `404` / `422` / `503` |

---

## 3. Requisitos Não-Funcionais

- **Segurança:** segredos fora do controle de versão, validação *fail-fast* de `Jwt:Key` (>= 32 bytes), comparação de senha em tempo constante, CORS explícito por origem e erros padronizados com `ProblemDetails` (RFC 9457).
- **Observabilidade:** endpoints `GET /health` expostos na `AssetManagerApi`, `AssetManagerQuotesApi` e `AssetManagerAnalyticsApi` para monitoramento e *probes* do Kubernetes.
- **Qualidade e CI:** pipeline automatizado no GitHub Actions validando testes unitários (`xUnit` em Release) dos serviços .NET, lint (`ruff`) e testes (`pytest`) do serviço Python de analytics, e lint (`oxlint` com 0 warnings), testes (`Vitest`) e build TypeScript/Vite do frontend a cada PR/push na `main`.
- **Portabilidade:** execução local completa via `docker compose up --build -d` (com migrations automáticas e volume persistente) e manifestos declarativos em `k8s/` para deploy em cluster Kubernetes.
