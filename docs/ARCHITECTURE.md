# Arquitetura do Sistema — AssetManager

Este documento descreve a arquitetura da aplicação **AssetManager**, a comunicação entre seus componentes e as principais decisões técnicas adotadas.

---

## 1. Visão Geral da Arquitetura

O sistema segue uma arquitetura de **microsserviços desacoplados** com frontend SPA, comunicação HTTP interna, persistência relacional e orquestração via containers (Docker Compose para desenvolvimento local e Kubernetes para produção/escala).

```mermaid
flowchart LR
    User["Navegador"]

    subgraph Frontend["AssetManagerWeb (Nginx + React 19)"]
        SPA["SPA TypeScript / Vite"]
    end

    subgraph Core["AssetManagerApi (.NET 10)"]
        Auth["AuthController (JWT)"]
        Ativos["AtivosController (CRUD + Sync + Analytics)"]
        QClient["QuotesHttpClient (IHttpClientFactory)"]
        AClient["AnalyticsHttpClient (IHttpClientFactory)"]
    end

    subgraph Quotes["AssetManagerQuotesApi (.NET 10)"]
        QCtrl["QuotesController"]
        Cache["IMemoryCache (TTL 2m)"]
        Yahoo["YahooFinanceQuoteProvider"]
    end

    subgraph Analytics["AssetManagerAnalyticsApi (Python 3.12)"]
        FastAPI["FastAPI (/api/analytics/portfolio)"]
        Pandas["Motor Analítico (Pandas)"]
    end

    DB[("SQL Server 2022\n(Volume / PVC)")]
    Ext["Yahoo Finance API (B3 + Global + FX)"]

    User -->|"HTTP :5173"| SPA
    User -->|"HTTP :5134 (CORS + JWT)"| Auth & Ativos
    Ativos --> DB
    Ativos --> QClient
    Ativos --> AClient
    QClient -->|"HTTP :8080 (Rede Interna)"| QCtrl
    AClient -->|"HTTP :8000 (Rede Interna)"| FastAPI
    QCtrl --> Cache --> Yahoo --> Ext
    FastAPI --> Pandas
```

---

## 2. Componentes

| Serviço | Tecnologia | Responsabilidade | Porta (Container / Host) |
| :--- | :--- | :--- | :--- |
| **`AssetManagerWeb`** | React 19, TypeScript, Vite, Nginx | Interface web (login JWT, CRUD, filtro, sincronização de cotações, tema claro/escuro) | `80` / `5173` |
| **`AssetManagerApi`** | .NET 10, ASP.NET Core, EF Core, JWT | Autenticação, regras de negócio da carteira, persistência no SQL Server e orquestração de cotações | `8080` / `5134` |
| **`AssetManagerQuotesApi`** | .NET 10, ASP.NET Core, `IMemoryCache` | Consulta de cotações reais B3 e internacionais (Yahoo Finance) com conversão automática para BRL, cache de cotações/câmbio e isolamento de falhas | `8080` / `5200` *(ClusterIP no K8s)* |
| **`AssetManagerAnalyticsApi`** | Python 3.12, FastAPI, Pandas | Cálculo stateless de patrimônio, alocação por tipo e concentração (HHI) da carteira | `8000` / `5300` *(ClusterIP no K8s)* |
| **`sqlserver`** | Microsoft SQL Server 2022 | Armazenamento relacional persistente da carteira de ativos | `1433` / `1433` *(ClusterIP no K8s)* |

---

## 3. Decisões Arquiteturais (ADRs)

### ADR-01 — Desacoplamento por Interfaces (`IAtivoService`, `ITokenService`, `IQuotesClient`, `IQuoteProvider`)
- **Decisão:** Todas as dependências de persistência, autenticação e integrações HTTP são abstraídas por interfaces e injetadas via DI nativo do ASP.NET Core.
- **Motivo:** Permitiu evoluir do armazenamento em memória para SQL Server/EF Core sem alterar os Controllers e viabilizou testes unitários 100% determinísticos e offline (`xUnit` + `EF Core InMemory` + `FakeQuoteProvider`) no GitHub Actions.

### ADR-02 — Autenticação Stateless com JWT Bearer e Proteção de Segredos
- **Decisão:** Autenticação via JWT assinado com HMAC-SHA256 (`Jwt:Key` validada com mínimo de 32 bytes no startup — *fail-fast*) e comparação de senha em tempo constante (`CryptographicOperations.FixedTimeEquals`).
- **Motivo:** Elimina estado de sessão no servidor (essencial para escalar para múltiplas réplicas no Kubernetes) e previne *timing attacks*. Nenhum segredo é versionado no Git (`.env` e `k8s/02-secret.yaml` ignorados no `.gitignore`).

### ADR-03 — Isolamento do Serviço de Cotações e Tratamento de Falha Parcial
- **Decisão:** A integração externa com o Yahoo Finance foi isolada na `AssetManagerQuotesApi`, consumida pela `AssetManagerApi` via *Typed HttpClient* (`IHttpClientFactory`) com *timeout* explícito — tanto na sincronização em lote (`POST /api/ativos/atualizar-cotacoes`) quanto na consulta sob demanda (`GET /api/ativos/cotacao/{ticker}`) e na precificação automática no cadastro (`POST /api/ativos` com `precoAtual` omitido).
- **Motivo:** Evita *socket exhaustion*, isola mudanças de provedor externo e garante **degradação graciosa**: se a `QuotesApi` ficar indisponível, a API principal retorna `503 Service Unavailable` (`ProblemDetails`) apenas nos fluxos que dependem de cotação externa, mantendo login, listagem, edição e cadastro com preço manual 100% operacionais.

### ADR-04 — Cache em Memória (`IMemoryCache`) na `QuotesApi`
- **Decisão:** Cache de 2 minutos por ticker normalizado.
- **Motivo:** Reduz latência e evita *rate limit* na API externa. *(Trade-off conhecido: em escala com múltiplas réplicas da `QuotesApi`, a evolução natural é migrar para cache distribuído como Redis.)*

### ADR-05 — Containers *Multi-Stage* e Orquestração em Kubernetes
- **Decisão:** Dockerfiles *multi-stage* (.NET SDK → ASP.NET Runtime; Node → Nginx Alpine) e manifestos em `k8s/` com `Deployment` de 2 réplicas para a `api`, `initContainer` aguardando o banco, `PersistentVolumeClaim` para o SQL Server e `readinessProbe`/`livenessProbe` em `/health`.
- **Motivo:** Imagens menores e mais seguras em produção, separação clara entre ambiente local (`Docker Compose`) e ambiente orquestrado (`Kubernetes`), com alta disponibilidade e auto-recuperação (*self-healing*).

### ADR-06 — Microsserviço Stateless de Analytics em Python (FastAPI + Pandas)
- **Decisão:** Isolar os cálculos analíticos da carteira (patrimônio total, alocação por tipo, maior posição e índice HHI) em um microsserviço stateless em Python 3.12 (`AssetManagerAnalyticsApi`) usando FastAPI e Pandas, consumido exclusivamente pela `AssetManagerApi` via *Typed HttpClient* (`IAnalyticsClient` / `AnalyticsHttpClient`) em rede interna.
- **Motivo:** Aproveita o ecossistema Python/Pandas para análise quantitativa sem acoplar o serviço de analytics ao SQL Server ou à autenticação JWT. O frontend continua falando apenas com a `AssetManagerApi`, preservando a fronteira de segurança e garantindo degradação graciosa (`503 ProblemDetails`) caso o serviço de analytics fique indisponível.

### ADR-07 — Resolução Multi-Mercado por Heurística + Fallback e Consolidação Cambial em BRL na `QuotesApi`
- **Decisão:** Substituir a adição rígida do sufixo `.SA` em `YahooFinanceQuoteProvider` por resolução por heurística de padrão (símbolos explícitos com `.`/`-`/`=` sem fallback; padrão B3 `^[A-Z]{4}\d{1,2}[A-Z]?$` tentando `.SA` primeiro; demais tickers tentando o símbolo puro primeiro) com fallback estritamente restrito a `404`/vazio (nunca em `5xx`, `429` ou timeout). Quando a cotação obtida estiver em moeda estrangeira ISO (`^[A-Z]{3}$`), `QuoteService` consulta automaticamente `{MOEDA}BRL=X` com cache dedicado (`fx:{MOEDA}BRL`), converte `price` para `BRL` e expõe os metadados opcionais (`originalPrice`, `originalCurrency`, `exchangeRate`) de forma retrocompatível. A `AssetManagerApi` aplica defesa em profundidade rejeitando qualquer cotação cuja moeda não seja `BRL` ou com preço `< 0.01`.
- **Motivo:** Habilita o acompanhamento de ativos internacionais (ex.: `NVDA`, `NFLX`, `AAPL`, `VOO`) sem alterar o schema do SQL Server nem o contrato stateless da `AssetManagerAnalyticsApi`, mantendo patrimônio total, alocação por tipo e índice HHI matematicamente consistentes em `BRL` e evitando múltiplas consultas de câmbio em sincronizações em lote.
