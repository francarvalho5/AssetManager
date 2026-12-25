# Spec 002 — Precificação Automática no Cadastro de Ativos

- **Status:** `Implementada`
- **Data:** 2026-12-24
- **Serviços impactados:** `AssetManagerApi` | `AssetManagerWeb`

---

## 1. Contexto e Objetivo

Atualmente, ao cadastrar um novo ativo no **AssetManager**, o usuário é obrigado a digitar o campo `PrecoAtual` manualmente, mesmo que o sistema já disponha de integração com a `AssetManagerQuotesApi` para consultar cotações reais da B3.

Esta especificação adota uma **abordagem híbrida** para simplificar o cadastro sem perder flexibilidade nem resiliência:
1. No backend (`AssetManagerApi`), expor uma consulta autenticada de cotação por ticker (`GET /api/ativos/cotacao/{ticker}`) e tornar `precoAtual` opcional no `POST /api/ativos` (resolvendo automaticamente via `AssetManagerQuotesApi` quando omitido).
2. No frontend (`AssetManagerWeb`), manter o campo `Preço Atual` editável manualmente por padrão no cadastro, mas **opcional**: o usuário pode digitar o preço, clicar em **"Buscar cotação"** para pré-visualizar/preencher antes de salvar, ou simplesmente **deixar o campo em branco** e clicar em **"Cadastrar ativo"** para que a `AssetManagerApi` busque a cotação automaticamente no momento do cadastro (com fallback imediato para digitação manual caso a cotação não seja encontrada ou o serviço esteja indisponível).

---

## 2. Escopo

### Dentro do escopo
- **`AssetManagerApi` (.NET 10):**
  - Expor `GET /api/ativos/cotacao/{ticker}` (autenticado via JWT), reutilizando `IQuotesClient` (`QuotesHttpClient`) para manter a `AssetManagerQuotesApi` isolada na rede interna (ADR-03).
  - Atualizar `POST /api/ativos` para aceitar `precoAtual` opcional (`decimal?`) por meio de DTO dedicado (`CriarAtivoRequestDto`), mantendo `PUT /api/ativos/{id}` com `precoAtual` obrigatório.
  - Quando `precoAtual` for omitido (`null`) no `POST /api/ativos`, validar primeiro os demais campos e a unicidade do `ticker` (`409 Conflict`) e, em seguida, consultar `IQuotesClient.ObterCotacaoAsync(ticker)` para obter o preço automaticamente antes de persistir.
  - Padronizar erros de validação, ticker não encontrado (`404`/`422`) e indisponibilidade da `QuotesApi` (`503`) com `ProblemDetails` (RFC 9457).
  - Adicionar testes unitários e de integração (`xUnit` + `WebApplicationFactory`) cobrindo `GET /api/ativos/cotacao/{ticker}` e os fluxos manual, automático, `409`, `422` e `503` do `POST /api/ativos`.
- **`AssetManagerWeb` (React 19 + TypeScript):**
  - Adicionar tipo `QuoteResponse` em `src/types/ativo.ts` e função `buscarCotacao(ticker)` no serviço de API do frontend.
  - No `AtivoForm` (**apenas em modo de cadastro**):
    - Manter o campo `Preço Atual (R$)` editável manualmente por padrão, com indicação visual clara de que é opcional (ex.: dica *"Opcional — deixe em branco para buscar a cotação automaticamente"*).
    - Suportar os **3 fluxos de cadastro**:
      1. **Manual:** usuário digita o preço e clica em **"Cadastrar ativo"** (`precoAtual` numérico enviado no payload).
      2. **Pré-visualização sob demanda:** usuário clica no botão **"Buscar cotação"** (habilitado quando houver `ticker` preenchido e nenhuma requisição em andamento), consulta `GET /api/ativos/cotacao/{ticker}`, exibe estado de carregamento, preenche `Preço Atual` com o valor retornado (editável antes do envio) e mostra uma mensagem discreta de confirmação.
      3. **Automático no submit:** usuário deixa `Preço Atual` **em branco** e clica direto em **"Cadastrar ativo"** — o frontend envia `precoAtual: null` (ou omite o campo) para `POST /api/ativos`, delegando a precificação automática ao backend.
    - Em caso de `404`/`422` (ticker não encontrado) ou `503`/erro de rede (serviço indisponível) — tanto no botão **"Buscar cotação"** quanto no submit com preço em branco — exibir feedback inline claro orientando o preenchimento manual, sem limpar os demais campos do formulário.
  - Manter o modo de edição (`PUT /api/ativos/{id}`) 100% manual (`Preço Atual` obrigatório, sem botão de busca de cotação).
  - Adicionar testes de componente (`Vitest` + Testing Library) cobrindo busca bem-sucedida, submit com preço em branco enviando `precoAtual: null`, tratamento de `404`/`422`/`503`, estado de loading e ausência do botão no modo de edição.

### Fora do escopo (Não-Escopo)
- Alterações na `AssetManagerQuotesApi` (o contrato atual `GET /api/quotes/{ticker}` já atende integralmente a demanda).
- Busca automática de cotação ao editar um ativo (`PUT /api/ativos/{id}` continua exigindo `precoAtual` manual).
- Autopreenchimento de `Nome` ou `Tipo` do ativo a partir da API externa.
- Busca automática via *debounce* ao digitar ou ao perder foco (`onBlur`) no campo `Ticker` (o disparo na UI é explícito via clique no botão **"Buscar cotação"**).
- Alterações de schema no SQL Server ou novas migrations do EF Core.
- Diferenciação entre preço médio de compra e cotação atual de mercado.

---

## 3. Contratos e Interfaces

### 3.1 Endpoints HTTP (`AssetManagerApi`)

| Método | Rota | Autenticação | Status Esperados | Descrição |
| :--- | :--- | :---: | :--- | :--- |
| `GET` | `/api/ativos/cotacao/{ticker}` | JWT | `200`, `400`, `401`, `404`, `503` | Consulta a cotação atual de um ticker na `AssetManagerQuotesApi` |
| `POST` | `/api/ativos` | JWT | `201`, `400`, `401`, `409`, `422`, `503` | Cadastra novo ativo; se `precoAtual` for omitido (`null`), obtém o preço via `AssetManagerQuotesApi` |
| `PUT` | `/api/ativos/{id}` | JWT | `204`, `400`, `401`, `404`, `409` | Atualiza ativo existente (contrato inalterado; `precoAtual` permanece obrigatório) |

### 3.2 Exemplos de Payload

#### Response — `GET /api/ativos/cotacao/PETR4` (`200 OK`)
```json
{
  "ticker": "PETR4",
  "price": 38.50,
  "currency": "BRL",
  "source": "YahooFinance",
  "updatedAtUtc": "2026-12-24T21:50:00Z"
}
```

#### Request — `POST /api/ativos` com preço manual (compatível com contrato atual)
```json
{
  "ticker": "CDB-INTER",
  "nome": "CDB Liquidez Diária",
  "tipo": "RendaFixa",
  "precoAtual": 1000.00,
  "quantidade": 1
}
```

#### Request — `POST /api/ativos` com precificação automática (`precoAtual` omitido ou `null`)
```json
{
  "ticker": "PETR4",
  "nome": "Petrobras PN",
  "tipo": "Acao",
  "quantidade": 100
}
```

#### Response — `POST /api/ativos` (`201 Created`)
```json
{
  "id": 10,
  "ticker": "PETR4",
  "nome": "Petrobras PN",
  "tipo": "Acao",
  "precoAtual": 38.50,
  "quantidade": 100
}
```

#### Response de erro — Ticker não encontrado no `POST /api/ativos` automático (`422 Unprocessable Entity`, RFC 9457)
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Cotação não encontrada",
  "status": 422,
  "detail": "Não foi possível obter a cotação automática para o ticker 'INVALIDO99'. Informe o preço manualmente."
}
```

#### Response de erro — `AssetManagerQuotesApi` indisponível (`503 Service Unavailable`, RFC 9457)
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.4",
  "title": "Serviço de cotações indisponível",
  "status": 503,
  "detail": "O serviço de cotações está indisponível no momento. Informe o preço manualmente ou tente novamente mais tarde."
}
```

---

## 4. Regras de Negócio e Casos de Borda

- **Normalização de `ticker`:** tanto em `GET /api/ativos/cotacao/{ticker}` quanto em `POST /api/ativos`, o ticker é normalizado com `Trim().ToUpperInvariant()`. Em `GET /api/ativos/cotacao/{ticker}`, um ticker composto apenas por espaços retorna `400 Bad Request` (`ProblemDetails`).
- **Precedência do preço manual no `POST /api/ativos`:**
  - Quando `precoAtual` for informado (não nulo), a `AssetManagerApi` **não** chama a `AssetManagerQuotesApi`; valida `precoAtual >= 0.01` (retornando `400 Bad Request` caso seja `<= 0`) e persiste o valor informado.
  - Isso garante compatibilidade total com clientes existentes e suporta ativos fora da B3/Yahoo Finance (ex.: `RendaFixa`).
- **Ordem de validação no `POST /api/ativos` automático (`precoAtual == null`):**
  1. Validar campos obrigatórios (`ticker`, `nome`, `tipo`, `quantidade >= 0.0001`) → `400 Bad Request`.
  2. Validar unicidade do `ticker` normalizado → `409 Conflict` (**antes** de chamar a `QuotesApi`, evitando chamadas externas desnecessárias).
  3. Consultar `IQuotesClient.ObterCotacaoAsync(tickerNormalizado)`.
- **Ticker inexistente na `QuotesApi`:**
  - Em `GET /api/ativos/cotacao/{ticker}`: retorna `404 Not Found` (`ProblemDetails`).
  - Em `POST /api/ativos` sem `precoAtual`: retorna `422 Unprocessable Entity` (`ProblemDetails`) sem persistir o ativo.
- **Preço inválido retornado pela `QuotesApi` (caso defensivo):** se a resposta da `QuotesApi` vier com `Price < 0.01`, tratar como cotação indisponível/inválida (`422` no `POST /api/ativos` e `404` ou `503` no `GET /api/ativos/cotacao/{ticker}`), nunca persistindo preço zero ou negativo.
- **Indisponibilidade ou timeout da `AssetManagerQuotesApi`:**
  - Em `GET /api/ativos/cotacao/{ticker}` e `POST /api/ativos` (quando `precoAtual == null`): retorna `503 Service Unavailable` com `ProblemDetails`.
  - `POST /api/ativos` com `precoAtual` manual e `PUT /api/ativos/{id}` continuam 100% operacionais (degradação graciosa — ADR-03).
- **Edição de ativo (`PUT /api/ativos/{id}`):** mantém `precoAtual` obrigatório (`>= 0.01`) e não realiza chamadas à `QuotesApi`.
- **Comportamento no `AssetManagerWeb`:**
  - No modo de cadastro, se o campo `Preço Atual` estiver vazio (`""` / apenas espaços) ao submeter o formulário, o frontend **não** converte para `0`: envia `precoAtual: null` (ou omite a propriedade) para acionar a precificação automática no backend.
  - Se o usuário digitar um valor inválido no campo `Preço Atual` (ex.: `0` ou negativo), envia o valor numérico para que a validação (`400 Bad Request`) informe o erro normalmente, sem confundir com campo em branco.
  - O botão **"Buscar cotação"** só é exibido no modo de cadastro (oculto ao editar um ativo existente).
  - Se o usuário alterar o campo `Ticker` depois de já ter buscado uma cotação, limpa a mensagem de status da cotação anterior para evitar confusão visual.
  - Caso qualquer endpoint retorne `401 Unauthorized`, o cliente HTTP dispara o fluxo padrão de sessão expirada/logout.

---

## 5. Critérios de Aceite Verificáveis

- [x] **CA-01:** Dado um usuário autenticado, quando consulta `GET /api/ativos/cotacao/PETR4` e a `QuotesApi` retorna a cotação, então a `AssetManagerApi` retorna `200 OK` com `{ ticker, price, currency, source, updatedAtUtc }`.
- [x] **CA-02:** Dado um ticker não encontrado na `QuotesApi`, quando consulta `GET /api/ativos/cotacao/NAOEXISTE`, então retorna `404 Not Found` com `ProblemDetails`.
- [x] **CA-03:** Dado que a `QuotesApi` está indisponível ou sofre timeout, quando consulta `GET /api/ativos/cotacao/PETR4`, então retorna `503 Service Unavailable` com `ProblemDetails`.
- [x] **CA-04:** Dado um payload de `POST /api/ativos` **sem** `precoAtual` (ou `precoAtual: null`) para um ticker válido e não duplicado, quando enviado à `AssetManagerApi`, então o preço é obtido via `IQuotesClient`, o ativo é persistido e retorna `201 Created` com o `precoAtual` preenchido.
- [x] **CA-05:** Dado um payload de `POST /api/ativos` **com** `precoAtual` preenchido (`>= 0.01`), quando enviado à `AssetManagerApi`, então o ativo é criado com o valor informado sem chamar `IQuotesClient` (mesmo que a `QuotesApi` esteja indisponível).
- [x] **CA-06:** Dado um payload de `POST /api/ativos` com `precoAtual <= 0` (ex.: `0` ou `-10`), quando enviado à `AssetManagerApi`, então retorna `400 Bad Request` sem chamar `IQuotesClient`.
- [x] **CA-07:** Dado um payload de `POST /api/ativos` sem `precoAtual` para um ticker já cadastrado, quando enviado à `AssetManagerApi`, então retorna `409 Conflict` sem chamar `IQuotesClient`.
- [x] **CA-08:** Dado um payload de `POST /api/ativos` sem `precoAtual` cujo ticker não existe na `QuotesApi`, quando enviado à `AssetManagerApi`, então retorna `422 Unprocessable Entity` com `ProblemDetails` e nenhum registro é criado.
- [x] **CA-09:** Dado um payload de `POST /api/ativos` sem `precoAtual` quando a `QuotesApi` está indisponível, então retorna `503 Service Unavailable` com `ProblemDetails` e nenhum registro é criado.
- [x] **CA-10:** Dado `PUT /api/ativos/{id}`, o contrato permanece inalterado exigindo `precoAtual >= 0.01` sem consultar a `QuotesApi`.
- [x] **CA-11:** No `AssetManagerWeb`, o formulário de cadastro exibe o campo `Preço Atual` manual e opcional por padrão com o botão **"Buscar cotação"**, que ao ser clicado preenche o preço em caso de sucesso (`200`), exibe aviso amigável em `404`/`503` sem bloquear o cadastro manual, e não é exibido no modo de edição.
- [x] **CA-12:** No `AssetManagerWeb`, ao submeter o formulário de cadastro com o campo `Preço Atual` em branco (sem clicar em "Buscar cotação"), o payload enviado a `POST /api/ativos` omite `precoAtual` (ou envia `null`) para acionar a precificação automática no backend, exibindo feedback adequado em caso de `422` ou `503` sem limpar o formulário.
- [x] **CA-13:** `make verify` passa integralmente com **0 erros e 0 warnings**.

---

## 6. Impacto em Documentação e Infraestrutura

- [x] Atualizar `docs/SPEC.md` (RF-02, RF-03, RF-04 e tabela de regras de negócio/validações) ao concluir a implementação.
- [x] Avaliar se vale adicionar nota complementar na ADR-03 em `docs/ARCHITECTURE.md` mencionando o uso do `QuotesHttpClient` também no fluxo de cadastro/consulta sob demanda.
- [x] Sem impacto em `docker-compose.yml`, `k8s/`, `.env.example` ou `Makefile` (a integração `AssetManagerApi` → `AssetManagerQuotesApi` já está configurada).
