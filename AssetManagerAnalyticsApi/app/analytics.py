from typing import Literal

import pandas as pd

from app.schemas import (
    AlocacaoPorTipo,
    AtivoAnalyticsItem,
    ConcentracaoCarteira,
    MaiorPosicao,
    PortfolioAnalyticsResponse,
    PosicaoAnalytics,
)


def classificar_hhi(indice_hhi: float) -> Literal["Baixa", "Moderada", "Alta"]:
    if indice_hhi < 1500.0:
        return "Baixa"
    if indice_hhi <= 2500.0:
        return "Moderada"
    return "Alta"


def calcular_analytics_carteira(ativos: list[AtivoAnalyticsItem]) -> PortfolioAnalyticsResponse:
    if not ativos:
        return PortfolioAnalyticsResponse(
            valor_total=0.0,
            total_ativos=0,
            posicoes=[],
            alocacao_por_tipo=[],
            concentracao=ConcentracaoCarteira(
                maior_posicao=None,
                indice_hhi=0.0,
                nivel="N/A",
            ),
        )

    df = pd.DataFrame(
        [
            {
                "ticker": item.ticker,
                "nome": item.nome,
                "tipo": item.tipo,
                "preco_atual": float(item.preco_atual),
                "quantidade": float(item.quantidade),
            }
            for item in ativos
        ]
    )

    df["valor_posicao_raw"] = df["preco_atual"] * df["quantidade"]
    valor_total_raw = float(df["valor_posicao_raw"].sum())
    df["percentual_raw"] = (df["valor_posicao_raw"] / valor_total_raw) * 100.0

    df_posicoes = df.sort_values(
        by=["valor_posicao_raw", "ticker"],
        ascending=[False, True],
    )

    posicoes = [
        PosicaoAnalytics(
            ticker=str(row["ticker"]),
            nome=str(row["nome"]),
            tipo=str(row["tipo"]),
            preco_atual=round(float(row["preco_atual"]), 2),
            quantidade=round(float(row["quantidade"]), 4),
            valor_posicao=round(float(row["valor_posicao_raw"]), 2),
            percentual_carteira=round(float(row["percentual_raw"]), 2),
        )
        for _, row in df_posicoes.iterrows()
    ]

    df_alocacao = (
        df.groupby("tipo", as_index=False)
        .agg(
            valor_total_raw=("valor_posicao_raw", "sum"),
            quantidade_ativos=("ticker", "count"),
        )
        .assign(percentual_raw=lambda g: (g["valor_total_raw"] / valor_total_raw) * 100.0)
        .sort_values(by=["valor_total_raw", "tipo"], ascending=[False, True])
    )

    alocacao_por_tipo = [
        AlocacaoPorTipo(
            tipo=str(row["tipo"]),
            valor_total=round(float(row["valor_total_raw"]), 2),
            percentual=round(float(row["percentual_raw"]), 2),
            quantidade_ativos=int(row["quantidade_ativos"]),
        )
        for _, row in df_alocacao.iterrows()
    ]

    indice_hhi = round(float((df["percentual_raw"] ** 2).sum()), 2)
    maior = posicoes[0]

    return PortfolioAnalyticsResponse(
        valor_total=round(valor_total_raw, 2),
        total_ativos=len(posicoes),
        posicoes=posicoes,
        alocacao_por_tipo=alocacao_por_tipo,
        concentracao=ConcentracaoCarteira(
            maior_posicao=MaiorPosicao(
                ticker=maior.ticker,
                percentual_carteira=maior.percentual_carteira,
            ),
            indice_hhi=indice_hhi,
            nivel=classificar_hhi(indice_hhi),
        ),
    )
