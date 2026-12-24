from app.analytics import calcular_analytics_carteira, classificar_hhi
from app.schemas import AtivoAnalyticsItem


def test_carteira_vazia_retorna_resumo_zerado():
    resultado = calcular_analytics_carteira([])

    assert resultado.valor_total == 0.0
    assert resultado.total_ativos == 0
    assert resultado.posicoes == []
    assert resultado.alocacao_por_tipo == []
    assert resultado.concentracao.maior_posicao is None
    assert resultado.concentracao.indice_hhi == 0.0
    assert resultado.concentracao.nivel == "N/A"


def test_calcula_metricas_posicoes_alocacao_e_hhi_alta():
    ativos = [
        AtivoAnalyticsItem(
            ticker="HGLG11",
            nome="CSHG Logística",
            tipo="FII",
            preco_atual=160.00,
            quantidade=10,
        ),
        AtivoAnalyticsItem(
            ticker="PETR4",
            nome="Petrobras PN",
            tipo="Acao",
            preco_atual=38.50,
            quantidade=100,
        ),
    ]

    resultado = calcular_analytics_carteira(ativos)

    assert resultado.valor_total == 5450.00
    assert resultado.total_ativos == 2

    # Posições ordenadas por valor decrescente
    assert [p.ticker for p in resultado.posicoes] == ["PETR4", "HGLG11"]
    assert resultado.posicoes[0].valor_posicao == 3850.00
    assert resultado.posicoes[0].percentual_carteira == 70.64
    assert resultado.posicoes[1].valor_posicao == 1600.00
    assert resultado.posicoes[1].percentual_carteira == 29.36

    # Alocação por tipo ordenada por valor decrescente
    assert [a.tipo for a in resultado.alocacao_por_tipo] == ["Acao", "FII"]
    assert resultado.alocacao_por_tipo[0].valor_total == 3850.00
    assert resultado.alocacao_por_tipo[0].percentual == 70.64
    assert resultado.alocacao_por_tipo[0].quantidade_ativos == 1

    # Concentração: HHI calculado sobre percentuais reais antes do arredondamento final
    expected_hhi = round((3850.0 / 5450.0 * 100.0) ** 2 + (1600.0 / 5450.0 * 100.0) ** 2, 2)
    assert resultado.concentracao.maior_posicao is not None
    assert resultado.concentracao.maior_posicao.ticker == "PETR4"
    assert resultado.concentracao.maior_posicao.percentual_carteira == 70.64
    assert resultado.concentracao.indice_hhi == expected_hhi
    assert resultado.concentracao.nivel == "Alta"


def test_desempate_alfabetico_e_agrupamento_por_tipo():
    ativos = [
        AtivoAnalyticsItem(
            ticker="VALE3",
            nome="Vale ON",
            tipo="Acao",
            preco_atual=50.0,
            quantidade=20,
        ),
        AtivoAnalyticsItem(
            ticker="BBAS3",
            nome="Banco do Brasil",
            tipo="Acao",
            preco_atual=25.0,
            quantidade=40,
        ),
        AtivoAnalyticsItem(
            ticker="XPLG11",
            nome="XP Log",
            tipo="FII",
            preco_atual=100.0,
            quantidade=20,
        ),
    ]

    resultado = calcular_analytics_carteira(ativos)

    assert resultado.valor_total == 4000.00
    assert [p.ticker for p in resultado.posicoes] == ["XPLG11", "BBAS3", "VALE3"]
    # Acao e FII empatados em 2000.00 -> desempate alfabético por tipo ("Acao" antes de "FII")
    assert [a.tipo for a in resultado.alocacao_por_tipo] == ["Acao", "FII"]
    assert resultado.alocacao_por_tipo[0].quantidade_ativos == 2
    assert resultado.alocacao_por_tipo[1].quantidade_ativos == 1


def test_classificacao_hhi_baixa_moderada_e_alta():
    # 10 ativos iguais -> 10% cada -> HHI = 10 * 10^2 = 1000 (Baixa)
    baixa = [
        AtivoAnalyticsItem(
            ticker=f"ATIV{i}",
            nome=f"Ativo {i}",
            tipo="Acao",
            preco_atual=100.0,
            quantidade=1,
        )
        for i in range(10)
    ]
    res_baixa = calcular_analytics_carteira(baixa)
    assert res_baixa.concentracao.indice_hhi == 1000.0
    assert res_baixa.concentracao.nivel == "Baixa"

    # 5 ativos iguais -> 20% cada -> HHI = 5 * 20^2 = 2000 (Moderada)
    moderada = baixa[:5]
    res_moderada = calcular_analytics_carteira(moderada)
    assert res_moderada.concentracao.indice_hhi == 2000.0
    assert res_moderada.concentracao.nivel == "Moderada"

    # Limites exatos
    assert classificar_hhi(1499.99) == "Baixa"
    assert classificar_hhi(1500.0) == "Moderada"
    assert classificar_hhi(2500.0) == "Moderada"
    assert classificar_hhi(2500.01) == "Alta"


def test_suporta_quantidade_fracionaria_ate_4_casas_decimais():
    ativos = [
        AtivoAnalyticsItem(
            ticker="BTC",
            nome="Bitcoin",
            tipo="Cripto",
            preco_atual=500000.0,
            quantidade=0.0125,
        )
    ]

    resultado = calcular_analytics_carteira(ativos)

    assert resultado.valor_total == 6250.00
    assert resultado.posicoes[0].quantidade == 0.0125
    assert resultado.posicoes[0].valor_posicao == 6250.00
    assert resultado.concentracao.indice_hhi == 10000.0
    assert resultado.concentracao.nivel == "Alta"
