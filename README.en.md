# AssetManager

[![CI](https://github.com/francarvalho5/AssetManager/actions/workflows/ci.yml/badge.svg)](https://github.com/francarvalho5/AssetManager/actions/workflows/ci.yml)

[🇧🇷 Português](./README.md) | **🇺🇸 English**

Full-stack financial asset portfolio management application built with **ASP.NET Core (.NET 10)**, **Entity Framework Core + SQL Server**, **JWT authentication**, **xUnit automated tests**, and a **React + TypeScript (Vite)** frontend.

---

## Architecture & Repository Structure

```text
AssetManager/
├── AssetManagerApi/              # Backend REST API (.NET 10)
│   ├── Controllers/              # REST endpoints (AuthController, AtivosController)
│   ├── Data/                     # AppDbContext (Entity Framework Core)
│   ├── DTOs/                     # Request/response contracts with validation
│   ├── Migrations/               # SQL Server migrations
│   ├── Models/                   # Domain entities (Ativo)
│   ├── Services/                 # Business logic (IAtivoService, ITokenService)
│   └── AssetManagerApi.Tests/    # Unit test suite (xUnit + EF Core InMemory)
├── AssetManagerWeb/              # Frontend SPA (React 19 + TypeScript + Vite)
│   └── src/
│       ├── components/           # Controlled asset form (AtivoForm)
│       ├── services/             # HTTP client with JWT and error parsing
│       └── types/                # TypeScript interfaces mirroring backend DTOs
├── .github/workflows/ci.yml      # CI pipeline (.NET tests + React lint/build)
└── ROADMAP.md                    # Project evolution plan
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

### Frontend (`AssetManagerWeb`)
- **Integrated JWT authentication:** login flow with token persistence and automatic handling of expired sessions (`401 Unauthorized`).
- **Full CRUD UI:** asset table with currency formatting (`BRL`), type filtering, create (`POST`), update (`PUT`), and delete (`DELETE`) with immediate UI state updates.
- **Clear user feedback:** loading states, retryable error banners, field-level API validation messages (`400` / `409`), and action confirmations.

---

## Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Backend** | C#, .NET 10, ASP.NET Core Web API, Entity Framework Core, JWT Bearer, Scalar / OpenAPI |
| **Database** | Microsoft SQL Server (via Docker) |
| **Frontend** | React 19, TypeScript, Vite, CSS |
| **Quality, Containers & CI** | xUnit, EF Core InMemory, oxlint, Docker, Docker Compose, Nginx, GitHub Actions |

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
- **.NET API:** `http://localhost:5134`
- **Scalar API docs:** `http://localhost:5134/scalar/v1`

To stop the containers while keeping database data persisted:
```bash
docker compose down
```

---

## Running Tests & Quality Checks

```bash
# Backend unit tests (.NET / xUnit)
dotnet test AssetManagerApi/AssetManagerApi.Tests/AssetManagerApi.Tests.csproj

# Frontend lint & production build (React / TypeScript)
cd AssetManagerWeb
npm run lint
npm run build
```

---

## Roadmap

See [ROADMAP.md](./ROADMAP.md) for the full progression plan:
- [x] Phase 1 — .NET Core Backend, EF Core + SQL Server, JWT Security & Unit Tests (`xUnit`)
- [x] Phase 2 — React + TypeScript Frontend with CORS & Full CRUD
- [x] Phase 3 (Day 7) — Docker & Docker Compose (full stack)
- [ ] Phase 3 (Days 8–9) — Microservices Architecture & Kubernetes Deployment
