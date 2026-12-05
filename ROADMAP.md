# Roadmap de 10 Dias — Projeto AssetManager

Plano prático adaptado às tecnologias da vaga (**REST APIs, .NET Core, SQL Server, React, Docker, Kubernetes, Microsserviços, Segurança e AI-driven development**).

> [!TIP]
> **Sobre a estrutura dos projetos:** Nos **Dias 1 a 4** evoluímos o `AssetManagerApi` atual. A partir do **Dia 5**, criamos projetos separados (o frontend em React e um segundo microsserviço) que se integram com ele, formando um mini-ecossistema completo no seu portfólio.

---

## Fase 1 — Backend .NET Core, Banco de Dados e Segurança (`AssetManagerApi`)

### Dia 1 — Fundamentos de REST API & .NET Core *(Concluído)*
- Verbos HTTP (`GET`, `POST`, `PUT`, `DELETE`) e status codes (`200`, `201`, `204`, `400`, `404`).
- Estrutura básica: `Models`, `Services` (com interface `IAtivoService`), `Controllers` e Injeção de Dependência no `Program.cs`.
- CRUD de ativos funcionando em memória.

### Dia 2 — Boas Práticas de API & Documentação
- **DTOs (Data Transfer Objects):** separar o modelo de entrada (`CriarAtivoDto` / `AtualizarAtivoDto`, sem `Id`) do modelo completo.
- **Regras de negócio & Query Strings:** filtro `GET /api/ativos?tipo=Acao` e bloqueio de `Ticker` duplicado retornando **`409 Conflict`**.
- **Interface visual OpenAPI:** adicionar **Scalar** (ou Swagger UI) para testar todos os endpoints pelo navegador.

### Dia 3 — SQL Server + Entity Framework Core (via Docker)
- Subir um **SQL Server** localmente usando **Docker** no WSL (já praticando o básico de containers).
- Instalar **Entity Framework Core** (`Microsoft.EntityFrameworkCore.SqlServer`) e criar o `AppDbContext`.
- Gerar **Migrations** (`dotnet ef migrations add` / `database update`) e criar uma nova implementação `AtivoDbService : IAtivoService`, trocando apenas 1 linha no `Program.cs`.

### Dia 4 — Segurança da Informação & Testes Automatizados (`xUnit`)
- **Segurança:** implementar autenticação simples com **JWT** (`401 Unauthorized` em rotas protegidas), proteger segredos com `User Secrets` / variáveis de ambiente (nunca hardcoded no código) e revisar tratamento de erros.
- **Testes:** criar um projeto `AssetManagerApi.Tests` com **xUnit** testando regras do Service (criação, busca, duplicidade).
- **Prática AI-driven:** gerar testes com apoio da IA e **revisar criticamente** cada caso de borda.

---

## Fase 2 — Frontend com React (`AssetManagerWeb`)

### Dia 5 — Criando o Projeto React + Leitura da API
- Criar um novo projeto **React + TypeScript** (com Vite) em paralelo ao backend.
- Configurar **CORS** na `AssetManagerApi` para permitir chamadas do frontend.
- Consumir `GET /api/ativos` e exibir os ativos em uma tabela/lista com estados de carregamento (`loading`) e erro.

### Dia 6 — CRUD Completo no React
- Criar formulário controlado para cadastrar novo ativo (`POST`), editar preço (`PUT`) e excluir (`DELETE`).
- Atualizar a interface dinamicamente e tratar mensagens de validação vindas da API (`400` / `409`).

---

## Fase 3 — Containers, Microsserviços e Kubernetes

### Dia 7 — Docker & Docker Compose
- Escrever um `Dockerfile` multi-stage para a `AssetManagerApi` e um `Dockerfile` para o `AssetManagerWeb`.
- Criar um `docker-compose.yml` na raiz para subir **Frontend React + API .NET + SQL Server** juntos com um único comando (`docker compose up`).

### Dia 8 — Arquitetura de Microsserviços
- Criar uma segunda API pequena (ex.: `AssetManagerTransactionsApi` ou `AssetManagerQuotesApi`) para registrar compras/vendas ou consultar cotações.
- Fazer a comunicação HTTP entre os dois serviços via `HttpClient` (e adicionar endpoint `/health` para *health check*).
- Entender na prática a diferença entre monólito e microsserviços (bancos separados, contratos de API, falhas parciais).

### Dia 9 — Kubernetes na Prática
- Aprender os blocos fundamentais: **Pod**, **Deployment**, **Service**, **ConfigMap** e **Secret**.
- Subir um cluster local no WSL (`kind` ou `minikube`) e fazer o deploy da `AssetManagerApi` com manifestos YAML (`deployment.yaml` e `service.yaml`), escalando réplicas (`replicas: 2`).

---

## Fase 4 — Consolidação e Entrevista

### Dia 10 — Revisão Crítica, Documentação & Simulado Técnico
- Escrever um `README.md` claro (em **inglês**, alinhado ao requisito da vaga) explicando a arquitetura, como rodar com Docker/K8s e decisões técnicas.
- Checklist de revisão de segurança e qualidade de código.
- Simulado de perguntas técnicas sobre o projeto: *"Por que você usou interface no Service?"*, *"Como funciona a comunicação entre seus microsserviços?"*, *"Onde o Docker e o Kubernetes entram?"*.
