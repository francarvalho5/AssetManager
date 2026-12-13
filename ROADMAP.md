# Roadmap de 10 Dias — Projeto AssetManager

Plano prático de evolução full-stack cobrindo **REST APIs, .NET 10, SQL Server, React + TypeScript, Docker, Microsserviços, Kubernetes, Segurança, CI/CD e AI-driven development**.

> [!TIP]
> **Sobre a estrutura dos projetos:** Nos **Dias 1 a 4** evoluímos a `AssetManagerApi`. A partir do **Dia 5**, criamos projetos separados (o frontend `AssetManagerWeb` em React e o microsserviço `AssetManagerQuotesApi`) que se integram formando um mini-ecossistema completo.

---

## Fase 1 — Backend .NET Core, Banco de Dados e Segurança (`AssetManagerApi`)

### Dia 1 — Fundamentos de REST API & .NET Core *(Concluído)*
- Verbos HTTP (`GET`, `POST`, `PUT`, `DELETE`) e status codes (`200`, `201`, `204`, `400`, `404`).
- Estrutura básica: `Models`, `Services` (com interface `IAtivoService`), `Controllers` e Injeção de Dependência no `Program.cs`.
- CRUD de ativos funcionando em memória.

### Dia 2 — Boas Práticas de API & Documentação *(Concluído)*
- **DTOs (Data Transfer Objects):** separação do modelo de entrada (`AtivoRequestDto`, sem `Id`) do modelo de domínio (`Ativo`).
- **Regras de negócio & Query Strings:** filtro `GET /api/ativos?tipo=Acao`, normalização de `Ticker` e bloqueio de duplicidade retornando **`409 Conflict`**.
- **Interface visual OpenAPI:** **Scalar** configurado em `/scalar/v1` para testar todos os endpoints pelo navegador.

### Dia 3 — SQL Server + Entity Framework Core (via Docker) *(Concluído)*
- **SQL Server 2022** rodando localmente em container **Docker** no WSL.
- **Entity Framework Core** (`Microsoft.EntityFrameworkCore.SqlServer`) com `AppDbContext`.
- **Migrations** (`InitialCreate`) e implementação `AtivoDbService : IAtivoService` registrada via Injeção de Dependência no `Program.cs`.

### Dia 4 — Segurança da Informação & Testes Automatizados (`xUnit`) *(Concluído)*
- **Segurança:** autenticação stateless com **JWT Bearer** (`POST /api/auth/login`, `401 Unauthorized` em rotas protegidas), comparação de senha em tempo constante (`FixedTimeEquals`), segredos isolados com `User Secrets` / variáveis de ambiente e tratamento global de erros com `ProblemDetails` (RFC 9457).
- **Testes:** projeto `AssetManagerApi.Tests` com **xUnit** + `EF Core InMemory` (15 testes unitários cobrindo `AtivoDbService` e `TokenService`).
- **Prática AI-driven:** geração e revisão crítica de casos de borda.

---

## Fase 2 — Frontend com React (`AssetManagerWeb`)

### Dia 5 — Criando o Projeto React + Leitura da API *(Concluído)*
- Novo projeto **React 19 + TypeScript** (com **Vite**) em `AssetManagerWeb/`.
- Política de **CORS** configurada na `AssetManagerApi` para liberar o frontend.
- Fluxo de login JWT e consumo de `GET /api/ativos` com filtro por tipo, tabela formatada (`BRL`) e estados de carregamento (`loading`), erro e lista vazia.

### Dia 6 — CRUD Completo no React *(Concluído)*
- Componente de formulário controlado (`AtivoForm`) para cadastrar novo ativo (`POST`), editar dados/preço (`PUT`) e excluir (`DELETE`).
- Atualização dinâmica da interface e tratamento de mensagens de validação vindas da API (`400 Bad Request` por campo e `409 Conflict`).
- *Extra:* documentação bilíngue (`README.md` em PT e `README.en.md` em EN) e pipeline de **CI no GitHub Actions** (`.github/workflows/ci.yml`).

---

## Fase 3 — Containers, Microsserviços e Kubernetes

### Dia 7 — Docker & Docker Compose *(Concluído)*
- `Dockerfile` *multi-stage* para a `AssetManagerApi` (.NET SDK → ASP.NET Runtime) e para o `AssetManagerWeb` (Node → **Nginx** servindo `dist/`).
- Migrations automáticas do EF Core no startup da API e arquivo `.env.example` para facilitar o setup.
- `docker-compose.yml` na raiz subindo **SQL Server (com healthcheck e volume persistente) + API .NET + Frontend React** com um único comando (`docker compose up --build -d`).

### Dia 8 — Arquitetura de Microsserviços (`AssetManagerQuotesApi`) *(Concluído)*
- Novo microsserviço independente **`AssetManagerQuotesApi`** (.NET 10) consultando cotações reais da B3 no **Yahoo Finance** (sufixo `.SA` automático) com **cache em memória** (`IMemoryCache`) e testes unitários offline (`AssetManagerQuotesApi.Tests`).
- Comunicação HTTP serviço-a-serviço via `IHttpClientFactory` (`QuotesHttpClient` → `POST /api/ativos/atualizar-cotacoes`) e endpoints `/health` em ambos os serviços.
- Tratamento de **falhas parciais** (`503 Service Unavailable` quando a `QuotesApi` está offline, preservando o restante da aplicação), botão **Atualizar cotações** e alternância de **tema claro/escuro** no React.

### Dia 9 — Kubernetes na Prática
- Blocos fundamentais: **Pod**, **Deployment**, **Service**, **ConfigMap** e **Secret**.
- Subir um cluster local no WSL (`kind` ou `minikube`) e fazer o deploy da `AssetManagerApi` e da `AssetManagerQuotesApi` com manifestos YAML (`deployment.yaml`, `service.yaml`, *health probes* em `/health`), escalando réplicas (`replicas: 2`).

---

## Fase 4 — Consolidação e Revisão Final

### Dia 10 — Revisão Crítica, Documentação & Simulado Técnico
- Atualizar os `README.md` / `README.en.md` com instruções de Kubernetes e decisões arquiteturais finais.
- Checklist de revisão de segurança, observabilidade e qualidade de código.
- Simulado de perguntas técnicas sobre o projeto: *"Por que você usou interface no Service?"*, *"Como funciona a comunicação e falha parcial entre seus microsserviços?"*, *"Onde o Docker, o CI e o Kubernetes entram?"*.
