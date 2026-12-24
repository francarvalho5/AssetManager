# AGENTS.md — Guia de Engenharia e Harness do AssetManager

Este arquivo define as regras operacionais, o fluxo **Spec-Driven Development (SDD)** e os comandos de verificação (**Harness**) para agentes de IA e desenvolvedores trabalhando neste repositório.

---

## 1. Mapa do Repositório

| Caminho | Responsabilidade |
| :--- | :--- |
| `AssetManagerApi/` | Backend principal (.NET 10, ASP.NET Core, EF Core, SQL Server, JWT) + `AssetManagerApi.Tests/` (xUnit) |
| `AssetManagerQuotesApi/` | Microsserviço de cotações B3 (.NET 10, Yahoo Finance, `IMemoryCache`) + `AssetManagerQuotesApi.Tests/` (xUnit) |
| `AssetManagerAnalyticsApi/` | Microsserviço stateless de analytics de carteira (Python 3.12, FastAPI, Pandas, `pytest`, `ruff`) |
| `AssetManagerWeb/` | Frontend SPA (React 19, TypeScript, Vite, `oxlint`) |
| `docs/SPEC.md` | Fonte da verdade viva dos requisitos funcionais, contratos e regras do sistema |
| `docs/ARCHITECTURE.md` | Diagrama de arquitetura, responsabilidades dos serviços e ADRs |
| `docs/specs/` | Especificações de novas features (`NNN-nome-da-feature.md`) baseadas em `_TEMPLATE.md` |
| `k8s/` e `docker-compose.yml` | Manifestos Kubernetes e orquestração local |
| `Makefile` | Ponto único de verificação local e no CI (`.github/workflows/ci.yml`) |

---

## 2. Fluxo de Git (Obrigatório)

1. **Antes de editar qualquer arquivo**, verifique `git status` e a branch atual.
2. **Nunca commite direto na `main`** nem reaproveite uma branch de outra tarefa/PR já concluído.
3. Crie sempre uma branch dedicada a partir da `main` atualizada (ex.: `feat/...`, `fix/...`, `chore/...`, `docs/...`).
4. Siga **Conventional Commits em inglês** (`feat(api): ...`, `fix(web): ...`, `docs: ...`, `chore: ...`).
5. **Nunca versione segredos** (`.env`, `k8s/02-secret.yaml`, chaves de API ou tokens).
6. **Execução manual de comandos Git de escrita:** agentes de IA **não devem executar** comandos que alteram o estado do Git (`git checkout -b`, `git add`, `git commit`, `git push`, etc.). O agente pode apenas consultar o estado (`git status`, `git diff`, `git log`) e deve fornecer os comandos prontos (ex.: criação de branch, `git add <arquivos>` e `git commit -m "..."`) para execução manual pelo usuário no terminal.

---

## 3. Fluxo Spec-Driven Development (SDD)

Para qualquer nova funcionalidade, novo serviço ou mudança de contrato de API:

1. **Leia o contexto vivo:** consulte `docs/SPEC.md` e `docs/ARCHITECTURE.md`.
2. **Especifique antes de codar:** crie `docs/specs/NNN-nome-da-feature.md` a partir de `docs/specs/_TEMPLATE.md`, definindo explicitamente **Escopo**, **Não-Escopo**, **Contratos**, **Casos de Borda** e **Critérios de Aceite Verificáveis**.
3. **Alinhe antes de implementar:** valide a spec antes de escrever código de produção.
4. **Implemente guiado pela spec:** cada critério de aceite deve ter cobertura de teste correspondente.
5. **Atualize a documentação viva:** ao concluir a feature, reflita os novos contratos em `docs/SPEC.md` e, se houver decisão estrutural nova, registre uma ADR em `docs/ARCHITECTURE.md`.

*(Correções pontuais de bug ou pequenos ajustes de manutenção não exigem spec dedicada, mas ainda exigem teste de regressão quando aplicável.)*

---

## 4. Harness de Verificação

Antes de declarar qualquer tarefa concluída, execute o harness completo:

```bash
make verify
```

Alvos disponíveis para feedback rápido durante o desenvolvimento:
- `make test-api` — build Release e testes xUnit da `AssetManagerApi`
- `make test-quotes` — build Release e testes xUnit da `AssetManagerQuotesApi`
- `make test-backend` — todos os testes .NET
- `make lint-analytics` — `ruff` na `AssetManagerAnalyticsApi`
- `make test-analytics` — testes `pytest` da `AssetManagerAnalyticsApi`
- `make check-analytics` — lint + testes do serviço Python de analytics
- `make lint-web` — `oxlint` no frontend (deve passar com **0 warnings**)
- `make test-web` — testes Vitest + Testing Library no frontend
- `make build-web` — type-check (`tsc -b`) + build Vite
- `make check-web` — lint + testes + build do frontend
- `make verify` — executa `test-backend` + `check-analytics` + `check-web`

**Regra:** o CI (`.github/workflows/ci.yml`) executa os mesmos alvos do `Makefile`. Nunca contorne falhas desabilitando testes, regras de lint ou checagens de tipo.

---

## 5. Convenções Técnicas Essenciais

- **Backend (.NET 10):**
  - Mantenha dependências externas e persistência atrás de interfaces (DI nativo), preservando testes determinísticos e offline.
  - Controllers devem permanecer finos; regras de negócio pertencem aos Services.
  - Valide entradas via DTOs e padronize erros com `ProblemDetails` (RFC 9457).
- **Frontend (React + TypeScript):**
  - Mantenha tipos em `src/types/` alinhados aos DTOs da API.
  - Não deixe erros de tipo nem warnings do `oxlint`.
- **Mudanças de escopo:** não introduza bibliotecas, serviços ou refatorações fora do que foi acordado na spec.
