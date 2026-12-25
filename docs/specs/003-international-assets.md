# Spec 003 — Suporte a Ativos Internacionais e Consistência Cambial em BRL

- **Status:** `Rascunho`
- **Data:** 2026-12-24
- **Serviços impactados:** `AssetManagerQuotesApi` | `AssetManagerApi` | `AssetManagerWeb` *(sem quebra de contrato na `AssetManagerAnalyticsApi` e sem migration no SQL Server)*

---

## 1. Contexto e Objetivo

Ao validar a precificação automática da Spec 002, identificou-se que a `AssetManagerQuotesApi` não consegue consultar cotações de empresas estrangeiras listadas fora da B3 (ex.: `NFLX`, `NVDA`, `AAPL`, `MSFT`), porque `YahooFinanceQuoteProvider.BuildYahooSymbol` adiciona automaticamente o sufixo `.SA` a qualquer ticker que não contenha `.` ou `-`.

Além disso, como o modelo de domínio (`Ativo`), o motor analítico (`AssetManagerAnalyticsApi`) e o frontend (`AssetManagerWeb`) operam consolidados em **BRL (`R$`)**, simplesmente retornar preços em moedas estrangeiras (`USD`, `EUR`, etc.) sem conversão corromperia o cálculo de patrimônio total, alocação por tipo e índice de concentração (HHI).

Esta especificação define:
1. Uma estratégia inteligente de **resolução de símbolos multi-mercado** no Yahoo Finance (heurística por padrão de ticker com fallback seguro apenas em `404`/vazio).
2. **Conversão automática para BRL** via taxa de câmbio do próprio Yahoo Finance (ex.: `USDBRL=X`) com cache dedicado na `AssetManagerQuotesApi`, garantindo que toda a carteira permaneça 100% consistente em `BRL`.
3. Evolução retrocompatível do contrato de cotação (`QuoteDto` / `QuoteResponseDto` / `QuoteResponse`) para expor metadados opcionais de câmbio (`originalPrice`, `originalCurrency`, `exchangeRate`) e exibi-los no preview de busca da UI.

---

## 2. Escopo

### Dentro do escopo
- **`AssetManagerQuotesApi` (.NET 10):**
  - Substituir a regra rígida de sufixo `.SA` em `YahooFinanceQuoteProvider` por resolução por heurística de padrão com fallback automático em `404`/resultado vazio:
    - Tickers com `.`, `-` ou `=` (ex.: `PETR4.SA`, `BRK-B`, `BTC-USD`, `USDBRL=X`) consultam exatamente o símbolo informado, sem fallback.
    - Tickers no padrão B3 (`^[A-Z]{4}\d{1,2}[A-Z]?$`, ex.: `PETR4`, `VALE3`, `HGLG11`, `TAEE11`, `PETR4F`, `AAPL34`) tentam `{ticker}.SA` primeiro e, se não encontrados (`404`/vazio), fazem fallback para `{ticker}` puro.
    - Demais tickers sem sufixo (ex.: `NVDA`, `NFLX`, `AAPL`, `VOO`) tentam `{ticker}` puro primeiro e, se não encontrados (`404`/vazio), fazem fallback para `{ticker}.SA`.
  - Quando a cotação obtida vier em moeda diferente de `BRL`, consultar automaticamente a taxa de câmbio `{MOEDA}BRL=X` (ex.: `USDBRL=X`), converter o preço para `BRL` e popular os metadados opcionais (`originalPrice`, `originalCurrency`, `exchangeRate`) no `QuoteDto`.
  - Cachear taxas de câmbio em `IMemoryCache` sob a chave `fx:{MOEDA}BRL` (reutilizando o TTL configurável de `Quotes:CacheMinutes`), evitando múltiplas consultas de câmbio em sincronizações em lote.
  - Adicionar testes unitários (`xUnit`) cobrindo heurística B3 vs. internacional, fallback em `404`/vazio, não-fallback em `5xx`/`429`/timeout, conversão cambial, cache de câmbio e falha na obtenção de câmbio.
- **`AssetManagerApi` (.NET 10):**
  - Evoluir `QuoteResponseDto` com os campos opcionais (`OriginalPrice`, `OriginalCurrency`, `ExchangeRate`) de forma retrocompatível, preservando o repasse transparente em `GET /api/ativos/cotacao/{ticker}`.
  - Garantir que `POST /api/ativos` (precificação automática) e `POST /api/ativos/atualizar-cotacoes` continuem persistindo `PrecoAtual` exclusivamente em `BRL` (validando `Currency == "BRL"` e `Price >= 0.01` após a conversão).
  - Adicionar testes unitários e de integração (`xUnit`) validando ativos internacionais nos fluxos `GET /api/ativos/cotacao/{ticker}`, `POST /api/ativos` (automático) e `POST /api/ativos/atualizar-cotacoes`.
- **`AssetManagerWeb` (React 19 + TypeScript):**
  - Atualizar `QuoteResponse` em `src/types/ativo.ts` com os campos opcionais `originalPrice?: number | null`, `originalCurrency?: string | null` e `exchangeRate?: number | null`.
  - No `AtivoForm`, ao clicar em **"Buscar cotação"** para um ativo convertido de moeda estrangeira, preencher `Preço Atual` com `price` (em BRL) e exibir no feedback inline o detalhamento da conversão (ex.: valor em `R$`, valor original na moeda estrangeira e taxa de câmbio aplicada).
  - Adicionar testes de componente (`Vitest` + Testing Library) cobrindo o preview de cotação internacional com metadados de câmbio e a manutenção do comportamento atual para ativos em `BRL`.

### Fora do escopo (Não-Escopo)
- Suporte multi-moeda nativo por ativo na persistência (não será adicionada coluna `Moeda` na tabela `Ativos` nem criada migration no SQL Server).
- Alteração de contrato ou matemática na `AssetManagerAnalyticsApi` (o serviço continua stateless recebendo todos os preços consolidados em `BRL`).
- Parâmetro de mercado/bolsa explícito na rota (`?market=US`) ou seletor de moeda no formulário de cadastro/edição manual.
- Exposição de um endpoint público dedicado apenas a câmbio na `AssetManagerApi`.
- Conversão histórica de câmbio por data de compra ou cálculo de variação cambial acumulada.
- Tratamento especial de bolsas que cotam em subunidades não-ISO (ex.: `GBp` / pence em Londres ou `ZAc` em Joanesburgo) — moedas cujo par `{MOEDA}BRL=X` não seja encontrado ou não seja um código ISO válido de 3 letras falham de forma segura sem persistir preço incorreto.

---

## 3. Contratos e Interfaces

### 3.1 Endpoints HTTP

Os endpoints existentes mantêm suas rotas, autenticação e códigos HTTP, com evolução retrocompatível do payload de cotação:

| Serviço | Método | Rota | Autenticação | Status Esperados | Descrição |
| :--- | :--- | :--- | :---: | :--- | :--- |
| `AssetManagerQuotesApi` | `GET` | `/api/quotes/{ticker}` | Rede interna | `200`, `400`, `404`, `503` | Consulta cotação B3 ou internacional; se moeda != `BRL`, converte para `BRL` via `{MOEDA}BRL=X` |
| `AssetManagerApi` | `GET` | `/api/ativos/cotacao/{ticker}` | JWT | `200`, `400`, `401`, `404`, `503` | Proxy autenticado da cotação convertida em `BRL` com metadados opcionais de câmbio |
| `AssetManagerApi` | `POST` | `/api/ativos` | JWT | `201`, `400`, `401`, `409`, `422`, `503` | Precificação automática em `BRL` para ativos B3 e internacionais quando `precoAtual` é omitido |
| `AssetManagerApi` | `POST` | `/api/ativos/atualizar-cotacoes` | JWT | `200`, `401`, `503` | Sincroniza cotações B3 e internacionais em `BRL`, preservando `Quantidade` |

### 3.2 Contrato de Cotação (`QuoteDto` / `QuoteResponseDto` / `QuoteResponse`)

| Campo JSON | Tipo (.NET / TS) | Obrigatório | Descrição |
| :--- | :--- | :---: | :--- |
| `ticker` | `string` | Sim | Ticker normalizado (`Trim().ToUpperInvariant()`) |
| `price` | `decimal` / `number` | Sim | Preço atual consolidado em `BRL` (arredondado para 2 casas decimais) |
| `currency` | `string` | Sim | Sempre `"BRL"` quando retornado com sucesso |
| `source` | `string` | Sim | Origem da cotação (ex.: `"YahooFinance"`) |
| `updatedAtUtc` | `DateTime` / `string` | Sim | Timestamp UTC da consulta |
| `originalPrice` | `decimal?` / `number \| null` | Não | Preço na moeda original (2 casas decimais) quando houve conversão; `null` para ativos já cotados em `BRL` |
| `originalCurrency` | `string?` / `string \| null` | Não | Código da moeda original (ex.: `"USD"`, `"EUR"`) quando houve conversão; `null` para ativos em `BRL` |
| `exchangeRate` | `decimal?` / `number \| null` | Não | Taxa de câmbio aplicada para converter para `BRL` (4 casas decimais) quando houve conversão; `null` para ativos em `BRL` |

### 3.3 Exemplos de Payload

#### Response — Ativo B3 em BRL (`GET /api/ativos/cotacao/PETR4` → `200 OK`)
```json
{
  "ticker": "PETR4",
  "price": 38.50,
  "currency": "BRL",
  "source": "YahooFinance",
  "updatedAtUtc": "2026-12-24T23:00:00Z",
  "originalPrice": null,
  "originalCurrency": null,
  "exchangeRate": null
}
```

#### Response — Ativo Internacional convertido para BRL (`GET /api/ativos/cotacao/NVDA` → `200 OK`)
```json
{
  "ticker": "NVDA",
  "price": 1044.00,
  "currency": "BRL",
  "source": "YahooFinance",
  "updatedAtUtc": "2026-12-24T23:00:00Z",
  "originalPrice": 180.00,
  "originalCurrency": "USD",
  "exchangeRate": 5.8000
}
```

#### Response — Cotação não encontrada ou câmbio indisponível para a moeda (`404 Not Found` na `QuotesApi` / `GET /api/ativos/cotacao/{ticker}`)
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Cotação não encontrada",
  "status": 404,
  "detail": "Cotação não encontrada para o ticker 'INVALIDO'."
}
```

#### Response — Falha externa (Yahoo Finance `5xx`, `429` ou timeout) na cotação ou no câmbio (`503 Service Unavailable`)
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.4",
  "title": "Serviço de cotações indisponível",
  "status": 503,
  "detail": "Não foi possível consultar o serviço de cotações no momento."
}
```

---

## 4. Regras de Negócio e Casos de Borda

### 4.1 Resolução de Símbolo no Yahoo Finance (`AssetManagerQuotesApi`)
1. **Normalização prévia:** `normalizedTicker = ticker.Trim().ToUpperInvariant()`.
2. **Ordem de tentativas (`BuildCandidateSymbols(normalizedTicker)`):**
   - **Símbolo explícito:** se `normalizedTicker` contém `.`, `-` ou `=` (ex.: `PETR4.SA`, `BRK-B`, `BTC-USD`, `USDBRL=X`), a lista de candidatos contém **apenas** `[normalizedTicker]` (sem fallback).
   - **Heurística B3:** se `normalizedTicker` corresponde à regex `^[A-Z]{4}\d{1,2}[A-Z]?$` (ex.: `PETR4`, `VALE3`, `HGLG11`, `TAEE11`, `PETR4F`, `AAPL34`), a ordem é `[$"{normalizedTicker}.SA", normalizedTicker]`.
   - **Demais tickers (internacionais):** para tickers sem sufixo que não casam com o padrão B3 (ex.: `NVDA`, `NFLX`, `AAPL`, `MSFT`, `VOO`, `SPY`), a ordem é `[normalizedTicker, $"{normalizedTicker}.SA"]`.
3. **Regra estrita de fallback:**
   - O provedor só avança para o próximo candidato quando a tentativa anterior retornar **ausência de resultado** (`404 Not Found`, payload `chart.result` ausente/vazio ou `regularMarketPrice <= 0`).
   - Em caso de erro de infraestrutura ou *rate limit* (`5xx`, `429 Too Many Requests`, timeout ou erro de rede), o provedor **não** faz fallback e lança `HttpRequestException` imediatamente (resultando em `503 Service Unavailable`).

### 4.2 Conversão Cambial e Consistência em BRL
1. **Ativos já em BRL:** se `meta.currency` for `"BRL"` (comparação *case-insensitive*) ou ausente quando resolvido via `.SA`, nenhuma consulta de câmbio é feita; `price` é arredondado para 2 casas decimais (`MidpointRounding.AwayFromZero`), `currency = "BRL"` e `originalPrice = null`, `originalCurrency = null`, `exchangeRate = null`.
2. **Ativos em moeda estrangeira (`currency != "BRL"`):**
   - Valida que `originalCurrency` é um código ISO de 3 letras ASCII maiúsculas (`^[A-Z]{3}$`, rejeitando subunidades como `GBp` que exigiriam divisão por 100 fora de escopo).
   - Consulta a taxa de câmbio no par `{originalCurrency}BRL=X` (ex.: `USDBRL=X`) via provedor de câmbio/cotação.
   - **Cache de câmbio:** `QuoteService` armazena a taxa de câmbio em `IMemoryCache` sob a chave `fx:{originalCurrency}BRL` com o mesmo TTL configurável (`Quotes:CacheMinutes`, mínimo 1 minuto). Em uma sincronização de 20 ações americanas, `USDBRL=X` é consultado apenas uma vez dentro do TTL.
   - **Cálculo e arredondamento:**
     - `originalPrice = Math.Round(rawPrice, 2, MidpointRounding.AwayFromZero)`
     - `exchangeRate = Math.Round(rawRate, 4, MidpointRounding.AwayFromZero)`
     - `price = Math.Round(rawPrice * rawRate, 2, MidpointRounding.AwayFromZero)`
     - `currency = "BRL"`
   - **Caso de borda — preço convertido `< 0.01`:** se `price < 0.01m`, a cotação é tratada como inválida/não encontrada (`null` → `404` na consulta / `422` no `POST /api/ativos` automático), preservando a regra `PrecoAtual >= 0.01` da `AssetManagerApi`.
   - **Caso de borda — par de câmbio não encontrado (`404`/vazio/taxa `<= 0`):** **nunca** retornar o preço original sem conversão. Retornar `null` (`404 Not Found` na `QuotesApi`, `422` no `POST /api/ativos` automático e incluir o ticker em `naoEncontrados` no `POST /api/ativos/atualizar-cotacoes`).
   - **Caso de borda — erro transitório ao consultar câmbio (`5xx`/`429`/timeout):** propagar erro para retornar `503 Service Unavailable`, preservando preços já salvos no banco.

### 4.3 Cache, Persistência e Analytics
- **Cache de cotação:** `QuoteService` continua cacheando o `QuoteDto` final (já convertido em `BRL` com os metadados de câmbio) sob `quote:{normalizedTicker}`.
- **Segurança contra divergência de moeda na `AssetManagerApi`:** como defesa em profundidade, `AtivoDbService` / `AtivoService` deve rejeitar qualquer `QuoteResponseDto` cuja `Currency` não seja `"BRL"` (case-insensitive) ou cujo `Price < 0.01m`, tratando como cotação inválida (`404`/`422`/não encontrado no batch).
- **Persistência e Analytics:** não há alteração de schema no SQL Server nem no contrato da `AssetManagerAnalyticsApi`. Todos os ativos (B3 e internacionais) permanecem armazenados em `BRL`, mantendo `valorTotal`, `valorPosicao`, `alocacaoPorTipo` e `indiceHhi` matematicamente consistentes.

### 4.4 Interface Web (`AssetManagerWeb`)
- Ao clicar em **"Buscar cotação"** no `AtivoForm`:
  - Se `originalCurrency` e `exchangeRate` estiverem preenchidos (`!= null`), o campo `Preço Atual` é preenchido com `price` (em `BRL`) e o feedback inline exibe o detalhe da conversão, por exemplo:
    `Cotação atual: R$ 1.044,00 (US$ 180,00 × 5,8000)` *(formatando o valor original com `Intl.NumberFormat('pt-BR', { style: 'currency', currency: originalCurrency })` e fallback seguro para `${originalCurrency} ${originalPrice.toFixed(2)}` caso o ambiente não reconheça o código da moeda)*.
  - Se `originalCurrency` for `null` (ativo já em `BRL`), o comportamento de feedback atual permanece inalterado.
- No submit com `Preço Atual` em branco para um ativo internacional (ex.: `NVDA`), o fluxo automático da Spec 002 passa a funcionar de ponta a ponta salvando o valor já convertido em `BRL`.

---

## 5. Critérios de Aceite Verificáveis

- [ ] **CA-01 (Heurística B3):** Dado um ticker no padrão B3 (`PETR4`, `HGLG11`, `AAPL34`), quando `YahooFinanceQuoteProvider` consulta a cotação, então tenta `{ticker}.SA` primeiro e retorna a cotação em `BRL` com `originalPrice`, `originalCurrency` e `exchangeRate` iguais a `null` em apenas 1 requisição HTTP.
- [ ] **CA-02 (Heurística Internacional + Conversão):** Dado um ticker internacional (`NVDA`, `NFLX`, `AAPL`), quando `QuoteService` consulta a cotação, então tenta o ticker puro primeiro (sem `.SA`), identifica `currency = "USD"`, consulta `USDBRL=X`, e retorna `currency = "BRL"`, `price` convertido (2 casas), `originalPrice`, `originalCurrency = "USD"` e `exchangeRate` (4 casas).
- [ ] **CA-03 (Símbolo Explícito):** Dado um ticker com `.`, `-` ou `=` (`BRK-B`, `PETR4.SA`, `BTC-USD`), quando consultado na `QuotesApi`, então consulta exatamente o símbolo informado sem executar fallback.
- [ ] **CA-04 (Fallback apenas em 404/vazio):** Dado um ticker cujo primeiro candidato retorna `404` ou `chart.result` vazio, quando o segundo candidato existe, então retorna a cotação do segundo candidato com sucesso; porém, se o primeiro candidato retornar `500`, `429` ou timeout, **não** realiza fallback e propaga erro resultando em `503`.
- [ ] **CA-05 (Cache de Câmbio):** Dado duas cotações distintas em `USD` (`NVDA` e `NFLX`) consultadas dentro do TTL de cache, quando `QuoteService` processa ambas, então o par `USDBRL=X` é consultado no provedor externo apenas 1 vez.
- [ ] **CA-06 (Falha no Câmbio — Segurança):** Dado um ativo em moeda estrangeira cujo par `{MOEDA}BRL=X` não existe (`404`/vazio) ou cuja moeda não é ISO de 3 letras maiúsculas (ex.: `GBp`), quando consultado na `QuotesApi`, então retorna `404 Not Found` (nunca retorna o preço estrangeiro sem conversão). Se o câmbio falhar com `5xx`/`429`/timeout, retorna `503 Service Unavailable`.
- [ ] **CA-07 (Proxy Autenticado na `AssetManagerApi`):** Dado um usuário autenticado, quando chama `GET /api/ativos/cotacao/NVDA`, então recebe `200 OK` com `price` em `BRL` e os metadados `originalPrice`, `originalCurrency` e `exchangeRate` preservados.
- [ ] **CA-08 (Precificação Automática Internacional):** Dado um `POST /api/ativos` com `ticker: "NVDA"` e `precoAtual` omitido (`null`), quando a `QuotesApi` retorna a cotação convertida em `BRL`, então o ativo é criado (`201 Created`) com `precoAtual` em `BRL`.
- [ ] **CA-09 (Sincronização em Lote Mista):** Dado uma carteira com ativos B3 (`PETR4`) e internacionais (`NVDA`), quando executa `POST /api/ativos/atualizar-cotacoes`, então ambos têm `PrecoAtual` atualizado em `BRL` com `Quantidade` preservada e `AssetManagerAnalyticsApi` calcula patrimônio, alocação e HHI de forma consistente em `BRL`.
- [ ] **CA-10 (Defesa de Moeda na `AssetManagerApi`):** Dado uma resposta de `IQuotesClient` com `Currency != "BRL"` ou `Price < 0.01`, quando processada por `GET /api/ativos/cotacao/{ticker}`, `POST /api/ativos` automático ou sincronização em lote, então é rejeitada como cotação inválida (`404` / `422` / `naoEncontrados`) e nunca persistida.
- [ ] **CA-11 (Preview na UI):** Dado o `AtivoForm` em modo de cadastro no `AssetManagerWeb`, quando o usuário busca a cotação de um ativo internacional (`originalCurrency: "USD"`, `exchangeRate: 5.8`), então o input `Preço Atual` recebe o valor em `BRL` e o feedback inline exibe o valor em `BRL`, o valor original em moeda estrangeira e a taxa de câmbio.
- [ ] **CA-12 (Harness Completo):** `make verify` passa integralmente sem erros de compilação, falhas de teste ou warnings de lint (`oxlint` com 0 warnings, `ruff`, `pytest`, `xUnit` em Release e `tsc -b` + Vite build).

---

## 6. Impacto em Documentação e Infraestrutura

- [ ] Atualizar `docs/SPEC.md` (RF-03, RF-04 e tabela de regras de negócio: substituir a regra fixa de sufixo `.SA` pela resolução multi-mercado com conversão automática para `BRL`).
- [ ] Registrar **ADR-07** em `docs/ARCHITECTURE.md` documentando a decisão de **resolução multi-mercado por heurística + fallback** e **consolidação cambial em BRL na `AssetManagerQuotesApi` com cache de câmbio**, incluindo a atualização do diagrama Mermaid (`Yahoo Finance API (B3 + Global + FX)`).
- [ ] Sem necessidade de alteração em `docker-compose.yml`, `k8s/`, `.env.example`, `Makefile` ou migrations do EF Core.
