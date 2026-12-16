.PHONY: help test-api test-quotes test-backend lint-web test-web build-web check-web verify

API_TESTS := AssetManagerApi/AssetManagerApi.Tests/AssetManagerApi.Tests.csproj
QUOTES_TESTS := AssetManagerQuotesApi/AssetManagerQuotesApi.Tests/AssetManagerQuotesApi.Tests.csproj
WEB_DIR := AssetManagerWeb
DOTNET_TEST_FLAGS ?=

help: ## Lista os comandos disponíveis do harness
	@grep -E '^[a-zA-Z_-]+:.*?## .*$$' $(MAKEFILE_LIST) | awk 'BEGIN {FS = ":.*?## "}; {printf "  \033[36m%-16s\033[0m %s\n", $$1, $$2}'

test-api: ## Compila em Release e executa testes da AssetManagerApi
	dotnet test $(API_TESTS) --configuration Release --verbosity normal $(DOTNET_TEST_FLAGS)

test-quotes: ## Compila em Release e executa testes da AssetManagerQuotesApi
	dotnet test $(QUOTES_TESTS) --configuration Release --verbosity normal $(DOTNET_TEST_FLAGS)

test-backend: test-api test-quotes ## Executa toda a suíte de testes .NET

lint-web: ## Executa oxlint no frontend (0 warnings)
	npm --prefix $(WEB_DIR) run lint

test-web: ## Executa testes unitários e de componente do frontend (Vitest)
	npm --prefix $(WEB_DIR) test

build-web: ## Executa type-check (tsc) e build de produção do frontend
	npm --prefix $(WEB_DIR) run build

check-web: lint-web test-web build-web ## Executa lint, testes, type-check e build do frontend

verify: test-backend check-web ## Executa o harness completo de verificação
