# Spec NNN — Título da Feature

- **Status:** `Rascunho` | `Aprovada` | `Em implementação` | `Concluída`
- **Data:** AAAA-MM-DD
- **Serviços impactados:** `AssetManagerApi` | `AssetManagerQuotesApi` | `AssetManagerWeb` | *(outro)*

---

## 1. Contexto e Objetivo

Descreva em 2–4 linhas qual problema esta mudança resolve e por que ela gera valor.

---

## 2. Escopo

### Dentro do escopo
- Item 1
- Item 2

### Fora do escopo (Não-Escopo)
- O que explicitamente **não** será feito nesta entrega (evita *scope creep* durante a implementação).

---

## 3. Contratos e Interfaces

Descreva rotas HTTP, DTOs/schemas JSON, eventos ou tabelas/migrations envolvidos.

### Endpoints / Contratos
| Método | Rota | Autenticação | Status Esperados | Descrição |
| :--- | :--- | :---: | :--- | :--- |
| `GET` | `/api/...` | JWT | `200`, `401` | ... |

### Exemplo de Payload (Request / Response)
```json
{
  "exemplo": "valor"
}
```

---

## 4. Regras de Negócio e Casos de Borda

- **Regra 1:** ...
- **Caso de borda 1 (ex.: entrada inválida, serviço externo fora do ar, lista vazia):** comportamento esperado e status HTTP.

---

## 5. Critérios de Aceite Verificáveis

Cada item abaixo deve poder ser validado por um teste automatizado ou verificação objetiva:

- [ ] **CA-01:** Dado `<contexto>`, quando `<ação>`, então `<resultado esperado>`.
- [ ] **CA-02:** Dado `<contexto>`, quando `<ação inválida>`, então retorna `<status/erro esperado>`.
- [ ] **CA-03:** `make verify` passa sem erros ou warnings.

---

## 6. Impacto em Documentação e Infraestrutura

- [ ] Atualizar `docs/SPEC.md` com os novos requisitos/contratos.
- [ ] Registrar ADR em `docs/ARCHITECTURE.md` (se houver decisão arquitetural relevante).
- [ ] Atualizar `docker-compose.yml`, `k8s/`, `.env.example` ou `Makefile` (se aplicável).
