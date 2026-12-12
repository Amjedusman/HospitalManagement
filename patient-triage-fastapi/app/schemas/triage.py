from typing import Annotated, Literal
from uuid import UUID

from pydantic import BaseModel, ConfigDict, Field, field_validator


NonEmptyCode = Annotated[str, Field(min_length=1, max_length=100, pattern=r"^[a-zA-Z0-9_-]+$")]


class TriageFeatures(BaseModel):
    """API representation of the model's nine input features."""

    model_config = ConfigDict(extra="forbid")

    age: int = Field(ge=0, le=120)
    reason_for_visit_code: list[NonEmptyCode] = Field(min_length=1, max_length=1)
    symptom_codes: list[NonEmptyCode] = Field(default_factory=list, max_length=50)
    symptom_duration_days: int = Field(ge=0, le=36500)
    chronic_conditions: list[NonEmptyCode] = Field(default_factory=list, max_length=50)
    current_medications: list[NonEmptyCode] = Field(default_factory=list, max_length=100)
    allergy_status: list[NonEmptyCode] = Field(min_length=1, max_length=1)
    allergies: list[NonEmptyCode] = Field(default_factory=list, max_length=50)
    visit_type: NonEmptyCode

    @field_validator(
        "symptom_codes",
        "chronic_conditions",
        "current_medications",
        "allergies",
        mode="before",
    )
    @classmethod
    def normalize_optional_lists(cls, value):
        # Missing or explicit null optional list values become empty lists.
        return [] if value is None else value

    @field_validator("reason_for_visit_code", "allergy_status")
    @classmethod
    def strip_single_value_lists(cls, value):
        cleaned = [item.strip() for item in value]
        if any(not item for item in cleaned):
            raise ValueError("List values cannot be blank.")
        return cleaned


class TriagePredictRequest(BaseModel):
    model_config = ConfigDict(extra="forbid")

    request_id: UUID
    contract_version: Literal["1.0"]
    features: TriageFeatures


class TriagePredictResponse(BaseModel):
    request_id: UUID
    urgency_score: float = Field(ge=0)
    model_id: str
    model_version: str
    inference_status: Literal["success"]
    latency_ms: float = Field(ge=0)


class ModelInfo(BaseModel):
    model_id: str
    model_version: str
    model_type: str
    target: str
    loaded: bool
    contract_version: str


class HealthResponse(BaseModel):
    status: Literal["ok"]


class ReadinessResponse(BaseModel):
    status: Literal["ready"]
    model_loaded: Literal[True]
    model_id: str
    model_version: str
