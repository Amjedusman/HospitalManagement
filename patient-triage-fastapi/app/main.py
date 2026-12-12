from contextlib import asynccontextmanager
import logging

from fastapi import FastAPI
from fastapi.responses import HTMLResponse
from scalar_fastapi import get_scalar_api_reference

from app.api.routes import router
from app.services.model_service import model_service

logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)


@asynccontextmanager
async def lifespan(app: FastAPI):
    # Attempt model loading once at startup. If it fails, keep the API alive
    # so /health works and /ready accurately reports HTTP 503.
    model_service.load()
    if not model_service.is_loaded:
        logger.error("API started without an inference model: %s", model_service.load_error)
    yield


app = FastAPI(
    title="Patient Triage Inference API",
    description=(
        "Random Forest inference API for predicting patient urgency_score. "
        "The API performs feature-format conversion consistent with model training."
    ),
    version="1.0.0",
    docs_url="/docs",
    redoc_url="/redoc",
    openapi_url="/openapi.json",
    lifespan=lifespan,
)

app.include_router(router)


@app.get("/scalar", include_in_schema=False)
def scalar_docs():
    return get_scalar_api_reference(
        openapi_url=app.openapi_url,
        title="Patient Triage API — Scalar",
    )
