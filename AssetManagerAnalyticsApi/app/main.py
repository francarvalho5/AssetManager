from fastapi import FastAPI

from app.analytics import calcular_analytics_carteira
from app.schemas import PortfolioAnalyticsRequest, PortfolioAnalyticsResponse

app = FastAPI(
    title="AssetManager Analytics API",
    version="0.1.0",
)


@app.get("/health")
def health() -> dict[str, str]:
    return {"status": "healthy"}


@app.post("/api/analytics/portfolio", response_model=PortfolioAnalyticsResponse)
def portfolio_analytics(payload: PortfolioAnalyticsRequest) -> PortfolioAnalyticsResponse:
    return calcular_analytics_carteira(payload.ativos)
