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
| **Quality & CI** | xUnit, EF Core InMemory, oxlint, GitHub Actions |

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

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/)
- [Node.js (LTS)](https://nodejs.org/)
- [Docker](https://www.docker.com/) (to run SQL Server locally)

### 1. Start SQL Server with Docker
```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourStrongPassword!123" \
  -p 1433:1433 --name sqlserver-assetmanager \
  -d mcr.microsoft.com/mssql/server:2022-latest
```

### 2. Configure API Secrets (`User Secrets`)
From the repository root, configure the database connection string, JWT signing key (minimum 32 bytes), and login credentials:

```bash
dotnet user-secrets --project AssetManagerApi/AssetManagerApi.csproj set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=AssetManagerDb;User Id=sa;Password=YourStrongPassword!123;TrustServerCertificate=True;"
dotnet user-secrets --project AssetManagerApi/AssetManagerApi.csproj set "Jwt:Key" "SuperSecretJwtSigningKeyWithAtLeast32Bytes!"
dotnet user-secrets --project AssetManagerApi/AssetManagerApi.csproj set "Auth:DemoUser" "admin"
dotnet user-secrets --project AssetManagerApi/AssetManagerApi.csproj set "Auth:DemoPassword" "YourLoginPassword123!"
```

### 3. Apply Migrations & Run Backend
```bash
dotnet ef database update --project AssetManagerApi/AssetManagerApi.csproj
dotnet run --project AssetManagerApi/AssetManagerApi.csproj
```
- API URL: `http://localhost:5134`
- Scalar API docs: `http://localhost:5134/scalar/v1`

### 4. Run React Frontend
In a separate terminal:
```bash
cd AssetManagerWeb
npm install
npm run dev
```
- Frontend URL: `http://localhost:5173`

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
- [ ] Phase 3 — Docker Compose (full stack), Microservices Architecture & Kubernetes Deployment
