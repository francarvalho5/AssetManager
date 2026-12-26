# AssetManager

[![CI](https://github.com/francarvalho5/AssetManager/actions/workflows/ci.yml/badge.svg)](https://github.com/francarvalho5/AssetManager/actions/workflows/ci.yml)

[🇧🇷 Português](./README.md) | **🇺🇸 English**

Full-stack financial portfolio management application built with a microservices architecture: **ASP.NET Core (.NET 10)**, **Entity Framework Core + SQL Server**, **Python 3.12 (FastAPI + Pandas)**, **JWT authentication**, and a **React 19 + TypeScript (Vite)** frontend.

---

## Repository Structure

```text
AssetManager/
├── AssetManagerApi/            # Main REST API (.NET 10, EF Core, SQL Server, JWT) + xUnit
├── AssetManagerQuotesApi/      # B3/Global quotes + BRL FX microservice (.NET 10) + xUnit
├── AssetManagerAnalyticsApi/   # Stateless portfolio analytics (Python 3.12, FastAPI, Pandas) + pytest
├── AssetManagerWeb/            # Frontend SPA (React 19, TypeScript, Vite) + oxlint + Vitest
├── k8s/                        # Kubernetes manifests (Deployments, Services, PVC, Probes)
├── docs/                       # SPEC.md, ARCHITECTURE.md (ADRs), and docs/specs/ (SDD)
├── Makefile                    # Unified verification harness for local dev and CI (make verify)
├── docker-compose.yml          # Full local orchestration (SQL Server + 3 APIs + Web)
└── .env.example                # Environment variables template
```

---

## Key Features

- **Main API (`AssetManagerApi`):** RESTful asset CRUD with `Quantidade`, optional automatic pricing on creation (`POST /api/ativos`), authenticated quote lookup (`GET /api/ativos/cotacao/{ticker}`), batch quote sync (`POST /api/ativos/atualizar-cotacoes`), portfolio analytics (`GET /api/ativos/analytics`), JWT Bearer auth, `ProblemDetails` (RFC 9457), and OpenAPI/Scalar (`/scalar/v1`).
- **Multi-Market Quotes & FX (`AssetManagerQuotesApi`):** fetches **B3 and international** quotes from Yahoo Finance using ticker-pattern heuristics with safe fallback on `404`/empty responses only. Foreign-currency quotes (e.g., `USD`, `EUR`) are automatically converted to `BRL` via `{CURRENCY}BRL=X` with in-memory caching (`IMemoryCache`) for both quotes and FX rates.
- **Quantitative Analytics (`AssetManagerAnalyticsApi`):** stateless FastAPI + Pandas microservice computing total equity, ranked positions, allocation by asset type, largest position, and **HHI** concentration index (`0..10000`), with graceful degradation (`503`) if unavailable.
- **Web Frontend (`AssetManagerWeb`):** JWT login, portfolio table with `Quantidade` and `Valor Total` in `BRL`, type filtering, creation form with on-demand quote preview (showing FX conversion details for international assets) or automatic pricing, analytics panel with allocation bars, and light/dark theme toggle.

---

## Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Backend (.NET)** | C#, .NET 10, ASP.NET Core, Entity Framework Core, JWT Bearer, `IMemoryCache`, Scalar |
| **Analytics (Python)** | Python 3.12, FastAPI, Pandas, `ruff`, `pytest` |
| **Database** | Microsoft SQL Server 2022 |
| **Frontend** | React 19, TypeScript, Vite, `oxlint`, Vitest, Testing Library |
| **Infra & CI** | Docker, Docker Compose, Kubernetes, Nginx, Makefile, GitHub Actions |

---

## Main Endpoints

| Method | Route | Auth | Description |
| :--- | :--- | :---: | :--- |
| `POST` | `/api/auth/login` | Public | Authenticates and returns a JWT token |
| `GET` | `/api/ativos` | JWT | Lists assets (supports `?tipo=...`) |
| `GET` | `/api/ativos/{id}` | JWT | Retrieves an asset by ID |
| `POST` | `/api/ativos` | JWT | Creates an asset (optional `precoAtual` for automatic `BRL` pricing) |
| `PUT` | `/api/ativos/{id}` | JWT | Updates an existing asset |
| `DELETE` | `/api/ativos/{id}` | JWT | Deletes an asset |
| `GET` | `/api/ativos/cotacao/{ticker}` | JWT | Fetches quote in `BRL` (with FX metadata when converted) |
| `POST` | `/api/ativos/atualizar-cotacoes` | JWT | Syncs B3 and international quotes in `BRL` |
| `GET` | `/api/ativos/analytics` | JWT | Returns equity, allocation, and HHI concentration metrics |
| `GET` | `/api/quotes/{ticker}` *(port `5200`)* | Internal | Direct `AssetManagerQuotesApi` endpoint |
| `POST` | `/api/analytics/portfolio` *(port `5300`)* | Internal | Direct `AssetManagerAnalyticsApi` endpoint |
| `GET` | `/health` *(ports `5134`, `5200`, `5300`)* | Public | Microservices health check |

---

## Running Locally

Prerequisite: [Docker](https://www.docker.com/) with Docker Compose.

```bash
cp .env.example .env
docker compose up --build -d
```

- **Web Frontend:** `http://localhost:5173` (default credentials in `.env`: `admin` / `Admin@2026!`)
- **Main API (.NET):** `http://localhost:5134` (`/scalar/v1` | `/health`)
- **Quotes API (.NET):** `http://localhost:5200` (`/scalar/v1` | `/health`)
- **Analytics API (Python):** `http://localhost:5300` (`/health`)

To stop containers while preserving database data:
```bash
docker compose down
```

### Local Kubernetes Deployment (`k8s/`)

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

## Testing & Quality Checks

The repository provides a unified harness in [Makefile](./Makefile) (matching CI):

```bash
make verify          # Runs full suite (.NET + Python + Web)
make test-backend    # xUnit in Release (AssetManagerApi + AssetManagerQuotesApi)
make check-analytics # ruff + pytest (AssetManagerAnalyticsApi)
make check-web       # oxlint (0 warnings) + Vitest + tsc -b + Vite build
```

---

## Technical Documentation

- **[Living Specification (`SPEC.md`)](./docs/SPEC.md):** functional requirements, business rules, and validations.
- **[Architecture & ADRs (`ARCHITECTURE.md`)](./docs/ARCHITECTURE.md):** microservices diagram and architectural decisions.
- **[Feature Specs (`docs/specs/`)](./docs/specs/):** detailed feature specifications following Spec-Driven Development (SDD).
