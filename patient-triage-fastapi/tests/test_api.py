from uuid import uuid4

from fastapi.testclient import TestClient

from app.main import app
from app.services.model_service import model_service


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
