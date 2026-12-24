from fastapi.testclient import TestClient

from app.main import app

client = TestClient(app)


def test_health_retorna_200():
    response = client.get("/health")

    assert response.status_code == 200
    assert response.json() == {"status": "healthy"}


def test_portfolio_analytics_retorna_200_em_camel_case():
    payload = {
        "ativos": [
            {
                "ticker": "PETR4",
                "nome": "Petrobras PN",
                "tipo": "Acao",
                "precoAtual": 38.50,
                "quantidade": 100,
            },
            {
                "ticker": "HGLG11",
                "nome": "CSHG Logística",
                "tipo": "FII",
                "precoAtual": 160.00,
                "quantidade": 10,
            },
        ]
    }

    response = client.post("/api/analytics/portfolio", json=payload)

    assert response.status_code == 200
    body = response.json()
    assert body["valorTotal"] == 5450.0
    assert body["totalAtivos"] == 2
    assert len(body["posicoes"]) == 2
    assert body["posicoes"][0]["ticker"] == "PETR4"
    assert body["posicoes"][0]["valorPosicao"] == 3850.0
    assert body["posicoes"][0]["percentualCarteira"] == 70.64
    assert body["alocacaoPorTipo"][0]["tipo"] == "Acao"
    assert body["alocacaoPorTipo"][0]["quantidadeAtivos"] == 1
    assert body["concentracao"]["maiorPosicao"] == {
        "ticker": "PETR4",
        "percentualCarteira": 70.64,
    }
    assert body["concentracao"]["nivel"] == "Alta"


def test_portfolio_analytics_carteira_vazia_retorna_200():
    response = client.post("/api/analytics/portfolio", json={"ativos": []})

    assert response.status_code == 200
    assert response.json() == {
        "valorTotal": 0.0,
        "totalAtivos": 0,
        "posicoes": [],
        "alocacaoPorTipo": [],
        "concentracao": {
            "maiorPosicao": None,
            "indiceHhi": 0.0,
            "nivel": "N/A",
        },
    }


def test_portfolio_analytics_rejeita_quantidade_ou_preco_invalidos_com_422():
    response_qtd = client.post(
        "/api/analytics/portfolio",
        json={
            "ativos": [
                {
                    "ticker": "PETR4",
                    "nome": "Petrobras PN",
                    "tipo": "Acao",
                    "precoAtual": 38.50,
                    "quantidade": 0,
                }
            ]
        },
    )
    assert response_qtd.status_code == 422

    response_preco = client.post(
        "/api/analytics/portfolio",
        json={
            "ativos": [
                {
                    "ticker": "PETR4",
                    "nome": "Petrobras PN",
                    "tipo": "Acao",
                    "precoAtual": -10,
                    "quantidade": 5,
                }
            ]
        },
    )
    assert response_preco.status_code == 422

    response_vazio = client.post(
        "/api/analytics/portfolio",
        json={
            "ativos": [
                {
                    "ticker": "   ",
                    "nome": "Petrobras PN",
                    "tipo": "Acao",
                    "precoAtual": 38.50,
                    "quantidade": 5,
                }
            ]
        },
    )
    assert response_vazio.status_code == 422
