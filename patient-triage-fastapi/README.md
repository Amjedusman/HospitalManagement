# Patient Triage FastAPI Inference Service

A small FastAPI application serving the fitted Random Forest regression pipeline.

## Requirements

- Python 3.14.4
- Model artifacts in `artifacts/`:
  - `triage_random_forest.joblib`
  - `triage_preprocessing.py`
  - `model_metadata.json`

The provided model metadata reports `scikit-learn` **1.10.0**. Keep this exact version when loading the Joblib artifact. Scikit-learn does not guarantee persisted-model compatibility across versions. The other dependency ranges in `requirements.txt` are installation constraints; for reproducible deployment, record the exact resolved versions after installing and use the same lock file in each environment.

> Only load Joblib files from trusted sources. Joblib uses Python pickle-based deserialization.

## Windows setup (PowerShell)

```powershell
py -3.14 -m venv .venv
.venv\\Scripts\\Activate.ps1
python --version
python -m pip install --upgrade pip
pip install -r requirements.txt
```

Confirm Python reports `3.14.4`, then confirm the key version:

```powershell
python -c "import sys, sklearn; print(sys.version); print('scikit-learn:', sklearn.__version__)"
```

It must report scikit-learn `1.10.0`.

If `scikit-learn==1.10.0` or a dependency has no compatible wheel for your exact Python/platform, do not silently downgrade scikit-learn and load the artifact anyway. Reconcile the training and serving environments first.

## Run

From the project root:

```powershell
uvicorn app.main:app --host 127.0.0.1 --port 8000 --reload
```

- Swagger UI: http://127.0.0.1:8000/docs
- Scalar: http://127.0.0.1:8000/scalar
- ReDoc: http://127.0.0.1:8000/redoc
- Liveness: http://127.0.0.1:8000/health
- Readiness: http://127.0.0.1:8000/ready
- Models: http://127.0.0.1:8000/v1/models

The app deliberately remains running if model loading fails. `/health` still reports process liveness, while `/ready` returns HTTP 503 and explains why the model is not loaded. Prediction also returns HTTP 503 until the model is loaded.

## Example request

```json
{
  "request_id": "8d8d5f1c-9f11-4f89-ae0e-3c3f9b6e7a10",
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
    "visit_type": "consultation"
  }
}
```

`reason_for_visit_code` and `allergy_status` are lists in the HTTP contract but represent single categorical values in the training dataset. The API therefore requires exactly one item in each list and converts it to a scalar string.

The four multi-value fields are converted to the semicolon-delimited representation used during training. An empty list becomes `None`, which the fitted preprocessing transformer treats as missing. `record_id` is not accepted or sent to the model.

## Example response

```json
{
  "request_id": "8d8d5f1c-9f11-4f89-ae0e-3c3f9b6e7a10",
  "urgency_score": 34.1234,
  "model_id": "patient-triage-rf",
  "model_version": "1.0.0",
  "inference_status": "success",
  "latency_ms": 2.5
}
```

The numeric score above is illustrative. The API returns the model's score without decimal rounding. The score must be finite and between 0 and 100 inclusive. .NET interprets the score and owns the urgency bands and workflow decisions.

## Error behavior

- `422`: Pydantic request validation failure (invalid UUID, contract version, missing/extra fields, invalid types, invalid code lists, or out-of-range numeric values).
- `503`: model not loaded; readiness and prediction are unavailable.
- `500`: inference failure, including a non-finite or out-of-range model score. The response uses `INFERENCE_FAILED`. Internal exception details are logged.

## Training/inference encoding parity

The model was trained with:
- `reason_for_visit_code`: scalar categorical string
- `allergy_status`: scalar categorical string
- `visit_type`: scalar categorical string
- `symptom_codes`, `chronic_conditions`, `current_medications`, `allergies`: semicolon-separated strings processed by `SemicolonMultiLabelBinarizer`

This API adapter preserves that representation. The saved sklearn Pipeline contains the fitted encoders and Random Forest; do not refit or recreate encoders in the API.

## Manual verification

Start the service using the command above. Check that `GET /health` reports liveness, `GET /ready` reports that the model is loaded, and `GET /v1/models` lists its metadata. Submit the example prediction request and confirm the response echoes the request ID and returns a finite urgency score from 0 to 100. Omit a required field and confirm the API rejects the request with HTTP 422.
