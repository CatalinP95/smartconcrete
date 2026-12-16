"""Modelele de date folosite de agenți, de serviciul HTTP și de evaluare."""
from typing import Literal

from pydantic import BaseModel, ConfigDict, Field

# Tipurile de constrângeri pe care le extragem din mesajele clienților.
# "confirmare" = mesajul rezolvă o constrângere deja activă (ex. "armătura e gata, turnăm").
ConstraintType = Literal[
    "amanare",
    "modificare_volum",
    "anulare",
    "restrictie",
    "confirmare",
    "irelevant",
]
CONSTRAINT_TYPES: tuple[str, ...] = ConstraintType.__args__


class OrderRef(BaseModel):
    """O comandă deschisă din SmartConcrete, trimisă agenților drept context."""
    order_code: str
    client: str = ""
    date: str = Field(description="YYYY-MM-DD")
    time: str | None = None
    volume: float = 0
    product: str = ""
    address: str = ""


class ActiveConstraint(BaseModel):
    """O constrângere deja înregistrată și încă nerezolvată."""
    id: str
    order_code: str
    type: str
    description: str


class AnalyzeRequest(BaseModel):
    message: str
    received_at: str = Field(description="momentul primirii, ISO 8601")
    orders: list[OrderRef]
    active_constraints: list[ActiveConstraint] = []
    draft_reply: bool = True


# --- ieșirile structurate ale LLM-ului (fără valori implicite: toate câmpurile sunt cerute) ---

class ExtractedConstraint(BaseModel):
    model_config = ConfigDict(extra="forbid")
    type: ConstraintType
    order_code: str | None = Field(description="codul comenzii din listă, sau null dacă nu se poate identifica")
    new_date: str | None = Field(description="data nouă YYYY-MM-DD, doar pentru amanare")
    new_time: str | None = Field(description="ora nouă HH:MM, dacă e menționată")
    new_volume: float | None = Field(description="volumul nou total în mc, doar pentru modificare_volum")
    description: str = Field(description="o propoziție în română")
    evidence: str = Field(description="fragmentul exact din mesaj care justifică constrângerea")


class Extraction(BaseModel):
    model_config = ConfigDict(extra="forbid")
    constraints: list[ExtractedConstraint]


class ResolutionDecision(BaseModel):
    model_config = ConfigDict(extra="forbid")
    index: int = Field(description="indexul constrângerii extrase")
    resolves_constraint_id: str | None = Field(description="id-ul constrângerii active rezolvate, sau null")
    reason: str


class Review(BaseModel):
    model_config = ConfigDict(extra="forbid")
    decisions: list[ResolutionDecision]


class SingleAgentConstraint(ExtractedConstraint):
    """Varianta single-agent: extragere și rezolvare într-un singur apel."""
    resolves_constraint_id: str | None


class SingleAgentOutput(BaseModel):
    model_config = ConfigDict(extra="forbid")
    constraints: list[SingleAgentConstraint]


# --- răspunsul serviciului ---

class Proposal(BaseModel):
    type: str
    order_code: str | None
    order_found: bool
    new_date: str | None = None
    new_time: str | None = None
    new_volume: float | None = None
    description: str = ""
    evidence: str = ""
    resolves_constraint_id: str | None = None
    last_responsible_moment: str | None = None
    warnings: list[str] = []


class Usage(BaseModel):
    llm_calls: int = 0
    input_tokens: int = 0
    output_tokens: int = 0


class AnalyzeResponse(BaseModel):
    mode: str
    proposals: list[Proposal]
    reply_draft: str | None = None
    usage: Usage
    latency_ms: int
