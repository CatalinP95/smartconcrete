"""Modelele de date folosite de agenți, de serviciul HTTP și de evaluare."""
from typing import Literal

from pydantic import BaseModel, ConfigDict, Field

# tipurile de constrângeri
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

# decizia: auto / escalate / negotiate
DECISION_AUTO = "auto"
DECISION_ESCALATE = "escalate"
DECISION_NEGOTIATE = "negotiate"

# starea unei constrângeri în negociere (aceeași valoare ca în .NET)
STATE_NEGOTIATING = "Negociere"


class OrderRef(BaseModel):
    """O comandă deschisă din SmartConcrete, trimisă agenților drept context."""
    order_code: str
    client: str = ""
    date: str = Field(description="YYYY-MM-DD")
    time: str | None = None
    volume: float = 0
    product: str = ""
    address: str = ""
    # --- planul cu capacitate ---
    station: str = Field(default="", description="codul stației care produce comanda")
    pump: bool = Field(default=False, description="livrarea are nevoie de pompă")


class Slot(BaseModel):
    """Un interval alternativ propus de planificator."""
    date: str
    time: str
    station: str = ""
    note: str = ""


class ActiveConstraint(BaseModel):
    """Constrângere înregistrată, încă nerezolvată (activă sau în negociere)."""
    id: str
    order_code: str
    type: str
    description: str
    state: str = "Activa"
    new_date: str | None = None
    new_time: str | None = None
    alternatives: list[Slot] = []


class Sender(BaseModel):
    """Expeditorul identificat de backend."""
    email: str | None = None
    name: str | None = None
    client: str | None = Field(default=None, description="numele clientului din SmartConcrete, dacă a fost identificat")
    client_order_codes: list[str] = Field(default_factory=list, description="comenzile deschise ale acestui client")


class StationCapacity(BaseModel):
    code: str
    hourly_capacity_m3: float = 40


class CapacityModel(BaseModel):
    """Resursele stației pentru verificarea capacității."""
    work_start: str = "06:00"
    work_end: str = "18:00"
    slot_minutes: int = 60
    stations: list[StationCapacity] = []
    default_station_capacity_m3: float = 40
    truck_count: int = 8
    truck_capacity_m3: float = 8
    truck_cycle_minutes: int = 60
    pump_count: int = 2
    pour_rate_m3_per_hour: float = 20
    # câte zile înainte caută planificatorul un interval liber
    search_days: int = 3
    max_alternatives: int = 3


class CapacityCheck(BaseModel):
    """Rezultatul verificării unui interval: cât e încărcată stația și ce resurse lipsesc."""
    ok: bool
    station: str = ""
    load_m3: float = 0
    capacity_m3: float = 0
    pumps_used: int = 0
    pump_count: int = 0
    trucks_used: int = 0
    truck_count: int = 0
    detail: str = ""


class AnalyzeRequest(BaseModel):
    message: str
    received_at: str = Field(description="momentul primirii, ISO 8601")
    orders: list[OrderRef]
    active_constraints: list[ActiveConstraint] = []
    draft_reply: bool = True
    # --- mesajul vine singur (email, simulator) ---
    channel: str = Field(default="manual", description="manual, email, sms sau simulator")
    subject: str | None = None
    sender: Sender | None = None
    # True: cazurile sigure primesc "auto"
    autonomy: bool = False
    # --- fără model de capacitate se calculează doar momentul limită ---
    capacity: CapacityModel | None = None


# --- ieșirile structurate ale LLM-ului (toate câmpurile cerute) ---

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
    # auto / escalate / negotiate
    decision: str = DECISION_ESCALATE
    decision_reasons: list[str] = []
    capacity: CapacityCheck | None = None
    alternatives: list[Slot] = []


class Usage(BaseModel):
    llm_calls: int = 0
    input_tokens: int = 0
    output_tokens: int = 0


class TraceStep(BaseModel):
    """Un pas din jurnalul agenților."""
    agent: str
    title: str
    detail: str = ""
    llm_calls: int = 0
    duration_ms: int = 0


class AnalyzeResponse(BaseModel):
    mode: str
    proposals: list[Proposal]
    reply_draft: str | None = None
    usage: Usage
    latency_ms: int
    trace: list[TraceStep] = []
    # setat când s-a mers pe reguli (LLM indisponibil)
    fallback_reason: str | None = None


# ====================== planul cu capacitate (look-ahead) ======================

class SlotLoad(BaseModel):
    time: str
    load_m3: float
    capacity_m3: float
    pumps_used: int
    trucks_used: int
    orders: list[str] = []
    status: str = Field(default="ok", description="ok, aproape sau depasit")


class StationDay(BaseModel):
    station: str
    capacity_m3: float
    slots: list[SlotLoad]


class DayPlan(BaseModel):
    date: str
    weekday: str
    orders: int
    volume_m3: float
    max_load_pct: float
    conflicts: int
    stations: list[StationDay]


class LookaheadRequest(BaseModel):
    from_date: str
    days: int = 7
    orders: list[OrderRef]
    capacity: CapacityModel = CapacityModel()


class LookaheadResponse(BaseModel):
    days: list[DayPlan]
    capacity: CapacityModel
    latency_ms: int = 0


# ====================== aprovizionarea ======================

class MaterialState(BaseModel):
    code: str
    name: str
    unit: str = ""
    stock: float = 0
    reorder_point: float = 0
    min_order_qty: float = 0
    # peste această cantitate comanda către furnizor nu pleacă fără dispecer
    auto_max_qty: float = 0
    lead_time_days: int = 2
    supplier_name: str = ""
    supplier_email: str = ""


class MaterialDemand(BaseModel):
    date: str
    material_code: str
    qty: float
    order_codes: list[str] = []


class IncomingSupply(BaseModel):
    material_code: str
    qty: float
    date: str
    state: str = ""


class SupplyPlanRequest(BaseModel):
    today: str
    horizon_days: int = 7
    materials: list[MaterialState]
    demand: list[MaterialDemand] = []
    incoming: list[IncomingSupply] = []
    autonomy: bool = True
    draft_messages: bool = True
    plant_name: str = "SmartConcrete"


class ProjectionDay(BaseModel):
    date: str
    stock_start: float
    demand: float
    incoming: float
    stock_end: float


class MaterialProjection(BaseModel):
    material_code: str
    material_name: str
    unit: str
    days: list[ProjectionDay]
    shortage_date: str | None = None
    covered_until: str | None = None


class SupplyProposal(BaseModel):
    material_code: str
    material_name: str
    unit: str
    qty: float
    needed_by: str
    order_by: str
    supplier_name: str
    supplier_email: str
    reason: str
    affected_orders: list[str] = []
    decision: str = DECISION_ESCALATE
    decision_reasons: list[str] = []
    message_subject: str = ""
    message_body: str = ""


class SupplyPlanResponse(BaseModel):
    mode: str
    proposals: list[SupplyProposal]
    projections: list[MaterialProjection]
    usage: Usage = Usage()
    latency_ms: int = 0
    trace: list[TraceStep] = []
    fallback_reason: str | None = None


class SupplyOrderRef(BaseModel):
    id: str
    material_name: str
    qty: float
    unit: str
    needed_by: str
    state: str = ""


class SupplierReplyRequest(BaseModel):
    message: str
    subject: str | None = None
    supplier_name: str = ""
    received_at: str
    supply_orders: list[SupplyOrderRef]


SupplierOutcome = Literal["confirmat", "intarziat", "partial", "respins", "neclar"]


class SupplierReplyItem(BaseModel):
    model_config = ConfigDict(extra="forbid")
    supply_order_id: str = Field(description="id-ul comenzii de aprovizionare la care se referă")
    outcome: SupplierOutcome
    confirmed_date: str | None = Field(description="data de livrare confirmată de furnizor, YYYY-MM-DD, sau null")
    confirmed_qty: float | None = Field(description="cantitatea confirmată, dacă diferă, altfel null")
    note: str = Field(description="o propoziție în română cu ce a spus furnizorul")


class SupplierReplyExtraction(BaseModel):
    model_config = ConfigDict(extra="forbid")
    items: list[SupplierReplyItem]


class SupplierReplyResponse(BaseModel):
    mode: str
    items: list[SupplierReplyItem]
    usage: Usage = Usage()
    latency_ms: int = 0
    trace: list[TraceStep] = []
    fallback_reason: str | None = None


# ====================== evenimente externe ======================

EventKind = Literal["vreme", "trafic", "statie", "altul"]


class ExternalEvent(BaseModel):
    kind: EventKind = "altul"
    title: str
    description: str = ""
    starts_at: str = Field(description="ISO 8601")
    ends_at: str = Field(description="ISO 8601")
    station: str | None = Field(default=None, description="codul stației afectate, dacă e cazul")
    severity: str = Field(default="mediu", description="scazut, mediu sau ridicat")


class EventAssessRequest(BaseModel):
    event: ExternalEvent
    received_at: str
    orders: list[OrderRef]
    capacity: CapacityModel = CapacityModel()
    draft_notice: bool = True


class EventImpact(BaseModel):
    order_code: str
    client: str
    date: str
    time: str | None
    risk: str
    recommendation: str = Field(description="muta, notifica, verifica")
    suggested_slot: Slot | None = None
    reason: str = ""


class EventAssessResponse(BaseModel):
    mode: str
    impacts: list[EventImpact]
    client_notice_draft: str | None = None
    usage: Usage = Usage()
    latency_ms: int = 0
    trace: list[TraceStep] = []
    fallback_reason: str | None = None
