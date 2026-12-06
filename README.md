# AssetManager

[![CI](https://github.com/francarvalho5/AssetManager/actions/workflows/ci.yml/badge.svg)](https://github.com/francarvalho5/AssetManager/actions/workflows/ci.yml)

**🇧🇷 Português** | [🇺🇸 English](./README.en.md)

Aplicação full-stack para gerenciamento de carteira de ativos financeiros, desenvolvida com **ASP.NET Core (.NET 10)**, **Entity Framework Core + SQL Server**, **autenticação JWT**, **testes automatizados com xUnit** e **frontend em React + TypeScript (Vite)**.

---

## Arquitetura e Estrutura do Repositório

```text
AssetManager/
├── AssetManagerApi/              # Backend REST API (.NET 10)
│   ├── Controllers/              # Endpoints REST (AuthController, AtivosController)
│   ├── Data/                     # AppDbContext (Entity Framework Core)
│   ├── DTOs/                     # Contratos de entrada/saída com validação
│   ├── Migrations/               # Migrations do SQL Server
│   ├── Models/                   # Entidades de domínio (Ativo)
│   ├── Services/                 # Regras de negócio (IAtivoService, ITokenService)
│   └── AssetManagerApi.Tests/    # Testes unitários (xUnit + EF Core InMemory)
├── AssetManagerWeb/              # Frontend SPA (React 19 + TypeScript + Vite)
│   └── src/
│       ├── components/           # Formulário controlado (AtivoForm)
│       ├── services/             # Cliente HTTP com tratamento de erros e JWT
│       └── types/                # Interfaces TypeScript espelhando os DTOs
├── .github/workflows/ci.yml      # Pipeline de CI (testes .NET + lint/build React)
└── ROADMAP.md                    # Plano de evolução do projeto
```

---

## Principais Funcionalidades

### Backend (`AssetManagerApi`)
- **CRUD RESTful completo** de ativos financeiros (`/api/ativos`) com filtro por tipo (`GET /api/ativos?tipo=Acao`).
- **Regras de negócio e validação:** normalização automática de `Ticker`, bloqueio de duplicidade retornando `409 Conflict`, validação de DTOs retornando `400 Bad Request` e tratamento global de erros com `ProblemDetails` (RFC 9457).
- **Persistência:** Entity Framework Core com SQL Server e Migrations.
- **Segurança:** autenticação stateless via **JWT Bearer** (`POST /api/auth/login`), comparação de senha em tempo constante (`CryptographicOperations.FixedTimeEquals`), segredos isolados via `User Secrets` / variáveis de ambiente e política de **CORS** restrita às origens autorizadas.
- **Documentação interativa:** OpenAPI + **Scalar** disponível em ambiente de desenvolvimento (`/scalar/v1`).
- **Testes automatizados:** suíte de 15 testes unitários em **xUnit** cobrindo regras de negócio (`AtivoDbService`) e geração/validação de tokens (`TokenService`).

### Frontend (`AssetManagerWeb`)
- **Autenticação JWT integrada:** fluxo de login com persistência de token e tratamento automático de sessão expirada (`401 Unauthorized`).
- **CRUD completo na interface:** listagem em tabela com formatação monetária (`BRL`), filtro por tipo, cadastro (`POST`), edição (`PUT`) e exclusão (`DELETE`) com atualização dinâmica da interface.
- **Feedback claro ao usuário:** estados de carregamento (`loading`), erro com retentativa, mensagens de validação por campo vindas da API (`400` / `409`) e confirmações visuais.

---

## Stack Tecnológica

| Camada | Tecnologias |
| :--- | :--- |
| **Backend** | C#, .NET 10, ASP.NET Core Web API, Entity Framework Core, JWT Bearer, Scalar / OpenAPI |
| **Banco de Dados** | Microsoft SQL Server (via Docker) |
| **Frontend** | React 19, TypeScript, Vite, CSS |
| **Qualidade & CI** | xUnit, EF Core InMemory, oxlint, GitHub Actions |

---

## Endpoints Principais

| Método | Rota | Autenticação | Descrição |
| :--- | :--- | :---: | :--- |
| `POST` | `/api/auth/login` | Pública | Autentica e retorna o token JWT |
| `GET` | `/api/ativos` | JWT | Lista todos os ativos (suporta `?tipo=...`) |
| `GET` | `/api/ativos/{id}` | JWT | Busca um ativo por ID |
| `POST` | `/api/ativos` | JWT | Cadastra um novo ativo (`201` / `400` / `409`) |
| `PUT` | `/api/ativos/{id}` | JWT | Atualiza um ativo existente (`204` / `400` / `404` / `409`) |
| `DELETE` | `/api/ativos/{id}` | JWT | Remove um ativo (`204` / `404`) |

---

## Como Executar Localmente

### Pré-requisitos
- [.NET 10 SDK](https://dotnet.microsoft.com/)
- [Node.js (LTS)](https://nodejs.org/)
- [Docker](https://www.docker.com/) (para rodar o SQL Server localmente)

### 1. Subir o SQL Server via Docker
```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=SuaSenhaForte!123" \
  -p 1433:1433 --name sqlserver-assetmanager \
  -d mcr.microsoft.com/mssql/server:2022-latest
```

### 2. Configurar os segredos da API (`User Secrets`)
Na raiz do repositório, configure a string de conexão, a chave JWT (mínimo 32 caracteres) e as credenciais de login:

```bash
dotnet user-secrets --project AssetManagerApi/AssetManagerApi.csproj set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=AssetManagerDb;User Id=sa;Password=SuaSenhaForte!123;TrustServerCertificate=True;"
dotnet user-secrets --project AssetManagerApi/AssetManagerApi.csproj set "Jwt:Key" "ChaveSecretaSuperSeguraComMaisDe32Bytes!"
dotnet user-secrets --project AssetManagerApi/AssetManagerApi.csproj set "Auth:DemoUser" "admin"
dotnet user-secrets --project AssetManagerApi/AssetManagerApi.csproj set "Auth:DemoPassword" "SuaSenhaDeLogin123!"
```

### 3. Aplicar Migrations e iniciar o Backend
```bash
dotnet ef database update --project AssetManagerApi/AssetManagerApi.csproj
dotnet run --project AssetManagerApi/AssetManagerApi.csproj
```
- API disponível em: `http://localhost:5134`
- Documentação Scalar: `http://localhost:5134/scalar/v1`

### 4. Iniciar o Frontend React
Em outro terminal:
```bash
cd AssetManagerWeb
npm install
npm run dev
```
- Interface disponível em: `http://localhost:5173`

---

## Testes e Verificação de Qualidade

```bash
# Testes unitários do backend (.NET / xUnit)
dotnet test AssetManagerApi/AssetManagerApi.Tests/AssetManagerApi.Tests.csproj

# Lint e build de produção do frontend (React / TypeScript)
cd AssetManagerWeb
npm run lint
npm run build
```

---

## Próximos Passos (Roadmap)

O projeto segue em evolução contínua conforme o [ROADMAP.md](./ROADMAP.md):
- [x] Fase 1 — Backend .NET Core, EF Core + SQL Server, Segurança JWT e Testes Unitários (`xUnit`)
- [x] Fase 2 — Frontend React + TypeScript com CORS e CRUD completo
- [ ] Fase 3 — Docker Compose (stack completa), Arquitetura de Microsserviços e Deploy em Kubernetes
