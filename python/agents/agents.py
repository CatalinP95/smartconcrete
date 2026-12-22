"""Sistemul multi-agent (Zhao et al., 2025) adaptat la comenzile de beton.

Agent 1 (limbaj natural)  -> extrage constrângerile din mesaj (LLM)
Agent 2 (constrângeri)    -> verifică extragerea pe datele reale și decide ce constrângeri active
                             sunt rezolvate (verificări deterministe + LLM doar când există constrângeri active)
Agent 3 (plan)            -> transformă constrângerile în modificări propuse ale comenzilor și
                             calculează momentul limită (LRM)
Agent 4 (supervizor)      -> politica de autonomie: ce se aplică singur și ce merge la dispecer
Agent 5 (comunicare)      -> scrie răspunsul către client, în funcție de deciziile luate (LLM)

Toți agenții citesc și scriu aceeași stare (AgentState), ca în LangGraph-ul din articol, și lasă
în `trace` un jurnal al pașilor: ce au făcut, câte apeluri LLM și cât a durat.
"""
import json
import operator
import os
import time
import unicodedata
from datetime import datetime, timedelta
from typing import Annotated, TypedDict

from langgraph.graph import END, START, StateGraph

import llm
from schemas import (
    DECISION_AUTO,
    DECISION_ESCALATE,
    ActiveConstraint,
    AnalyzeRequest,
    AnalyzeResponse,
    ExtractedConstraint,
    Extraction,
    OrderRef,
    Proposal,
    Review,
    SingleAgentOutput,
    TraceStep,
    Usage,
)

# Câte ore înainte de livrare trebuie confirmată replanificarea (producție, camion, pompă).
PLAN_LEAD_HOURS = float(os.environ.get("PLAN_LEAD_HOURS", "24"))
DEFAULT_TIME = "08:00"
# Calendarul explicit în context (AGENTS_CALENDAR=0 îl dezactivează, pentru ablație).
USE_CALENDAR = os.environ.get("AGENTS_CALENDAR", "1") != "0"
# Peste acest procent, o schimbare de volum nu se mai aplică automat.
AUTO_MAX_VOLUME_CHANGE_PCT = float(os.environ.get("AUTO_MAX_VOLUME_CHANGE_PCT", "50"))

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
- Dacă expeditorul a fost identificat ca un client, comenzile lui (client_order_codes) au prioritate; nu alege comanda altui client decât dacă mesajul o numește explicit prin cod.
- Datele relative ("mâine", "joi", "săptămâna viitoare") le calculezi față de momentul primirii mesajului.
- Nu inventa valori: un câmp care nu reiese din mesaj rămâne null.
- evidence: copiezi exact fragmentul din mesaj, fără să-l reformulezi.
- Mesajele pot fi fără diacritice, prescurtate sau cu greșeli de tastare. Ignoră semnăturile, formulele de politețe și textul citat din mesaje anterioare."""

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
Confirmi ce ai înțeles din mesajul lui, comandă cu comandă. Fiecare modificare are o stare:
- "confirmată": programarea a fost deja actualizată în sistem; o confirmi ferm.
- "în așteptare": dispecerul o va verifica și confirma; spui exact asta, fără să promiți rezultatul.
Nu promite nimic ce nu apare în modificările primite și nu adăuga detalii inventate. Nu semna cu un nume de persoană."""


class AgentState(TypedDict, total=False):
    request: AnalyzeRequest
    usage: Usage
    extracted: list[ExtractedConstraint]
    resolutions: dict[int, str | None]
    proposals: list[Proposal]
    reply: str | None
    # Fiecare nod adaugă pașii lui; LangGraph le concatenează (reducer operator.add).
    trace: Annotated[list[TraceStep], operator.add]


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
    if request.sender:
        parts += ["Expeditor (identificat de sistem):", json.dumps(request.sender.model_dump(), ensure_ascii=False)]
    if request.channel != "manual":
        parts.append(f"Canal: {request.channel}")
    if request.subject:
        parts.append(f"Subiect: {request.subject}")
    parts += ["Mesajul clientului:", request.message]
    return "\n\n".join(parts)


def _norm(s: str) -> str:
    s = unicodedata.normalize("NFKD", s.lower())
    s = "".join(ch for ch in s if not unicodedata.combining(ch))
    return " ".join(s.split())


def _step(agent: str, title: str, detail: str, usage: Usage, calls_before: int, started: float) -> TraceStep:
    return TraceStep(agent=agent, title=title, detail=detail, llm_calls=usage.llm_calls - calls_before,
                     duration_ms=int((time.perf_counter() - started) * 1000))


# ---------- Agent 1: limbaj natural ----------

def extract_node(state: AgentState) -> AgentState:
    request, usage = state["request"], state["usage"]
    started, calls = time.perf_counter(), usage.llm_calls
    result = llm.parse(EXTRACT_SYSTEM, _context(request, with_active=False), Extraction, usage)
    kinds = [c.type for c in result.constraints]
    detail = ", ".join(f"{c.type} {c.order_code or '?'}" for c in result.constraints) or "nimic"
    title = "Mesaj irelevant" if kinds == ["irelevant"] else f"{len(result.constraints)} constrângeri extrase"
    return {"extracted": result.constraints,
            "trace": [_step("Agent 1 · limbaj natural", title, detail, usage, calls, started)]}


# ---------- Agent 2: constrângeri ----------

def review_node(state: AgentState) -> AgentState:
    request, usage = state["request"], state["usage"]
    started, calls = time.perf_counter(), usage.llm_calls
    extracted = state["extracted"]
    codes = {c.order_code for c in extracted if c.order_code}
    active = [a for a in request.active_constraints if a.order_code in codes]
    if not active:
        # Nimic de rezolvat: fără apel LLM.
        return {"resolutions": {},
                "trace": [_step("Agent 2 · constrângeri", "Nicio constrângere activă pe comenzile afectate",
                                "verificări deterministe, fără apel LLM", usage, calls, started)]}

    user = "\n\n".join([
        "Mesajul nou:", request.message,
        "Constrângeri extrase:",
        json.dumps([{"index": i, **c.model_dump()} for i, c in enumerate(extracted)], ensure_ascii=False, indent=1),
        "Constrângeri active:",
        json.dumps([a.model_dump() for a in active], ensure_ascii=False, indent=1),
    ])
    review = llm.parse(REVIEW_SYSTEM, user, Review, usage)
    # Acceptăm doar id-uri care există cu adevărat: un id inventat de model devine None.
    active_ids = {a.id for a in active}
    resolutions = {}
    for d in review.decisions:
        if d.resolves_constraint_id in active_ids:
            resolutions[d.index] = d.resolves_constraint_id
        else:
            resolutions[d.index] = None
    resolved = sum(1 for v in resolutions.values() if v)
    return {"resolutions": resolutions,
            "trace": [_step("Agent 2 · constrângeri", f"{len(active)} constrângeri active verificate",
                            f"{resolved} rezolvate de mesaj", usage, calls, started)]}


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
    request, usage = state["request"], state["usage"]
    started, calls = time.perf_counter(), usage.llm_calls
    proposals = plan(request, ground(request, state["extracted"], state.get("resolutions", {})))
    warned = sum(1 for p in proposals if p.warnings)
    return {"proposals": proposals,
            "trace": [_step("Agent 3 · plan", f"{len(proposals)} modificări propuse, {warned} cu avertismente",
                            "; ".join(f"{p.type} {p.order_code or '?'} LRM {p.last_responsible_moment or '-'}"
                                      for p in proposals), usage, calls, started)]}


# ---------- Agent 4: supervizor (politica de autonomie) ----------

def decide(request: AnalyzeRequest, proposals: list[Proposal]) -> list[Proposal]:
    """Decide, cu reguli explicite, ce se aplică fără dispecer. Orice îndoială înseamnă escaladare.

    Diferența față de articol: acolo planul se modifică automat întotdeauna; aici autonomia e
    condiționată de verificări, iar motivele escaladării sunt vizibile dispecerului.
    """
    orders = {o.order_code: o for o in request.orders}
    sender = request.sender
    for p in proposals:
        reasons = []
        if not request.autonomy:
            reasons.append("Mod manual: decizia rămâne la dispecer.")
        if not p.order_found:
            reasons.append("Comanda nu a fost identificată cu certitudine.")
        if p.warnings:
            reasons.append("Verificările au ridicat avertismente.")
        if p.type == "anulare":
            reasons.append("Anulările se aprobă întotdeauna de dispecer.")
        order = orders.get(p.order_code)
        if order:
            if sender is None or not sender.client:
                reasons.append("Expeditorul nu a fost identificat ca un client cunoscut.")
            elif _norm(sender.client) != _norm(order.client):
                reasons.append(f"Expeditorul ({sender.client}) nu este clientul comenzii ({order.client}).")
        if p.type == "amanare" and not (p.new_date or p.new_time):
            reasons.append("Amânare fără dată sau oră nouă.")
        if p.type == "modificare_volum":
            if p.new_volume is None or p.new_volume <= 0:
                reasons.append("Volumul nou lipsește.")
            elif order and order.volume > 0:
                pct = abs(p.new_volume - order.volume) / order.volume * 100
                if pct > AUTO_MAX_VOLUME_CHANGE_PCT:
                    reasons.append(f"Schimbare de volum de {pct:.0f}%, peste pragul de {AUTO_MAX_VOLUME_CHANGE_PCT:.0f}%.")
        if p.type == "confirmare" and not p.resolves_constraint_id:
            reasons.append("Confirmarea nu rezolvă nicio constrângere activă.")
        p.decision = DECISION_ESCALATE if reasons else DECISION_AUTO
        p.decision_reasons = reasons
    return proposals


def decide_node(state: AgentState) -> AgentState:
    request, usage = state["request"], state["usage"]
    started, calls = time.perf_counter(), usage.llm_calls
    proposals = decide(request, state["proposals"])
    auto = sum(1 for p in proposals if p.decision == DECISION_AUTO)
    detail = "; ".join(f"{p.type} {p.order_code or '?'}: {p.decision}" +
                       (f" ({p.decision_reasons[0]})" if p.decision_reasons else "") for p in proposals)
    return {"proposals": proposals,
            "trace": [_step("Agent 4 · supervizor", f"{auto} aplicate automat, {len(proposals) - auto} escaladate",
                            detail, usage, calls, started)]}


# ---------- Agent 5: comunicare ----------

def reply_node(state: AgentState) -> AgentState:
    request, usage = state["request"], state["usage"]
    started, calls = time.perf_counter(), usage.llm_calls
    proposals = state["proposals"]
    if not (request.draft_reply and proposals):
        return {"reply": None,
                "trace": [_step("Agent 5 · comunicare", "Fără răspuns", "nimic de confirmat clientului",
                                usage, calls, started)]}
    changes = []
    for p in proposals:
        item = p.model_dump(include={"type", "order_code", "new_date", "new_time", "new_volume", "description"})
        item["stare"] = "confirmată" if p.decision == DECISION_AUTO else "în așteptare"
        changes.append(item)
    user = "\n\n".join([
        "Mesajul clientului:", request.message,
        "Modificări înțelese:", json.dumps(changes, ensure_ascii=False, indent=1),
    ])
    reply = llm.text(REPLY_SYSTEM, user, usage)
    return {"reply": reply,
            "trace": [_step("Agent 5 · comunicare", "Răspuns pentru client scris", reply[:160], usage, calls, started)]}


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
    graph.add_node("decide", decide_node)
    graph.add_node("reply", reply_node)
    graph.add_edge(START, "extract")
    graph.add_conditional_edges("extract", _has_relevant, {"review": "review", "done": END})
    graph.add_edge("review", "plan")
    graph.add_edge("plan", "decide")
    graph.add_edge("decide", "reply")
    graph.add_edge("reply", END)
    return graph.compile()


GRAPH = build_graph()


def analyze_multi_agent(request: AnalyzeRequest) -> AnalyzeResponse:
    """Varianta din articol: agenții, rulați prin graf."""
    start = time.perf_counter()
    usage = Usage()
    state = GRAPH.invoke({"request": request, "usage": usage, "trace": []})
    return AnalyzeResponse(
        mode="multi_agent",
        proposals=state.get("proposals", []),
        reply_draft=state.get("reply"),
        usage=usage,
        latency_ms=int((time.perf_counter() - start) * 1000),
        trace=state.get("trace", []),
    )


def analyze_single_agent(request: AnalyzeRequest) -> AnalyzeResponse:
    """Ablație: un singur apel LLM face extragerea și rezolvarea; verificările, planul și politica rămân aceleași."""
    start = time.perf_counter()
    usage = Usage()
    result = llm.parse(SINGLE_SYSTEM, _context(request, with_active=True), SingleAgentOutput, usage)
    active_ids = {a.id for a in request.active_constraints}
    resolutions = {}
    extracted = []
    for i, c in enumerate(result.constraints):
        resolutions[i] = c.resolves_constraint_id if c.resolves_constraint_id in active_ids else None
        extracted.append(ExtractedConstraint(**c.model_dump(exclude={"resolves_constraint_id"})))
    proposals = decide(request, plan(request, ground(request, extracted, resolutions)))
    return AnalyzeResponse(
        mode="single_agent",
        proposals=proposals,
        usage=usage,
        latency_ms=int((time.perf_counter() - start) * 1000),
        trace=[TraceStep(agent="Un singur apel LLM", title=f"{len(proposals)} modificări propuse",
                         llm_calls=usage.llm_calls, duration_ms=int((time.perf_counter() - start) * 1000))],
    )
