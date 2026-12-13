from typing import Annotated, Literal
from uuid import UUID

from pydantic import BaseModel, ConfigDict, Field, StringConstraints, field_validator


NonEmptyCode = Annotated[str, Field(min_length=1, max_length=100, pattern=r"^[a-zA-Z0-9_-]+$")]
ReasonText = Annotated[str, StringConstraints(strip_whitespace=True, min_length=1, max_length=500)]
SelectionText = Annotated[str, StringConstraints(strip_whitespace=True, min_length=1, max_length=2000)]
AllergyText = Annotated[str, StringConstraints(strip_whitespace=True, min_length=1, max_length=1000)]


class TriageFeatures(BaseModel):
    """API representation of the model's nine input features."""

    model_config = ConfigDict(extra="forbid")

    age: int = Field(ge=0, le=120)
    reason_for_visit_code: list[ReasonText] = Field(min_length=1, max_length=1)
    symptom_codes: list[SelectionText] = Field(default_factory=list, max_length=50)
    symptom_duration_days: int = Field(ge=0, le=36500)
    chronic_conditions: list[SelectionText] = Field(default_factory=list, max_length=50)
    current_medications: list[SelectionText] = Field(default_factory=list, max_length=100)
    allergy_status: list[NonEmptyCode] = Field(min_length=1, max_length=1)
    allergies: list[AllergyText] = Field(default_factory=list, max_length=50)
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

class TriagePredictRequest(BaseModel):
    model_config = ConfigDict(extra="forbid")

    request_id: UUID
    contract_version: Literal["1.0"]
    features: TriageFeatures


class TriagePredictResponse(BaseModel):
    request_id: UUID
    urgency_score: float = Field(ge=0, le=100, allow_inf_nan=False)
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
