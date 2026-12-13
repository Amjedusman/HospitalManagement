import logging
import math
import time

from fastapi import APIRouter, HTTPException, Request, status

from app.core.config import CONTRACT_VERSION, MODEL_ID, MODEL_VERSION
from app.schemas.triage import (
    HealthResponse,
    ModelInfo,
    ReadinessResponse,
    TriagePredictRequest,
    TriagePredictResponse,
)
from app.services.model_service import model_service

logger = logging.getLogger(__name__)
router = APIRouter()


@router.get("/health", response_model=HealthResponse, tags=["Operations"])
def health():
    """Liveness check: confirms the API process is responding."""
    return HealthResponse(status="ok")


@router.get("/ready", response_model=ReadinessResponse, tags=["Operations"])
def readiness():
    """Readiness check: succeeds only when the inference model is loaded."""
    if not model_service.is_loaded:
        raise HTTPException(
            status_code=status.HTTP_503_SERVICE_UNAVAILABLE,
            detail={
                "code": "MODEL_NOT_READY",
                "message": "The inference model is not loaded.",
                "reason": model_service.load_error,
            },
        )

    return ReadinessResponse(
        status="ready",
        model_loaded=True,
        model_id=MODEL_ID,
        model_version=MODEL_VERSION,
    )


@router.get("/v1/models", response_model=list[ModelInfo], tags=["Models"])
def list_models():
    """Return model identity and actual load status."""
    metadata = model_service.metadata or {}
    return [
        ModelInfo(
            model_id=MODEL_ID,
            model_version=MODEL_VERSION,
            model_type=metadata.get("model_type", "RandomForestRegressor"),
            target=metadata.get("target", "urgency_score"),
            loaded=model_service.is_loaded,
            contract_version=CONTRACT_VERSION,
        )
    ]


@router.post(
    "/v1/triage/predict",
    response_model=TriagePredictResponse,
    tags=["Triage Inference"],
)
def predict(request_body: TriagePredictRequest, request: Request):
    """Predict urgency_score using the fitted Random Forest pipeline."""
    if not model_service.is_loaded:
        raise HTTPException(
            status_code=status.HTTP_503_SERVICE_UNAVAILABLE,
            detail={
                "code": "MODEL_NOT_READY",
                "message": "The inference model is not loaded.",
                "reason": model_service.load_error,
            },
        )

    started = time.perf_counter()
    try:
        score = model_service.predict(request_body.features.model_dump())
        if not math.isfinite(score) or not 0 <= score <= 100:
            raise ValueError("Model urgency score must be finite and within 0–100.")
    except Exception:
        logger.exception("Triage prediction failed.")
        raise HTTPException(
            status_code=status.HTTP_500_INTERNAL_SERVER_ERROR,
            detail={
                "code": "INFERENCE_FAILED",
                "message": "The model could not produce a prediction.",
            },
        )

    latency_ms = (time.perf_counter() - started) * 1000.0

    return TriagePredictResponse(
        request_id=request_body.request_id,
        urgency_score=score,
        model_id=MODEL_ID,
        model_version=MODEL_VERSION,
        inference_status="success",
        latency_ms=round(latency_ms, 3),
    )
