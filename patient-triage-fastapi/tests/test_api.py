import math
from uuid import uuid4

import pytest
from fastapi.testclient import TestClient

from app.main import app
from app.services.model_service import ModelService, model_service


def valid_payload():
    return {
        "request_id": str(uuid4()),
        "contract_version": "1.0",
        "features": {
            "age": 35,
            "reason_for_visit_code": ["vaccination_consultation"],
            "symptom_codes": ["dry_cough", "nasal_congestion", "sore_throat"],
            "symptom_duration_days": 5,
            "chronic_conditions": ["coronary_artery_disease", "hypertension"],
            "current_medications": ["amlodipine", "atorvastatin"],
            "allergy_status": ["reported"],
            "allergies": ["animal_dander", "mold", "pollen"],
            "visit_type": "consultation",
        },
    }


def test_health_is_liveness():
    with TestClient(app) as client:
        response = client.get("/health")
        assert response.status_code == 200
        assert response.json() == {"status": "ok"}


def test_ready_reflects_model_state():
    with TestClient(app) as client:
        response = client.get("/ready")
        if model_service.is_loaded:
            assert response.status_code == 200
            assert response.json()["model_loaded"] is True
        else:
            assert response.status_code == 503


def test_models_reports_loaded_state():
    with TestClient(app) as client:
        response = client.get("/v1/models")
        assert response.status_code == 200
        assert response.json()[0]["loaded"] is model_service.is_loaded


def test_invalid_single_value_list_is_rejected():
    payload = valid_payload()
    payload["features"]["reason_for_visit_code"] = [
        "vaccination_consultation",
        "prescription_renewal",
    ]
    with TestClient(app) as client:
        response = client.post("/v1/triage/predict", json=payload)
        assert response.status_code == 422


def test_prediction_when_model_loaded():
    with TestClient(app) as client:
        if not model_service.is_loaded:
            return
        response = client.post("/v1/triage/predict", json=valid_payload())
        assert response.status_code == 200
        body = response.json()
        assert body["inference_status"] == "success"
        assert body["model_id"] == "patient-triage-rf"
        assert body["urgency_score"] >= 0
        assert body["latency_ms"] >= 0


@pytest.fixture
def stub_prediction_client(monkeypatch):
    monkeypatch.setattr(model_service, "load", lambda: None)
    monkeypatch.setattr(model_service, "model", object())
    with TestClient(app) as client:
        yield client


@pytest.mark.parametrize(
    "score",
    [0.0, 100.0] + [
        score
        for threshold in (30.0, 61.0, 80.0)
        for score in (
            math.nextafter(threshold, -math.inf),
            threshold,
            math.nextafter(threshold, math.inf),
        )
    ],
)
def test_prediction_preserves_score(stub_prediction_client, monkeypatch, score):
    monkeypatch.setattr(model_service, "predict", lambda features: score)
    payload = valid_payload()

    response = stub_prediction_client.post("/v1/triage/predict", json=payload)

    assert response.status_code == 200
    body = response.json()
    assert body["request_id"] == payload["request_id"]
    assert body["urgency_score"] == score
    assert body["model_id"] == "patient-triage-rf"
    assert body["model_version"] == "1.0.0"
    assert body["inference_status"] == "success"
    assert body["latency_ms"] >= 0


@pytest.mark.parametrize(
    "score",
    [math.nan, -math.inf, math.inf, -0.01, 100.01],
)
def test_invalid_model_score_returns_inference_failure(
    stub_prediction_client, monkeypatch, score
):
    monkeypatch.setattr(model_service, "predict", lambda features: score)

    response = stub_prediction_client.post("/v1/triage/predict", json=valid_payload())

    assert response.status_code == 500
    assert response.json()["detail"]["code"] == "INFERENCE_FAILED"


def test_direct_selection_and_other_text_reach_prediction(stub_prediction_client, monkeypatch):
    payload = valid_payload()
    payload["features"]["reason_for_visit_code"] = ["Synthetic reason, with spaces"]
    payload["features"]["symptom_codes"] = ["dry_cough", "Synthetic text; headache"]
    payload["features"]["chronic_conditions"] = None
    del payload["features"]["current_medications"]
    payload["features"]["allergies"] = []

    def predict(features):
        assert features["reason_for_visit_code"] == ["Synthetic reason, with spaces"]
        assert features["symptom_codes"] == ["dry_cough", "Synthetic text; headache"]
        assert features["chronic_conditions"] == features["current_medications"] == features["allergies"] == []
        return 29.999999999999996

    monkeypatch.setattr(model_service, "predict", predict)
    response = stub_prediction_client.post("/v1/triage/predict", json=payload)
    assert response.status_code == 200
    assert response.json()["urgency_score"] == 29.999999999999996


def test_multilabel_delimiter_and_missing_token_stay_distinct():
    assert ModelService._join_or_missing([]) is None
    assert ModelService._join_or_missing(["dry_cough", "headache"]) == "dry_cough;headache"
    assert ModelService._join_or_missing(["unseen text"]) == "unseen text"
    assert ModelService._join_or_missing(["dry_cough;headache"]) == "__UNSEEN_SELECTION__"
    assert ModelService._join_or_missing(["__MISSING__"]) == "__UNSEEN_SELECTION__"
