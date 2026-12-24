# Spec 001 — Quantidade de Ativos e Microsserviço de Analytics da Carteira

- **Status:** `Implementada`
- **Data:** 2026-12-16
- **Serviços impactados:** `AssetManagerApi` | `AssetManagerAnalyticsApi` *(novo)* | `AssetManagerWeb` | `Infra/CI`

---

## 1. Contexto e Objetivo

Atualmente o **AssetManager** armazena apenas o preço unitário (`PrecoAtual`) de cada ativo, o que impede calcular o patrimônio real investido, o peso de cada posição e a diversificação da carteira.

Esta mudança adiciona o campo `Quantidade` aos ativos da carteira e introduz um microsserviço stateless de análise em **Python (FastAPI + Pandas)** (`AssetManagerAnalyticsApi`), integrado à `AssetManagerApi` via HTTP interno (no mesmo padrão de isolamento e degradação graciosa da `AssetManagerQuotesApi`), além de atualizar o frontend (`AssetManagerWeb`), o harness local (`Makefile`) e o pipeline de CI.

---

## 2. Escopo

### Dentro do escopo
- **`AssetManagerApi` (.NET 10):**
  - Adicionar a propriedade `Quantidade` (`decimal(18,4)`) ao modelo `Ativo`, ao `AtivoRequestDto`, ao `DbContext` e à nova migration do EF Core (com valor `default = 1` para registros existentes).
  - Criar a abstração `IAnalyticsClient` + implementação `AnalyticsHttpClient` (`IHttpClientFactory` com timeout explícito, configurável via `AnalyticsApi:BaseUrl`).
  - Expor `GET /api/ativos/analytics` (autenticado via JWT) que lê os ativos do SQL Server, envia o payload para a `AssetManagerAnalyticsApi` e retorna o resumo analítico.
  - Cobrir regras de validação de `Quantidade`, serialização, cliente HTTP e degradação graciosa (`503`) com testes unitários (`xUnit`).
- **`AssetManagerAnalyticsApi` (Python 3.12 + FastAPI + Pandas):**
  - Criar novo serviço em `AssetManagerAnalyticsApi/` com `pyproject.toml`, `Dockerfile`, `GET /health` e `POST /api/analytics/portfolio`.
  - Calcular via **Pandas**:
    - Patrimônio total (`valorTotal`) e contagem de ativos (`totalAtivos`);
    - Lista de posições ordenadas por valor decrescente (`valorPosicao`, `percentualCarteira`);
    - Alocação agrupada por `Tipo` ordenada por valor decrescente (`tipo`, `valorTotal`, `percentual`, `quantidadeAtivos`);
    - Destaques de concentração: maior posição (`maiorPosicao`), índice Herfindahl-Hirschman (`indiceHhi`, escala `0` a `10000`) e classificação (`nivel`: `Baixa`, `Moderada`, `Alta` ou `N/A`).
  - Suíte de testes unitários e de endpoint (`pytest` + `FastAPI TestClient`) e lint/formatação (`ruff`).
- **`AssetManagerWeb` (React 19 + TypeScript):**
  - Atualizar tipos em `src/types/ativo.ts` (`quantidade` e contratos de analytics).
  - Adicionar campo `Quantidade` no formulário de cadastro/edição e colunas `Quantidade` e `Valor Total` na tabela de ativos.
  - Exibir painel de resumo analítico acima da tabela (cards de patrimônio total, total de ativos, maior posição e concentração HHI + barras de alocação por tipo em CSS/SVG puro, sem adicionar bibliotecas de gráficos).
  - Recarregar o painel de analytics automaticamente após operações de CRUD e sincronização de cotações, com degradação graciosa caso o serviço de analytics esteja indisponível.
  - Adicionar testes unitários/de componente (`Vitest` + Testing Library) cobrindo o painel de analytics, formulário com quantidade e estado de erro `503`.
- **Harness, CI e Infraestrutura:**
  - Atualizar `Makefile` com alvos `lint-analytics`, `test-analytics`, `check-analytics` e integrá-los ao `make verify`.
  - Adicionar job `analytics` (Python 3.12 + `ruff` + `pytest`) em `.github/workflows/ci.yml`.
  - Adicionar serviço `analytics-api` no `docker-compose.yml` (porta `5300:8000` e `AnalyticsApi__BaseUrl: http://analytics-api:8000` na `api`) e manifestos Kubernetes em `k8s/` (`Deployment` + `Service ClusterIP` com probes em `/health`).

### Fora do escopo (Não-Escopo)
- Preço médio de compra, custo de aquisição, lucro/prejuízo (P&L) ou rentabilidade histórica.
- Histórico de transações (compras/vendas/dividendos) ou séries temporais.
- Filtro por `Tipo` no endpoint de analytics (`?tipo=...`).
- Acesso direto do serviço Python ao SQL Server (o serviço é estritamente stateless e recebe os dados via HTTP da `AssetManagerApi`).
- Bibliotecas externas de gráficos no frontend (ex.: Recharts, Chart.js, ECharts).
- Persistência de cache ou banco próprio na `AssetManagerAnalyticsApi`.

---

## 3. Contratos e Interfaces

### 3.1 Persistência (`AssetManagerApi` / SQL Server)

Alteração na tabela `Ativos` via migration EF Core:
- Nova coluna `Quantidade`: `decimal(18,4) NOT NULL DEFAULT 1`.

### 3.2 Endpoints HTTP

| Serviço | Método | Rota | Autenticação | Status Esperados | Descrição |
| :--- | :--- | :--- | :---: | :--- | :--- |
| `AssetManagerApi` | `POST` | `/api/ativos` | JWT | `201`, `400`, `401`, `409` | Cadastra ativo incluindo `quantidade` |
| `AssetManagerApi` | `PUT` | `/api/ativos/{id}` | JWT | `204`, `400`, `401`, `404`, `409` | Atualiza ativo incluindo `quantidade` |
| `AssetManagerApi` | `GET` | `/api/ativos` | JWT | `200`, `401` | Lista ativos retornando `quantidade` |
| `AssetManagerApi` | `GET` | `/api/ativos/{id}` | JWT | `200`, `401`, `404` | Consulta ativo por ID retornando `quantidade` |
| `AssetManagerApi` | `GET` | `/api/ativos/analytics` | JWT | `200`, `401`, `503` | Orquestra análise da carteira via `AssetManagerAnalyticsApi` |
| `AssetManagerAnalyticsApi` | `GET` | `/health` | Pública (rede interna) | `200` | Healthcheck / probes do Docker e Kubernetes |
| `AssetManagerAnalyticsApi` | `POST` | `/api/analytics/portfolio` | Interna (rede do cluster) | `200`, `422` | Calcula métricas da carteira recebida via JSON com Pandas |

### 3.3 Exemplos de Payload

#### Request — `POST /api/ativos` e `PUT /api/ativos/{id}` (`AssetManagerApi`)
```json
{
  "ticker": "PETR4",
  "nome": "Petrobras PN",
  "tipo": "Acao",
  "precoAtual": 38.50,
  "quantidade": 100
}
```

#### Request Interno — `POST /api/analytics/portfolio` (`AssetManagerApi` → `AssetManagerAnalyticsApi`)
```json
{
  "ativos": [
    {
      "ticker": "PETR4",
      "nome": "Petrobras PN",
      "tipo": "Acao",
      "precoAtual": 38.50,
      "quantidade": 100
    },
    {
      "ticker": "HGLG11",
      "nome": "CSHG Logística",
      "tipo": "FII",
      "precoAtual": 160.00,
      "quantidade": 10
    }
  ]
}
```

#### Response — `GET /api/ativos/analytics` e `POST /api/analytics/portfolio` (`200 OK`)
```json
{
  "valorTotal": 5450.00,
  "totalAtivos": 2,
  "posicoes": [
    {
      "ticker": "PETR4",
      "nome": "Petrobras PN",
      "tipo": "Acao",
      "precoAtual": 38.50,
      "quantidade": 100.0,
      "valorPosicao": 3850.00,
      "percentualCarteira": 70.64
    },
    {
      "ticker": "HGLG11",
      "nome": "CSHG Logística",
      "tipo": "FII",
      "precoAtual": 160.00,
      "quantidade": 10.0,
      "valorPosicao": 1600.00,
      "percentualCarteira": 29.36
    }
  ],
  "alocacaoPorTipo": [
    {
      "tipo": "Acao",
      "valorTotal": 3850.00,
      "percentual": 70.64,
      "quantidadeAtivos": 1
    },
    {
      "tipo": "FII",
      "valorTotal": 1600.00,
      "percentual": 29.36,
      "quantidadeAtivos": 1
    }
  ],
  "concentracao": {
    "maiorPosicao": {
      "ticker": "PETR4",
      "percentualCarteira": 70.64
    },
    "indiceHhi": 5852.01,
    "nivel": "Alta"
  }
}
```

#### Response — Carteira Vazia (`200 OK`)
```json
{
  "valorTotal": 0.0,
  "totalAtivos": 0,
  "posicoes": [],
  "alocacaoPorTipo": [],
  "concentracao": {
    "maiorPosicao": null,
    "indiceHhi": 0.0,
    "nivel": "N/A"
  }
}
```

---

## 4. Regras de Negócio e Casos de Borda

- **Validação de `Quantidade`:** obrigatória em `POST` e `PUT`; deve ser `>= 0.0001` (suportando até 4 casas decimais para frações/cripto/BDRs). Valores `<= 0` ou ausentes retornam `400 Bad Request` (`ProblemDetails`) na `AssetManagerApi` e `422 Unprocessable Entity` na `AssetManagerAnalyticsApi`.
- **Migração de dados existentes:** registros já persistidos no SQL Server antes da migration recebem `Quantidade = 1` automaticamente, mantendo coerência imediata no cálculo de patrimônio.
- **Cálculo de métricas (Pandas):**
  - `valorPosicao = precoAtual * quantidade` (arredondado para 2 casas decimais na saída);
  - `valorTotal = sum(valorPosicao)` (arredondado para 2 casas decimais);
  - `percentualCarteira = (valorPosicao / valorTotal) * 100` (arredondado para 2 casas decimais);
  - `alocacaoPorTipo`: agrupamento por `tipo` somando `valorPosicao`, contando ativos e calculando `percentual = (valorTipo / valorTotal) * 100` (arredondado para 2 casas decimais);
  - `posicoes` e `alocacaoPorTipo` sempre ordenados por valor total decrescente (desempate alfabético por `ticker` / `tipo` para determinismo);
  - **Índice HHI:** calculado sobre os percentuais reais de cada ativo antes do arredondamento final: `HHI = sum(p_i^2)` onde `p_i` está na escala `0..100` (resultado entre `0` e `10000`, arredondado para 2 casas decimais):
    - `0` ativos → `nivel = "N/A"`, `indiceHhi = 0.0`, `maiorPosicao = null`;
    - `HHI < 1500` → `nivel = "Baixa"`;
    - `1500 <= HHI <= 2500` → `nivel = "Moderada"`;
    - `HHI > 2500` → `nivel = "Alta"`.
- **Carteira vazia (`ativos: []`):** não gera divisão por zero nem erro `4xx/5xx`; retorna `200 OK` com o payload zerado determinístico.
- **Indisponibilidade da `AssetManagerAnalyticsApi`:** se o serviço Python estiver fora do ar, retornar `5xx` ou estourar o timeout HTTP, a `AssetManagerApi` retorna `503 Service Unavailable` com `ProblemDetails` (RFC 9457). No frontend, o painel exibe estado de aviso amigável com botão "Tentar novamente" sem bloquear login, CRUD ou sincronização de cotações.
- **Payload inválido no serviço Python:** `precoAtual <= 0`, `quantidade <= 0` ou campos obrigatórios vazios são rejeitados via validação Pydantic com `422 Unprocessable Entity`.

---

## 5. Critérios de Aceite Verificáveis

- [x] **CA-01:** Dado um usuário autenticado, quando cria (`POST /api/ativos`) ou atualiza (`PUT /api/ativos/{id}`) um ativo com `quantidade = 12.5`, então o valor é persistido e retornado corretamente em `GET /api/ativos` e `GET /api/ativos/{id}`.
- [x] **CA-02:** Dado um payload com `quantidade <= 0` (ex.: `0` ou `-5`), quando enviado a `POST /api/ativos` ou `PUT /api/ativos/{id}`, então a `AssetManagerApi` retorna `400 Bad Request` com `ProblemDetails`.
- [x] **CA-03:** Dado uma lista de ativos válida enviada a `POST /api/analytics/portfolio`, quando processada pelo Pandas na `AssetManagerAnalyticsApi`, então retorna `200 OK` com `valorTotal`, `totalAtivos`, `posicoes` ordenadas, `alocacaoPorTipo`, `maiorPosicao`, `indiceHhi` e `nivel` matematicamente corretos.
- [x] **CA-04:** Dado uma carteira vazia (`{"ativos": []}`), quando enviada a `POST /api/analytics/portfolio` (ou consultada via `GET /api/ativos/analytics`), então retorna `200 OK` com valores zerados, listas vazias e `concentracao.nivel = "N/A"`, sem erro de divisão por zero.
- [x] **CA-05:** Dado que a `AssetManagerAnalyticsApi` está indisponível ou retorna erro/timeout, quando `GET /api/ativos/analytics` é chamado na `AssetManagerApi`, então retorna `503 Service Unavailable` com `ProblemDetails` e os demais endpoints permanecem operacionais.
- [x] **CA-06:** Dado o endpoint `GET /health` da `AssetManagerAnalyticsApi`, quando consultado, então retorna `200 OK`.
- [x] **CA-07:** Dado o `AssetManagerWeb`, o formulário permite informar/editar `Quantidade`, a tabela exibe `Quantidade` e `Valor Total` formatados, e o painel acima da tabela renderiza os cards de resumo e as barras de alocação por tipo (ou aviso de indisponibilidade caso a API retorne `503`).
- [x] **CA-08:** `make verify` executa testes .NET (`AssetManagerApi` + `AssetManagerQuotesApi`), lint e testes Python (`ruff` + `pytest` na `AssetManagerAnalyticsApi`) e lint/testes/build do frontend (`oxlint` + `vitest` + `tsc`/`vite`) passando com **0 erros e 0 warnings**.

---

## 6. Impacto em Documentação e Infraestrutura

- [x] Atualizar `docs/SPEC.md` com `Quantidade` em RF-02, novo requisito RF-05 (Analytics da Carteira) e novas regras de validação/CI.
- [x] Atualizar `docs/ARCHITECTURE.md` (diagrama Mermaid, tabela de componentes e nova **ADR-06** justificando o microsserviço stateless em Python/FastAPI+Pandas e sua integração via proxy HTTP).
- [x] Atualizar `Makefile` (alvos `lint-analytics`, `test-analytics`, `check-analytics` e `verify`) e `.github/workflows/ci.yml` (novo job `analytics`).
- [x] Atualizar `docker-compose.yml`, `k8s/` (Deployment + Service ClusterIP da `analytics-api` e env `AnalyticsApi__BaseUrl` na `api`) e `AGENTS.md` (mapa do repositório e lista de alvos do harness).
