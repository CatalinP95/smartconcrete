"""Sistemul multi-agent (Zhao et al., 2025) adaptat la comenzile de beton.

Agent 1 (limbaj natural)  -> extrage constrângerile din mesaj (LLM)
Agent 2 (constrângeri)    -> verifică extragerea pe datele reale și decide ce constrângeri active
                             sunt rezolvate (verificări deterministe + LLM doar când există constrângeri active)
Agent 3 (plan)            -> transformă constrângerile în modificări propuse ale comenzilor,
                             calculează momentul limită (LRM) și scrie un răspuns către client (LLM)

Toți agenții citesc și scriu aceeași stare (AgentState), ca în LangGraph-ul din articol.
"""
import json
import os
import time
import unicodedata
from datetime import datetime, timedelta
from typing import TypedDict

from langgraph.graph import END, START, StateGraph

import llm
from schemas import (
    ActiveConstraint,
    AnalyzeRequest,
    AnalyzeResponse,
    ExtractedConstraint,
    Extraction,
    OrderRef,
    Proposal,
    Review,
    SingleAgentOutput,
    Usage,
)

# Câte ore înainte de livrare trebuie confirmată replanificarea (producție, camion, pompă).
PLAN_LEAD_HOURS = float(os.environ.get("PLAN_LEAD_HOURS", "24"))
DEFAULT_TIME = "08:00"
# Calendarul explicit în context (AGENTS_CALENDAR=0 îl dezactivează, pentru ablație).
USE_CALENDAR = os.environ.get("AGENTS_CALENDAR", "1") != "0"

WEEKDAYS_RO = ["luni", "marți", "miercuri", "joi", "vineri", "sâmbătă", "duminică"]

EXTRACT_SYSTEM = """Ești agentul de procesare a limbajului natural al unei stații de betoane (aplicația SmartConcrete).
Primești un mesaj de la un client (email, SMS, WhatsApp sau o notiță după un telefon) și lista comenzilor deschise.
Extragi constrângerile care afectează livrările de beton.

Tipuri:
- amanare: livrarea se mută la altă dată sau oră. new_date = data nouă; dacă se schimbă doar ora, new_date = data comenzii. new_time doar dacă ora e precizată.
- modificare_volum: se schimbă cantitatea. new_volume = volumul TOTAL nou în mc (la "încă 5 mc" adaugi la volumul comenzii; la "cu 3 mc mai puțin" scazi).
- anulare: comanda nu mai are loc.
- restrictie: o condiție care blochează sau condiționează livrarea, fără o dată nouă (acces pe șantier, armătură neverificată, pompă, autorizație, vreme incertă, plată).
- confirmare: mesajul anunță că o problemă anunțată anterior s-a rezolvat sau confirmă explicit livrarea.
- irelevant: mesajul nu afectează nicio comandă (salut, factură, ofertă, mulțumiri, întrebări generale).

Reguli:
- O intrare pentru fiecare comandă afectată și fiecare schimbare. Un mesaj poate avea mai multe intrări.
- Dacă mesajul e irelevant, întoarce exact o intrare de tip irelevant, cu order_code null.
- order_code: doar coduri din listă. Dacă mesajul nu dă codul, identifică comanda după client, adresă, dată sau produs. Dacă rămân mai multe comenzi posibile sau niciuna, pune null.
- Datele relative ("mâine", "joi", "săptămâna viitoare") le calculezi față de momentul primirii mesajului.
- Nu inventa valori: un câmp care nu reiese din mesaj rămâne null.
- evidence: copiezi exact fragmentul din mesaj, fără să-l reformulezi.
- Mesajele pot fi fără diacritice, prescurtate sau cu greșeli de tastare."""

REVIEW_SYSTEM = """Ești agentul care gestionează constrângerile active ale comenzilor de beton.
O constrângere rămâne activă până când clientul anunță explicit că s-a rezolvat.
Primești mesajul nou, constrângerile extrase din el (cu index) și constrângerile active ale acelorași comenzi.
Pentru fiecare constrângere extrasă decizi dacă rezolvă o constrângere activă și care anume (resolves_constraint_id).
O confirmare sau o amânare care înlocuiește o restricție o pot rezolva; o restricție nouă de alt fel nu.
Dacă nu rezolvă nimic, resolves_constraint_id este null."""

SINGLE_SYSTEM = EXTRACT_SYSTEM + """

În plus, primești constrângerile active ale comenzilor. Pentru fiecare intrare completezi resolves_constraint_id:
id-ul constrângerii active pe care mesajul o rezolvă (de obicei la tipul confirmare), altfel null."""

REPLY_SYSTEM = """Scrii, în numele dispeceratului stației de betoane, un răspuns scurt (2-4 propoziții) către client, în română.
Confirmi ce ai înțeles din mesajul lui, comandă cu comandă, și spui că dispecerul va confirma definitiv programarea.
Nu promite nimic ce nu apare în modificările primite și nu adăuga detalii inventate."""


class AgentState(TypedDict, total=False):
    request: AnalyzeRequest
    usage: Usage
    extracted: list[ExtractedConstraint]
    resolutions: dict[int, str | None]
    proposals: list[Proposal]
    reply: str | None


# ---------- context comun ----------

def _received(request: AnalyzeRequest) -> datetime:
    return datetime.fromisoformat(request.received_at.replace("Z", "")).replace(tzinfo=None)


def _context(request: AnalyzeRequest, with_active: bool) -> str:
    received = _received(request)
    parts = [f"Momentul primirii: {WEEKDAYS_RO[received.weekday()]}, {received:%Y-%m-%d %H:%M}"]
    if USE_CALENDAR:
        # Îmbunătățire față de articol: modelul nu mai calculează singur ziua din săptămână.
        lines = []
        for i in range(15):
            d = received + timedelta(days=i)
            line = f"{WEEKDAYS_RO[d.weekday()]} {d:%Y-%m-%d}"
            if i == 0:
                line += " (azi)"
            elif i == 1:
                line += " (mâine)"
            lines.append(line)
        parts.append("Calendar (următoarele 14 zile):\n" + "\n".join(lines))
    parts += [
        "Comenzi deschise:",
        json.dumps([o.model_dump() for o in request.orders], ensure_ascii=False, indent=1),
    ]
    if with_active:
        parts += [
            "Constrângeri active:",
            json.dumps([c.model_dump() for c in request.active_constraints], ensure_ascii=False, indent=1),
        ]
    parts += ["Mesajul clientului:", request.message]
    return "\n\n".join(parts)


def _norm(s: str) -> str:
    s = unicodedata.normalize("NFKD", s.lower())
    s = "".join(ch for ch in s if not unicodedata.combining(ch))
    return " ".join(s.split())


# ---------- Agent 1: limbaj natural ----------

def extract_node(state: AgentState) -> AgentState:
    request = state["request"]
    result = llm.parse(EXTRACT_SYSTEM, _context(request, with_active=False), Extraction, state["usage"])
    return {"extracted": result.constraints}


# ---------- Agent 2: constrângeri ----------

def review_node(state: AgentState) -> AgentState:
    request = state["request"]
    extracted = state["extracted"]
    codes = {c.order_code for c in extracted if c.order_code}
    active = [a for a in request.active_constraints if a.order_code in codes]
    if not active:
        # Nimic de rezolvat: fără apel LLM.
        return {"resolutions": {}}

    user = "\n\n".join([
        "Mesajul nou:", request.message,
        "Constrângeri extrase:",
        json.dumps([{"index": i, **c.model_dump()} for i, c in enumerate(extracted)], ensure_ascii=False, indent=1),
        "Constrângeri active:",
        json.dumps([a.model_dump() for a in active], ensure_ascii=False, indent=1),
    ])
    review = llm.parse(REVIEW_SYSTEM, user, Review, state["usage"])
    # Acceptăm doar id-uri care există cu adevărat: un id inventat de model devine None.
    active_ids = {a.id for a in active}
    resolutions = {}
    for d in review.decisions:
        if d.resolves_constraint_id in active_ids:
            resolutions[d.index] = d.resolves_constraint_id
        else:
            resolutions[d.index] = None
    return {"resolutions": resolutions}


def ground(request: AnalyzeRequest, extracted: list[ExtractedConstraint],
           resolutions: dict[int, str | None]) -> list[Proposal]:
    """Verificările deterministe ale Agentului 2: tot ce propune LLM-ul se confruntă cu datele reale."""
    orders = {o.order_code: o for o in request.orders}
    message = _norm(request.message)
    received = _received(request)
    proposals = []
    for i, c in enumerate(extracted):
        if c.type == "irelevant":
            continue
        warnings = []
        found = c.order_code in orders
        if c.order_code and not found:
            warnings.append(f"Comanda {c.order_code} nu există în lista comenzilor deschise.")
        if not c.order_code:
            warnings.append("Comanda nu a putut fi identificată; alegeți-o manual.")
        if c.evidence and _norm(c.evidence) not in message:
            warnings.append("Fragmentul citat nu apare exact în mesaj; verificați extragerea.")
        new_date = c.new_date
        if new_date:
            try:
                if datetime.strptime(new_date, "%Y-%m-%d").date() < received.date():
                    warnings.append("Data nouă este în trecut.")
            except ValueError:
                warnings.append(f"Data '{new_date}' nu este validă.")
                new_date = None
        if c.type == "amanare" and not new_date and found:
            warnings.append("Amânare fără dată nouă; stabiliți data cu clientul.")
        if c.new_volume is not None and c.new_volume <= 0:
            warnings.append("Volumul nou trebuie să fie pozitiv.")
        proposals.append(Proposal(
            type=c.type,
            order_code=c.order_code,
            order_found=found,
            new_date=new_date,
            new_time=c.new_time,
            new_volume=c.new_volume,
            description=c.description,
            evidence=c.evidence,
            resolves_constraint_id=resolutions.get(i),
            warnings=warnings,
        ))
    return proposals


# ---------- Agent 3: plan ----------

def plan(request: AnalyzeRequest, proposals: list[Proposal]) -> list[Proposal]:
    """Calculează momentul limită (Last Responsible Moment) pentru fiecare comandă afectată."""
    orders = {o.order_code: o for o in request.orders}
    received = _received(request)
    for p in proposals:
        order = orders.get(p.order_code)
        if not order or p.type in ("confirmare", "restrictie"):
            continue
        day = p.new_date or order.date
        hour = p.new_time or order.time or DEFAULT_TIME
        try:
            delivery = datetime.strptime(f"{day} {hour}", "%Y-%m-%d %H:%M")
        except ValueError:
            continue
        # La anulare contează ora inițială: producția trebuie oprită înainte de ea.
        if p.type == "anulare":
            delivery = datetime.strptime(f"{order.date} {order.time or DEFAULT_TIME}", "%Y-%m-%d %H:%M")
        lrm = delivery - timedelta(hours=PLAN_LEAD_HOURS)
        p.last_responsible_moment = lrm.strftime("%Y-%m-%dT%H:%M")
        if lrm < received:
            p.warnings.append("Momentul limită a trecut: confirmați imediat cu stația și șoferii.")
    return proposals


def plan_node(state: AgentState) -> AgentState:
    request = state["request"]
    proposals = plan(request, ground(request, state["extracted"], state.get("resolutions", {})))
    reply = None
    if request.draft_reply and proposals:
        user = "\n\n".join([
            "Mesajul clientului:", request.message,
            "Modificări înțelese:",
            json.dumps([p.model_dump(include={"type", "order_code", "new_date", "new_time", "new_volume", "description"})
                        for p in proposals], ensure_ascii=False, indent=1),
        ])
        reply = llm.text(REPLY_SYSTEM, user, state["usage"])
    return {"proposals": proposals, "reply": reply}


def _has_relevant(state: AgentState) -> str:
    """Muchia condiționată: dacă totul e irelevant, graful se oprește după Agentul 1."""
    for c in state["extracted"]:
        if c.type != "irelevant":
            return "review"
    return "done"


def build_graph():
    graph = StateGraph(AgentState)
    graph.add_node("extract", extract_node)
    graph.add_node("review", review_node)
    graph.add_node("plan", plan_node)
    graph.add_edge(START, "extract")
    graph.add_conditional_edges("extract", _has_relevant, {"review": "review", "done": END})
    graph.add_edge("review", "plan")
    graph.add_edge("plan", END)
    return graph.compile()


GRAPH = build_graph()


def analyze_multi_agent(request: AnalyzeRequest) -> AnalyzeResponse:
    """Varianta din articol: cei 3 agenți, rulați prin graf."""
    start = time.perf_counter()
    usage = Usage()
    state = GRAPH.invoke({"request": request, "usage": usage})
    return AnalyzeResponse(
        mode="multi_agent",
        proposals=state.get("proposals", []),
        reply_draft=state.get("reply"),
        usage=usage,
        latency_ms=int((time.perf_counter() - start) * 1000),
    )


def analyze_single_agent(request: AnalyzeRequest) -> AnalyzeResponse:
    """Ablație: un singur apel LLM face extragerea și rezolvarea; verificările și planul rămân aceleași."""
    start = time.perf_counter()
    usage = Usage()
    result = llm.parse(SINGLE_SYSTEM, _context(request, with_active=True), SingleAgentOutput, usage)
    active_ids = {a.id for a in request.active_constraints}
    resolutions = {}
    extracted = []
    for i, c in enumerate(result.constraints):
        resolutions[i] = c.resolves_constraint_id if c.resolves_constraint_id in active_ids else None
        extracted.append(ExtractedConstraint(**c.model_dump(exclude={"resolves_constraint_id"})))
    proposals = plan(request, ground(request, extracted, resolutions))
    return AnalyzeResponse(
        mode="single_agent",
        proposals=proposals,
        usage=usage,
        latency_ms=int((time.perf_counter() - start) * 1000),
    )
