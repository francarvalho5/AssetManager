from typing import Literal

from pydantic import BaseModel, ConfigDict, Field, field_validator
from pydantic.alias_generators import to_camel


class CamelModel(BaseModel):
    model_config = ConfigDict(
        alias_generator=to_camel,
        populate_by_name=True,
    )


class AtivoAnalyticsItem(CamelModel):
    ticker: str = Field(min_length=1)
    nome: str = Field(min_length=1)
    tipo: str = Field(min_length=1)
    preco_atual: float = Field(gt=0, allow_inf_nan=False)
    quantidade: float = Field(ge=0.0001, allow_inf_nan=False)

    @field_validator("ticker", "nome", "tipo")
    @classmethod
    def validate_non_blank(cls, value: str) -> str:
        cleaned = value.strip()
        if not cleaned:
            raise ValueError("Campo obrigatório não pode ser vazio.")
        return cleaned


class PortfolioAnalyticsRequest(CamelModel):
    ativos: list[AtivoAnalyticsItem]


class PosicaoAnalytics(CamelModel):
    ticker: str
    nome: str
    tipo: str
    preco_atual: float
    quantidade: float
    valor_posicao: float
    percentual_carteira: float


class AlocacaoPorTipo(CamelModel):
    tipo: str
    valor_total: float
    percentual: float
    quantidade_ativos: int


class MaiorPosicao(CamelModel):
    ticker: str
    percentual_carteira: float


class ConcentracaoCarteira(CamelModel):
    maior_posicao: MaiorPosicao | None
    indice_hhi: float
    nivel: Literal["N/A", "Baixa", "Moderada", "Alta"]


class PortfolioAnalyticsResponse(CamelModel):
    valor_total: float
    total_ativos: int
    posicoes: list[PosicaoAnalytics]
    alocacao_por_tipo: list[AlocacaoPorTipo]
    concentracao: ConcentracaoCarteira
