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
- **Cadastrar (`POST /api/ativos`):** cria um novo ativo com `ticker`, `nome`, `tipo`, `precoAtual` e `quantidade`, retornando `201 Created` com header `Location`.
- **Atualizar (`PUT /api/ativos/{id}`):** atualiza dados, preço e quantidade de um ativo existente retornando `204 No Content` (ou `404 Not Found`).
- **Remover (`DELETE /api/ativos/{id}`):** remove o ativo retornando `204 No Content` (ou `404 Not Found`).

### RF-03 — Sincronização de Cotações Reais
- `POST /api/ativos/atualizar-cotacoes` consulta a `AssetManagerQuotesApi` (`GET /api/quotes/{ticker}`) para cada ativo cadastrado e atualiza `PrecoAtual` no SQL Server preservando `Quantidade`.
- Retorna `200 OK` com o resumo `{ totalAtivos, atualizados, naoEncontrados }`.
- Em caso de indisponibilidade do serviço de cotações, retorna `503 Service Unavailable` preservando os preços existentes.

### RF-04 — Interface Web (`AssetManagerWeb`)
- Login JWT com persistência local e redirecionamento automático ao receber `401 Unauthorized`.
- Listagem formatada em BRL (`Intl.NumberFormat`) exibindo `Quantidade` e `Valor Total`, filtro por tipo, formulário controlado de cadastro/edição com `Quantidade`, exclusão com confirmação, botão de sincronização de cotações, painel analítico (patrimônio, total de ativos, maior posição, HHI e barras de alocação por tipo) e alternância entre tema claro e escuro.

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
| **Preço positivo** | `PrecoAtual` deve ser maior ou igual a `0.01` | `400 Bad Request` |
| **Quantidade positiva** | `Quantidade` é obrigatória em `POST`/`PUT` e deve ser maior ou igual a `0.0001` (até 4 casas decimais; registros legados recebem default `1` via migration) | `400 Bad Request` / `422` |
| **Normalização de entrada** | `Ticker` é salvo em maiúsculas e sem espaços nas bordas (`Trim().ToUpperInvariant()`); `Nome` e `Tipo` aplicam `Trim()` | — |
| **Unicidade de Ticker** | Não é permitido cadastrar ou alterar um ativo para um `Ticker` já utilizado por outro registro (comparação *case-insensitive*) | `409 Conflict` |
| **Sufixo de mercado (B3)** | Na `QuotesApi`, tickers sem `.` ou `-` recebem sufixo `.SA` automaticamente na consulta ao Yahoo Finance | — |

---

## 3. Requisitos Não-Funcionais

- **Segurança:** segredos fora do controle de versão, validação *fail-fast* de `Jwt:Key` (>= 32 bytes), comparação de senha em tempo constante, CORS explícito por origem e erros padronizados com `ProblemDetails` (RFC 9457).
- **Observabilidade:** endpoints `GET /health` expostos na `AssetManagerApi`, `AssetManagerQuotesApi` e `AssetManagerAnalyticsApi` para monitoramento e *probes* do Kubernetes.
- **Qualidade e CI:** pipeline automatizado no GitHub Actions validando testes unitários (`xUnit` em Release) dos serviços .NET, lint (`ruff`) e testes (`pytest`) do serviço Python de analytics, e lint (`oxlint` com 0 warnings), testes (`Vitest`) e build TypeScript/Vite do frontend a cada PR/push na `main`.
- **Portabilidade:** execução local completa via `docker compose up --build -d` (com migrations automáticas e volume persistente) e manifestos declarativos em `k8s/` para deploy em cluster Kubernetes.
