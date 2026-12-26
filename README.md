# AssetManager

[![CI](https://github.com/francarvalho5/AssetManager/actions/workflows/ci.yml/badge.svg)](https://github.com/francarvalho5/AssetManager/actions/workflows/ci.yml)

**🇧🇷 Português** | [🇺🇸 English](./README.en.md)

Aplicação full-stack de gestão de carteira de ativos financeiros com arquitetura de microsserviços: **ASP.NET Core (.NET 10)**, **Entity Framework Core + SQL Server**, **Python 3.12 (FastAPI + Pandas)**, **autenticação JWT** e **frontend em React 19 + TypeScript (Vite)**.

---

## Estrutura do Repositório

```text
AssetManager/
├── AssetManagerApi/            # Backend REST principal (.NET 10, EF Core, SQL Server, JWT) + xUnit
├── AssetManagerQuotesApi/      # Microsserviço de cotações B3/Globais + câmbio BRL (.NET 10) + xUnit
├── AssetManagerAnalyticsApi/   # Microsserviço stateless de analytics (Python 3.12, FastAPI, Pandas) + pytest
├── AssetManagerWeb/            # Frontend SPA (React 19, TypeScript, Vite) + oxlint + Vitest
├── k8s/                        # Manifestos Kubernetes (Deployments, Services, PVC, Probes)
├── docs/                       # SPEC.md, ARCHITECTURE.md (ADRs) e docs/specs/ (SDD)
├── Makefile                    # Harness único de verificação local e CI (make verify)
├── docker-compose.yml          # Orquestração local completa (SQL Server + 3 APIs + Web)
└── .env.example                # Modelo de variáveis de ambiente
```

---

## Principais Funcionalidades

- **API Principal (`AssetManagerApi`):** CRUD RESTful de ativos com `Quantidade`, precificação automática opcional no cadastro (`POST /api/ativos`), proxy autenticado de cotação (`GET /api/ativos/cotacao/{ticker}`), sincronização em lote (`POST /api/ativos/atualizar-cotacoes`), analytics da carteira (`GET /api/ativos/analytics`), JWT Bearer, `ProblemDetails` (RFC 9457) e OpenAPI/Scalar (`/scalar/v1`).
- **Cotações Multi-Mercado e Câmbio (`AssetManagerQuotesApi`):** consulta cotações da **B3 e mercados internacionais** no Yahoo Finance por heurística de ticker com fallback seguro apenas em `404`/vazio. Cotações em moeda estrangeira (ex.: `USD`, `EUR`) são convertidas automaticamente para `BRL` via `{MOEDA}BRL=X` com cache em memória (`IMemoryCache`) para cotações e câmbio.
- **Analytics Quantitativo (`AssetManagerAnalyticsApi`):** microsserviço stateless em FastAPI + Pandas que calcula patrimônio total, posições ordenadas, alocação por tipo, maior posição e índice de concentração **HHI** (`0..10000`), com degradação graciosa (`503`) em caso de indisponibilidade.
- **Interface Web (`AssetManagerWeb`):** login JWT, tabela com `Quantidade` e `Valor Total` em `BRL`, filtro por tipo, cadastro com busca de cotação sob demanda (exibindo detalhamento da conversão cambial para ativos internacionais) ou precificação automática, painel analítico com barras de alocação e alternância entre tema claro/escuro.

---

## Stack Tecnológica

| Camada | Tecnologias |
| :--- | :--- |
| **Backend (.NET)** | C#, .NET 10, ASP.NET Core, Entity Framework Core, JWT Bearer, `IMemoryCache`, Scalar |
| **Analytics (Python)** | Python 3.12, FastAPI, Pandas, `ruff`, `pytest` |
| **Banco de Dados** | Microsoft SQL Server 2022 |
| **Frontend** | React 19, TypeScript, Vite, `oxlint`, Vitest, Testing Library |
| **Infra & CI** | Docker, Docker Compose, Kubernetes, Nginx, Makefile, GitHub Actions |

---

## Endpoints Principais

| Método | Rota | Autenticação | Descrição |
| :--- | :--- | :---: | :--- |
| `POST` | `/api/auth/login` | Pública | Autentica e retorna token JWT |
| `GET` | `/api/ativos` | JWT | Lista ativos (suporta `?tipo=...`) |
| `GET` | `/api/ativos/{id}` | JWT | Consulta ativo por ID |
| `POST` | `/api/ativos` | JWT | Cadastra ativo (`precoAtual` opcional para precificação automática em `BRL`) |
| `PUT` | `/api/ativos/{id}` | JWT | Atualiza ativo existente |
| `DELETE` | `/api/ativos/{id}` | JWT | Remove ativo |
| `GET` | `/api/ativos/cotacao/{ticker}` | JWT | Consulta cotação em `BRL` (com metadados cambiais quando convertido) |
| `POST` | `/api/ativos/atualizar-cotacoes` | JWT | Sincroniza cotações B3 e internacionais em `BRL` |
| `GET` | `/api/ativos/analytics` | JWT | Retorna métricas de patrimônio, alocação e HHI |
| `GET` | `/api/quotes/{ticker}` *(porta `5200`)* | Interna | Endpoint direto da `AssetManagerQuotesApi` |
| `POST` | `/api/analytics/portfolio` *(porta `5300`)* | Interna | Endpoint direto da `AssetManagerAnalyticsApi` |
| `GET` | `/health` *(portas `5134`, `5200`, `5300`)* | Pública | Health check dos microsserviços |

---

## Como Executar Localmente

Pré-requisito: [Docker](https://www.docker.com/) com Docker Compose.

```bash
cp .env.example .env
docker compose up --build -d
```

- **Frontend Web:** `http://localhost:5173` (credenciais padrão no `.env`: `admin` / `Admin@2026!`)
- **API Principal (.NET):** `http://localhost:5134` (`/scalar/v1` | `/health`)
- **Quotes API (.NET):** `http://localhost:5200` (`/scalar/v1` | `/health`)
- **Analytics API (Python):** `http://localhost:5300` (`/health`)

Para encerrar mantendo os dados do banco:
```bash
docker compose down
```

### Deploy Local com Kubernetes (`k8s/`)

```bash
docker build -t assetmanager-api:local ./AssetManagerApi
docker build -t assetmanager-quotes-api:local ./AssetManagerQuotesApi
docker build -t assetmanager-analytics-api:local ./AssetManagerAnalyticsApi
docker build -t assetmanager-web:local --build-arg VITE_API_URL=http://localhost:5134 ./AssetManagerWeb

cp k8s/02-secret.yaml.example k8s/02-secret.yaml
kubectl apply -f k8s/
kubectl get pods -n assetmanager
```

---

## Testes e Verificação de Qualidade

O projeto utiliza um harness único no [Makefile](./Makefile) (o mesmo executado no CI):

```bash
make verify          # Executa toda a suíte (.NET + Python + Web)
make test-backend    # xUnit em Release (AssetManagerApi + AssetManagerQuotesApi)
make check-analytics # ruff + pytest (AssetManagerAnalyticsApi)
make check-web       # oxlint (0 warnings) + Vitest + tsc -b + Vite build
```

---

## Documentação Técnica

- **[Especificação Viva (`SPEC.md`)](./docs/SPEC.md):** requisitos funcionais, regras de negócio e validações.
- **[Arquitetura e ADRs (`ARCHITECTURE.md`)](./docs/ARCHITECTURE.md):** diagrama de microsserviços e decisões arquiteturais.
- **[Specs de Features (`docs/specs/`)](./docs/specs/):** especificações detalhadas seguindo Spec-Driven Development (SDD).
