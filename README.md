# AssetManager

[![CI](https://github.com/francarvalho5/AssetManager/actions/workflows/ci.yml/badge.svg)](https://github.com/francarvalho5/AssetManager/actions/workflows/ci.yml)

**🇧🇷 Português** | [🇺🇸 English](./README.en.md)

Aplicação full-stack para gerenciamento de carteira de ativos financeiros, desenvolvida com **ASP.NET Core (.NET 10)**, **Entity Framework Core + SQL Server**, **autenticação JWT**, **testes automatizados com xUnit** e **frontend em React + TypeScript (Vite)**.

---

## Arquitetura e Estrutura do Repositório

```text
AssetManager/
├── AssetManagerApi/              # Backend REST API principal (.NET 10)
│   ├── Controllers/              # Endpoints REST (AuthController, AtivosController)
│   ├── Data/                     # AppDbContext (Entity Framework Core)
│   ├── DTOs/                     # Contratos de entrada/saída com validação
│   ├── Migrations/               # Migrations do SQL Server
│   ├── Models/                   # Entidades de domínio (Ativo)
│   ├── Services/                 # Regras de negócio, JWT e HttpClient para QuotesApi
│   └── AssetManagerApi.Tests/    # Testes unitários (xUnit + EF Core InMemory)
├── AssetManagerQuotesApi/        # Microsserviço de cotações reais (.NET 10)
│   ├── Controllers/              # Endpoint GET /api/quotes/{ticker}
│   ├── Models/                   # Contrato de cotação (QuoteDto)
│   ├── Services/                 # Provedor Yahoo Finance + cache em memória
│   └── AssetManagerQuotesApi.Tests/ # Testes unitários offline (xUnit)
├── AssetManagerWeb/              # Frontend SPA (React 19 + TypeScript + Vite)
│   └── src/
│       ├── components/           # Formulário controlado (AtivoForm)
│       ├── services/             # Cliente HTTP com tratamento de erros e JWT
│       └── types/                # Interfaces TypeScript espelhando os DTOs
├── k8s/                          # Manifestos Kubernetes (Deployments, Services, PVC, Probes)
├── docs/                         # Documentação técnica (ARCHITECTURE.md e SPEC.md)
├── .github/workflows/ci.yml      # Pipeline de CI (testes .NET + lint/build React)
├── docker-compose.yml            # Orquestração local (SQL Server + APIs + Web)
└── .env.example                  # Modelo de variáveis de ambiente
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
- **Integração entre microsserviços:** consome a `AssetManagerQuotesApi` via `IHttpClientFactory` (`POST /api/ativos/atualizar-cotacoes`) com tratamento de falhas parciais (`503 Service Unavailable`) e endpoint `/health`.

### Microsserviço de Cotações (`AssetManagerQuotesApi`)
- **Cotações reais de mercado:** consulta cotações da B3 no Yahoo Finance (sufixo `.SA` automático) com **cache em memória** (`IMemoryCache`) para reduzir latência e evitar *rate limit*.
- **Isolamento e resiliência:** serviço independente com `/health`, container próprio e testes unitários offline (`xUnit`).

### Frontend (`AssetManagerWeb`)
- **Autenticação JWT integrada:** fluxo de login com persistência de token e tratamento automático de sessão expirada (`401 Unauthorized`).
- **CRUD completo + Cotações reais:** listagem em tabela com formatação monetária (`BRL`), filtro por tipo, cadastro (`POST`), edição (`PUT`), exclusão (`DELETE`) e botão **Atualizar cotações**.
- **Feedback claro ao usuário:** estados de carregamento (`loading`), erro com retentativa, mensagens de validação por campo vindas da API (`400` / `409`) e confirmações visuais.

---

## Stack Tecnológica

| Camada | Tecnologias |
| :--- | :--- |
| **Backend** | C#, .NET 10, ASP.NET Core Web API, Entity Framework Core, JWT Bearer, Scalar / OpenAPI |
| **Banco de Dados** | Microsoft SQL Server (via Docker) |
| **Frontend** | React 19, TypeScript, Vite, CSS |
| **Qualidade, Containers & CI** | xUnit, EF Core InMemory, oxlint, Docker, Docker Compose, Kubernetes, Nginx, GitHub Actions |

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
| `POST` | `/api/ativos/atualizar-cotacoes` | JWT | Sincroniza preços com a `AssetManagerQuotesApi` (`200` / `503`) |
| `GET` | `/api/quotes/{ticker}` *(porta `5200`)* | Pública | Consulta cotação real na `AssetManagerQuotesApi` (`200` / `404` / `503`) |
| `GET` | `/health` *(portas `5134` e `5200`)* | Pública | Health check dos microsserviços |

---

## Como Executar Localmente

Pré-requisito: [Docker](https://www.docker.com/) com Docker Compose.

```bash
# 1. Crie o arquivo de variáveis de ambiente a partir do exemplo
cp .env.example .env

# 2. Suba SQL Server + API .NET (migrations automáticas) + Frontend React
docker compose up --build -d
```

- **Frontend React:** `http://localhost:5173` (credenciais padrão definidas no `.env`: `admin` / `Admin@2026!`)
- **API Principal (.NET):** `http://localhost:5134` (Scalar: `/scalar/v1` | Health: `/health`)
- **Microsserviço de Cotações (.NET):** `http://localhost:5200` (Scalar: `/scalar/v1` | Health: `/health`)

Para encerrar os containers mantendo os dados do banco:
```bash
docker compose down
```

### Deploy Local com Kubernetes (`k8s/`)

Com um cluster local ativo (ex.: Kubernetes do Docker Desktop):

```bash
# 1. Construir as imagens locais
docker build -t assetmanager-api:local ./AssetManagerApi
docker build -t assetmanager-quotes-api:local ./AssetManagerQuotesApi
docker build -t assetmanager-web:local --build-arg VITE_API_URL=http://localhost:5134 ./AssetManagerWeb

# 2. Criar o Secret local a partir do modelo
cp k8s/02-secret.yaml.example k8s/02-secret.yaml

# 3. Aplicar todos os manifestos (Namespace, ConfigMap, Secret, SQL Server, QuotesApi, API com 2 réplicas e Web)
kubectl apply -f k8s/

# 4. Acompanhar os Pods
kubectl get pods -n assetmanager
```

Para remover todos os recursos do cluster:
```bash
kubectl delete namespace assetmanager
```

---

## Testes e Verificação de Qualidade

```bash
# Testes unitários dos microsserviços (.NET / xUnit)
dotnet test AssetManagerApi/AssetManagerApi.Tests/AssetManagerApi.Tests.csproj
dotnet test AssetManagerQuotesApi/AssetManagerQuotesApi.Tests/AssetManagerQuotesApi.Tests.csproj

# Lint e build de produção do frontend (React / TypeScript)
cd AssetManagerWeb
npm run lint
npm run build
```

---

## Documentação Técnica

- **[Arquitetura e Decisões Técnicas (ADRs)](./docs/ARCHITECTURE.md):** diagrama da arquitetura, responsabilidades de cada serviço e justificativas das decisões técnicas.
- **[Especificação Funcional e Técnica](./docs/SPEC.md):** requisitos funcionais, regras de negócio, validações e requisitos não-funcionais.
