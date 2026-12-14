# AssetManager

[![CI](https://github.com/francarvalho5/AssetManager/actions/workflows/ci.yml/badge.svg)](https://github.com/francarvalho5/AssetManager/actions/workflows/ci.yml)

[🇧🇷 Português](./README.md) | **🇺🇸 English**

Full-stack financial asset portfolio management application built with **ASP.NET Core (.NET 10)**, **Entity Framework Core + SQL Server**, **JWT authentication**, **xUnit automated tests**, and a **React + TypeScript (Vite)** frontend.

---

## Architecture & Repository Structure

```text
AssetManager/
├── AssetManagerApi/              # Main Backend REST API (.NET 10)
│   ├── Controllers/              # REST endpoints (AuthController, AtivosController)
│   ├── Data/                     # AppDbContext (Entity Framework Core)
│   ├── DTOs/                     # Request/response contracts with validation
│   ├── Migrations/               # SQL Server migrations
│   ├── Models/                   # Domain entities (Ativo)
│   ├── Services/                 # Business logic, JWT, and QuotesApi HttpClient
│   └── AssetManagerApi.Tests/    # Unit test suite (xUnit + EF Core InMemory)
├── AssetManagerQuotesApi/        # Real-time Market Quotes Microservice (.NET 10)
│   ├── Controllers/              # GET /api/quotes/{ticker} endpoint
│   ├── Models/                   # Quote contract (QuoteDto)
│   ├── Services/                 # Yahoo Finance provider + in-memory cache
│   └── AssetManagerQuotesApi.Tests/ # Offline unit test suite (xUnit)
├── AssetManagerWeb/              # Frontend SPA (React 19 + TypeScript + Vite)
│   └── src/
│       ├── components/           # Controlled asset form (AtivoForm)
│       ├── services/             # HTTP client with JWT and error parsing
│       └── types/                # TypeScript interfaces mirroring backend DTOs
├── k8s/                          # Kubernetes manifests (Deployments, Services, PVC, Probes)
├── docs/                         # Technical documentation (ARCHITECTURE.md & SPEC.md)
├── .github/workflows/ci.yml      # CI pipeline (.NET tests + React lint/build)
├── docker-compose.yml            # Local orchestration (SQL Server + APIs + Web)
└── .env.example                  # Environment variables template
```

---

## Key Features

### Backend (`AssetManagerApi`)
- **Full RESTful CRUD** for financial assets (`/api/ativos`) with query-string filtering (`GET /api/ativos?tipo=Acao`).
- **Business rules & validation:** automatic `Ticker` normalization, duplicate ticker prevention returning `409 Conflict`, DTO validation returning `400 Bad Request`, and standardized error responses using `ProblemDetails` (RFC 9457).
- **Persistence:** Entity Framework Core with SQL Server and Migrations.
- **Security:** stateless **JWT Bearer** authentication (`POST /api/auth/login`), constant-time password comparison (`CryptographicOperations.FixedTimeEquals`), secrets managed via `User Secrets` / environment variables, and explicit **CORS** policy restricted to allowed origins.
- **Interactive API docs:** OpenAPI + **Scalar** available in development (`/scalar/v1`).
- **Automated testing:** 15 unit tests in **xUnit** covering business rules (`AtivoDbService`) and JWT generation/validation (`TokenService`).
- **Microservice communication:** consumes `AssetManagerQuotesApi` via `IHttpClientFactory` (`POST /api/ativos/atualizar-cotacoes`) with graceful partial-failure handling (`503 Service Unavailable`) and `/health` endpoint.

### Quotes Microservice (`AssetManagerQuotesApi`)
- **Live market quotes:** fetches B3 stock/FII/ETF quotes from Yahoo Finance (automatic `.SA` suffix) with **in-memory caching** (`IMemoryCache`) to reduce latency and avoid rate limits.
- **Isolation & resilience:** standalone service with `/health`, dedicated multi-stage Dockerfile, and offline unit tests (`xUnit`).

### Frontend (`AssetManagerWeb`)
- **Integrated JWT authentication:** login flow with token persistence and automatic handling of expired sessions (`401 Unauthorized`).
- **Full CRUD UI + Live Quotes:** asset table with currency formatting (`BRL`), type filtering, create (`POST`), update (`PUT`), delete (`DELETE`), and **Atualizar cotações** button.
- **Clear user feedback:** loading states, retryable error banners, field-level API validation messages (`400` / `409`), and action confirmations.

---

## Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Backend** | C#, .NET 10, ASP.NET Core Web API, Entity Framework Core, JWT Bearer, Scalar / OpenAPI |
| **Database** | Microsoft SQL Server (via Docker) |
| **Frontend** | React 19, TypeScript, Vite, CSS |
| **Quality, Containers & CI** | xUnit, EF Core InMemory, oxlint, Docker, Docker Compose, Kubernetes, Nginx, GitHub Actions |

---

## API Endpoints

| Method | Route | Auth | Description |
| :--- | :--- | :---: | :--- |
| `POST` | `/api/auth/login` | Public | Authenticates and returns a JWT token |
| `GET` | `/api/ativos` | JWT | Lists all assets (supports `?tipo=...`) |
| `GET` | `/api/ativos/{id}` | JWT | Retrieves an asset by ID |
| `POST` | `/api/ativos` | JWT | Creates a new asset (`201` / `400` / `409`) |
| `PUT` | `/api/ativos/{id}` | JWT | Updates an existing asset (`204` / `400` / `404` / `409`) |
| `DELETE` | `/api/ativos/{id}` | JWT | Deletes an asset (`204` / `404`) |
| `POST` | `/api/ativos/atualizar-cotacoes` | JWT | Syncs prices with `AssetManagerQuotesApi` (`200` / `503`) |
| `GET` | `/api/quotes/{ticker}` *(port `5200`)* | Public | Fetches live market quote from `AssetManagerQuotesApi` (`200` / `404` / `503`) |
| `GET` | `/health` *(ports `5134` & `5200`)* | Public | Microservices health check |

---

## Running Locally

Prerequisite: [Docker](https://www.docker.com/) with Docker Compose.

```bash
# 1. Create the environment file from the example template
cp .env.example .env

# 2. Start SQL Server + .NET API (automatic migrations) + React Frontend
docker compose up --build -d
```

- **React Frontend:** `http://localhost:5173` (default credentials in `.env`: `admin` / `Admin@2026!`)
- **Main .NET API:** `http://localhost:5134` (Scalar: `/scalar/v1` | Health: `/health`)
- **Quotes Microservice (.NET):** `http://localhost:5200` (Scalar: `/scalar/v1` | Health: `/health`)

To stop the containers while keeping database data persisted:
```bash
docker compose down
```

### Local Kubernetes Deployment (`k8s/`)

With a local cluster running (e.g., Docker Desktop Kubernetes):

```bash
# 1. Build local images
docker build -t assetmanager-api:local ./AssetManagerApi
docker build -t assetmanager-quotes-api:local ./AssetManagerQuotesApi
docker build -t assetmanager-web:local --build-arg VITE_API_URL=http://localhost:5134 ./AssetManagerWeb

# 2. Create the local Secret from the template
cp k8s/02-secret.yaml.example k8s/02-secret.yaml

# 3. Apply all manifests (Namespace, ConfigMap, Secret, SQL Server, QuotesApi, API with 2 replicas, and Web)
kubectl apply -f k8s/

# 4. Check Pods status
kubectl get pods -n assetmanager
```

To tear down all cluster resources:
```bash
kubectl delete namespace assetmanager
```

---

## Running Tests & Quality Checks

```bash
# Microservices unit tests (.NET / xUnit)
dotnet test AssetManagerApi/AssetManagerApi.Tests/AssetManagerApi.Tests.csproj
dotnet test AssetManagerQuotesApi/AssetManagerQuotesApi.Tests/AssetManagerQuotesApi.Tests.csproj

# Frontend lint & production build (React / TypeScript)
cd AssetManagerWeb
npm run lint
npm run build
```

---

## Technical Documentation

- **[Architecture & Design Decisions (ADRs)](./docs/ARCHITECTURE.md):** architecture diagram, service responsibilities, and technical decision records.
- **[Functional & Technical Specification](./docs/SPEC.md):** functional requirements, business rules, validation contracts, and non-functional requirements.
