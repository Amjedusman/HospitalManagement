from pathlib import Path

PROJECT_ROOT = Path(__file__).resolve().parents[2]
ARTIFACTS_DIR = PROJECT_ROOT / "artifacts"

MODEL_PATH = ARTIFACTS_DIR / "triage_random_forest.joblib"
METADATA_PATH = ARTIFACTS_DIR / "model_metadata.json"

MODEL_ID = "patient-triage-rf"
MODEL_VERSION = "1.0.0"
CONTRACT_VERSION = "1.0"
