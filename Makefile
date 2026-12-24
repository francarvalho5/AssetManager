.PHONY: help test-api test-quotes test-backend lint-analytics test-analytics check-analytics lint-web test-web build-web check-web verify

API_TESTS := AssetManagerApi/AssetManagerApi.Tests/AssetManagerApi.Tests.csproj
QUOTES_TESTS := AssetManagerQuotesApi/AssetManagerQuotesApi.Tests/AssetManagerQuotesApi.Tests.csproj
ANALYTICS_DIR := AssetManagerAnalyticsApi
ANALYTICS_VENV := $(ANALYTICS_DIR)/.venv/bin
RUFF := $(if $(wildcard $(ANALYTICS_VENV)/ruff),$(ANALYTICS_VENV)/ruff,ruff)
PYTEST := $(if $(wildcard $(ANALYTICS_VENV)/pytest),$(ANALYTICS_VENV)/pytest,pytest)
WEB_DIR := AssetManagerWeb
DOTNET_TEST_FLAGS ?=

help: ## Lista os comandos disponíveis do harness
	@grep -E '^[a-zA-Z_-]+:.*?## .*$$' $(MAKEFILE_LIST) | awk 'BEGIN {FS = ":.*?## "}; {printf "  \033[36m%-16s\033[0m %s\n", $$1, $$2}'

test-api: ## Compila em Release e executa testes da AssetManagerApi
	dotnet test $(API_TESTS) --configuration Release --verbosity normal $(DOTNET_TEST_FLAGS)

test-quotes: ## Compila em Release e executa testes da AssetManagerQuotesApi
	dotnet test $(QUOTES_TESTS) --configuration Release --verbosity normal $(DOTNET_TEST_FLAGS)

test-backend: test-api test-quotes ## Executa toda a suíte de testes .NET

lint-analytics: ## Executa ruff na AssetManagerAnalyticsApi
	$(RUFF) check $(ANALYTICS_DIR)

test-analytics: ## Executa testes unitários e de endpoint da AssetManagerAnalyticsApi (pytest)
	PYTHONPATH=$(ANALYTICS_DIR) $(PYTEST) $(ANALYTICS_DIR)/tests -v

check-analytics: lint-analytics test-analytics ## Executa lint e testes do serviço Python de analytics

lint-web: ## Executa oxlint no frontend (0 warnings)
	npm --prefix $(WEB_DIR) run lint

test-web: ## Executa testes unitários e de componente do frontend (Vitest)
	npm --prefix $(WEB_DIR) test

build-web: ## Executa type-check (tsc) e build de produção do frontend
	npm --prefix $(WEB_DIR) run build

check-web: lint-web test-web build-web ## Executa lint, testes, type-check e build do frontend

verify: test-backend check-analytics check-web ## Executa o harness completo de verificação
