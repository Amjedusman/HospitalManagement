import json
import logging
import sys
from pathlib import Path
from typing import Any

import joblib
import pandas as pd
import sklearn

from app.core.config import MODEL_PATH, METADATA_PATH

logger = logging.getLogger(__name__)

# The model's fitted preprocessing pipeline references this custom class.
# Add the artifacts directory to sys.path before joblib deserializes the model.
ARTIFACTS_DIR = MODEL_PATH.parent
if str(ARTIFACTS_DIR) not in sys.path:
    sys.path.insert(0, str(ARTIFACTS_DIR))

# Keep exactly the same input column names and ordering used during training.
MODEL_FEATURE_COLUMNS = [
    "age",
    "symptom_duration_days",
    "reason_for_visit_code",
    "allergy_status",
    "visit_type",
    "symptom_codes",
    "chronic_conditions",
    "current_medications",
    "allergies",
]


class ModelService:
    def __init__(self) -> None:
        self.model = None
        self.metadata: dict[str, Any] | None = None
        self.load_error: str | None = None

    @property
    def is_loaded(self) -> bool:
        return self.model is not None

    def load(self) -> None:
        """Load the fitted pipeline once during application startup."""
        self.model = None
        self.metadata = None
        self.load_error = None

        try:
            if not MODEL_PATH.is_file():
                raise FileNotFoundError(f"Model artifact not found: {MODEL_PATH}")
            if not METADATA_PATH.is_file():
                raise FileNotFoundError(f"Model metadata not found: {METADATA_PATH}")

            with METADATA_PATH.open("r", encoding="utf-8") as file:
                metadata = json.load(file)

            if metadata.get("target") != "urgency_score":
                raise ValueError("Artifact metadata target must be 'urgency_score'.")

            trained_sklearn_version = metadata.get("scikit_learn_version")
            if not trained_sklearn_version:
                raise ValueError("Artifact metadata does not record scikit_learn_version.")
            if sklearn.__version__ != trained_sklearn_version:
                raise RuntimeError(
                    "scikit-learn version mismatch: artifact was trained with "
                    f"{trained_sklearn_version}, but this service has {sklearn.__version__}. "
                    "Install the matching version or retrain/export the model in this environment."
                )

            expected = set(MODEL_FEATURE_COLUMNS)
            actual = set(metadata.get("predictors", []))
            if actual != expected:
                raise ValueError(
                    "Model metadata predictors do not match the API inference contract."
                )
            if "record_id" not in metadata.get("excluded_columns", []):
                raise ValueError("Metadata must confirm that record_id was excluded.")

            # Joblib/pickle artifacts must only be loaded from trusted sources.
            model = joblib.load(MODEL_PATH)

            if not callable(getattr(model, "predict", None)):
                raise TypeError("Loaded artifact does not expose a predict() method.")

            self.model = model
            self.metadata = metadata
            logger.info("Triage model loaded successfully.")
        except Exception as exc:
            self.model = None
            self.metadata = None
            self.load_error = f"{type(exc).__name__}: {exc}"
            logger.exception("Unable to load triage inference model.")

    def predict(self, features: dict[str, Any]) -> float:
        if not self.is_loaded:
            raise RuntimeError("Inference model is not loaded.")

        # API lists are converted to the exact semicolon-delimited strings
        # used by the training CSV. Single-valued list fields are validated
        # to contain exactly one item by Pydantic.
        model_row = {
            "age": features["age"],
            "symptom_duration_days": features["symptom_duration_days"],
            "reason_for_visit_code": features["reason_for_visit_code"][0],
            "allergy_status": features["allergy_status"][0],
            "visit_type": features["visit_type"],
            "symptom_codes": self._join_or_missing(features["symptom_codes"]),
            "chronic_conditions": self._join_or_missing(features["chronic_conditions"]),
            "current_medications": self._join_or_missing(features["current_medications"]),
            "allergies": self._join_or_missing(features["allergies"]),
        }

        frame = pd.DataFrame([model_row], columns=MODEL_FEATURE_COLUMNS)
        prediction = float(self.model.predict(frame)[0])

        if not pd.notna(prediction):
            raise ValueError("Model returned a non-finite urgency score.")
        return prediction

    @staticmethod
    def _join_or_missing(values: list[str]) -> str | None:
        # Empty API lists represent missing values. The fitted training
        # transformer maps missing values to its __MISSING__ token. An
        # unrecognized entry contributes no fitted feature, even if the text
        # contains the training delimiter or spells the reserved missing token.
        if not values:
            return None
        return ";".join(
            "__UNSEEN_SELECTION__" if ";" in value or value == "__MISSING__" else value
            for value in values
        )


model_service = ModelService()
