"""Agentul 6: proiecția stocurilor, comenzile către furnizori și citirea răspunsurilor lor."""
from __future__ import annotations

import json
import math
import re
import time
import unicodedata
from datetime import datetime, timedelta

import llm
from schemas import (
    DECISION_AUTO,
    DECISION_ESCALATE,
    MaterialProjection,
    ProjectionDay,
    SupplierReplyExtraction,
    SupplierReplyItem,
    SupplierReplyRequest,
    SupplierReplyResponse,
    SupplyPlanRequest,
    SupplyPlanResponse,
    SupplyProposal,
    TraceStep,
    Usage,
)

AGENT = "Agent 6 · aprovizionare"

SUPPLY_SYSTEM = """Scrii, în numele stației de betoane, un email scurt și formal (3-5 propoziții) către un furnizor de materiale, în română.
Comanzi exact materialul, cantitatea, unitatea și data limită de livrare primite; menționezi că livrarea se face la stație
și ceri confirmarea scrisă a termenului. Nu inventa prețuri, condiții sau alte materiale. Nu semna cu un nume de persoană."""

REPLY_SYSTEM = """Citești răspunsul unui furnizor de materiale pentru o stație de betoane și extragi ce spune despre fiecare
comandă de aprovizionare din listă.
- confirmat: livrează cantitatea la termenul cerut (sau mai devreme);
- intarziat: livrează, dar la o altă dată, mai târziu (confirmed_date = data nouă);
- partial: livrează mai puțin decât s-a cerut (confirmed_qty = cantitatea);
- respins: nu poate livra;
- neclar: din mesaj nu reiese.
Datele relative („mâine", „joi") le calculezi față de momentul primirii. Nu inventa valori: ce nu reiese rămâne null."""

DATE = re.compile(r"\b(\d{1,2})[./](\d{1,2})(?:[./](\d{2,4}))?\b")
DELAY_CUES = re.compile(r"\b(?:intarzi|aman[aă]|abia|decal|mai tarziu|nu reusim pana|nu putem livra pana|nu putem onora termenul"
                        r"|cea mai apropiata data|urmatoarea data|livrarea se muta)")
REJECT_CUES = re.compile(r"\b(?:nu putem|nu avem|respingem|nu mai livram|nu este posibil|imposibil|anulam|renuntam)")
PARTIAL_CUES = re.compile(r"\b(?:doar|partial|numai|jumatate|o parte|restul)")
QTY = re.compile(r"(\d{1,3}(?:[ .]\d{3})+|\d+(?:[.,]\d+)?)\s*(kg|tone|t|litri|l|mc|m3|buc)\b")


def _qty_value(raw: str) -> float:
    raw = raw.strip()
    if re.fullmatch(r"\d{1,3}(?:[ .]\d{3})+", raw):
        return float(re.sub(r"[ .]", "", raw))
    return float(raw.replace(",", "."))


def _norm(s: str) -> str:
    s = unicodedata.normalize("NFKD", s.lower())
    return " ".join("".join(ch for ch in s if not unicodedata.combining(ch)).split())


def _day(text: str) -> datetime:
    return datetime.fromisoformat(text[:10])


def _fmt(d: datetime) -> str:
    return d.strftime("%Y-%m-%d")


def _ro(d: datetime) -> str:
    return d.strftime("%d.%m.%Y")


def _qty(value: float, unit: str) -> str:
    text = f"{value:,.0f}".replace(",", " ") if value >= 100 else f"{value:g}"
    return f"{text} {unit}".strip()


def project(request: SupplyPlanRequest) -> list[MaterialProjection]:
    """Proiecția stocului pe orizont, material cu material."""
    today = _day(request.today)
    projections = []
    for m in request.materials:
        demand: dict[str, float] = {}
        incoming: dict[str, float] = {}
        for d in request.demand:
            if d.material_code == m.code:
                demand[d.date] = demand.get(d.date, 0) + d.qty
        for inc in request.incoming:
            if inc.material_code == m.code:
                incoming[inc.date] = incoming.get(inc.date, 0) + inc.qty
        days = []
        stock = m.stock
        shortage = None
        covered = None
        for offset in range(max(request.horizon_days, 1)):
            date = _fmt(today + timedelta(days=offset))
            start = stock
            stock = start - demand.get(date, 0) + incoming.get(date, 0)
            days.append(ProjectionDay(date=date, stock_start=round(start, 1), demand=round(demand.get(date, 0), 1),
                                      incoming=round(incoming.get(date, 0), 1), stock_end=round(stock, 1)))
            if stock < -1e-6 and shortage is None:
                shortage = date
            if stock >= -1e-6 and shortage is None:
                covered = date
        projections.append(MaterialProjection(material_code=m.code, material_name=m.name, unit=m.unit, days=days,
                                              shortage_date=shortage, covered_until=covered))
    return projections


def _lot(qty: float, m) -> float:
    """Rotunjește la lotul minim al furnizorului (sau la sute)."""
    lot = m.min_order_qty if m.min_order_qty > 0 else 100
    return max(m.min_order_qty, math.ceil(qty / lot) * lot)


def _template_message(p: SupplyProposal, plant: str) -> tuple[str, str]:
    subject = f"Comandă {p.material_name} – livrare până la {_ro(_day(p.needed_by))}"
    body = (f"Bună ziua,\n\nVă rugăm să ne livrați {_qty(p.qty, p.unit)} {p.material_name} la stația {plant}, "
            f"cel târziu pe {_ro(_day(p.needed_by))}, înainte de începerea producției.\n\n"
            f"Motiv: {p.reason}\n\nVă rugăm să confirmați în scris termenul de livrare.\n\nStația de betoane {plant}")
    return subject, body


def plan_supply(request: SupplyPlanRequest, use_llm: bool = True) -> SupplyPlanResponse:
    started = time.perf_counter()
    usage = Usage()
    trace: list[TraceStep] = []
    today = _day(request.today)
    projections = project(request)
    proposals: list[SupplyProposal] = []
    fallback_reason = None

    for m, proj in zip(request.materials, projections):
        if not proj.days:
            continue
        min_end = min(d.stock_end for d in proj.days)
        if min_end >= m.reorder_point:
            continue
        # prima zi sub punctul de recomandă: livrarea trebuie să ajungă înainte
        trigger = next(d for d in proj.days if d.stock_end < m.reorder_point)
        needed_by = max(today, _day(trigger.date) - timedelta(days=1))
        order_by = needed_by - timedelta(days=m.lead_time_days)
        qty = _lot(m.reorder_point - min_end, m)
        affected = sorted({code for d in request.demand if d.material_code == m.code and d.date >= trigger.date for code in d.order_codes})
        covered = f"până pe {_ro(_day(proj.covered_until))}" if proj.covered_until else "nicio zi întreagă"
        reason = (f"Stocul de {m.name} ({_qty(m.stock, m.unit)}) acoperă consumul {covered}; "
                  f"din {_ro(_day(trigger.date))} ar scădea la {_qty(trigger.stock_end, m.unit)}"
                  + (f", sub pragul de {_qty(m.reorder_point, m.unit)}" if m.reorder_point > 0 else "")
                  + (f"; comenzi afectate: {', '.join(affected)}" if affected else "") + ".")
        reasons = []
        if not request.autonomy:
            reasons.append("Mod manual: comenzile către furnizori le aprobă dispecerul.")
        if m.auto_max_qty <= 0 or qty > m.auto_max_qty:
            reasons.append(f"Cantitatea ({_qty(qty, m.unit)}) depășește pragul de comandă automată ({_qty(m.auto_max_qty, m.unit)}).")
        if order_by < today:
            reasons.append(f"Termenul de livrare al furnizorului ({m.lead_time_days} zile) nu mai poate fi respectat; ar fi trebuit comandat pe {_ro(order_by)}.")
        if not m.supplier_email:
            reasons.append("Furnizorul nu are adresă de email configurată.")
        p = SupplyProposal(material_code=m.code, material_name=m.name, unit=m.unit, qty=qty, needed_by=_fmt(needed_by),
                           order_by=_fmt(max(order_by, today)), supplier_name=m.supplier_name, supplier_email=m.supplier_email,
                           reason=reason, affected_orders=affected,
                           decision=DECISION_ESCALATE if reasons else DECISION_AUTO, decision_reasons=reasons)
        subject, body = _template_message(p, request.plant_name)
        if request.draft_messages and use_llm and fallback_reason is None:
            try:
                user = json.dumps({"furnizor": m.supplier_name, "material": m.name, "cantitate": _qty(qty, m.unit),
                                   "termen_livrare": _ro(needed_by), "statie": request.plant_name, "motiv": reason},
                                  ensure_ascii=False, indent=1)
                body = llm.text(SUPPLY_SYSTEM, user, usage)
            except Exception as error:  # noqa: BLE001
                fallback_reason = str(error)
        p.message_subject, p.message_body = subject, body
        proposals.append(p)

    auto = sum(1 for p in proposals if p.decision == DECISION_AUTO)
    short = [pr for pr in projections if pr.shortage_date]
    trace.append(TraceStep(agent=AGENT, title=f"{len(proposals)} comenzi către furnizori propuse, {auto} trimise automat",
                           detail=("; ".join(f"{p.material_name}: {_qty(p.qty, p.unit)} până pe {p.needed_by} ({p.decision})" for p in proposals)
                                   or f"stocurile acoperă orizontul de {request.horizon_days} zile")
                                  + (f"; lipsă efectivă la: {', '.join(pr.material_name for pr in short)}" if short else ""),
                           llm_calls=usage.llm_calls, duration_ms=int((time.perf_counter() - started) * 1000)))
    return SupplyPlanResponse(mode="agent" if fallback_reason is None else "agent_fallback", proposals=proposals,
                              projections=projections, usage=usage, latency_ms=int((time.perf_counter() - started) * 1000),
                              trace=trace, fallback_reason=fallback_reason)


# ---------- răspunsul furnizorului ----------

def _rules_reply(request: SupplierReplyRequest) -> list[SupplierReplyItem]:
    """Reguli simple când LLM-ul nu răspunde: cuvinte-cheie și o dată în text."""
    text = _norm(request.message)
    received = _day(request.received_at)
    # toate datele din text; la întârziere luăm data cea mai târzie
    dates = []
    for m in DATE.finditer(text):
        day, month = int(m.group(1)), int(m.group(2))
        year = received.year if not m.group(3) else int(m.group(3)) % 100 + 2000
        try:
            dates.append(_fmt(datetime(year, month, day)))
        except ValueError:
            continue
    if not dates and "maine" in text:
        dates.append(_fmt(received + timedelta(days=1)))
    found_date = max(dates) if dates else None
    # căutare la început de cuvânt („amâna” nu trebuie să prindă „săptămâna”)
    delay = DELAY_CUES.search(text) is not None
    reject = REJECT_CUES.search(text) is not None
    if delay:
        outcome = "intarziat"
    elif reject:
        outcome = "respins"
    elif any(w in text for w in ("confirm", "livram", "ok", "in regula", "de acord")):
        outcome = "confirmat"
    else:
        outcome = "neclar"
    targets = request.supply_orders
    if len(targets) > 1:
        mentioned = [o for o in targets if _norm(o.material_name).split()[0] in text]
        if mentioned:
            targets = mentioned
    partial = PARTIAL_CUES.search(text) is not None
    quantities = [_qty_value(m.group(1)) for m in QTY.finditer(request.message.lower())]
    items = []
    for o in targets:
        date = found_date if outcome in ("intarziat", "confirmat") and found_date and found_date > o.needed_by else None
        smaller = [q for q in quantities if 0 < q < o.qty]
        if partial and smaller and outcome != "respins":
            outcome_o, qty = "partial", min(smaller)
        elif outcome == "confirmat" and date:
            outcome_o, qty = "intarziat", None
        else:
            outcome_o, qty = outcome, None
        items.append(SupplierReplyItem(supply_order_id=o.id, outcome=outcome_o, confirmed_date=date, confirmed_qty=qty,
                                       note=f"Reguli: {outcome_o}" + (f", data {date}" if date else "") + (f", cantitate {qty:g}" if qty else "")))
    return items


def parse_supplier_reply(request: SupplierReplyRequest, use_llm: bool = True) -> SupplierReplyResponse:
    started = time.perf_counter()
    usage = Usage()
    fallback_reason = None
    items: list[SupplierReplyItem] = []
    if use_llm:
        try:
            user = "\n\n".join([
                f"Momentul primirii: {request.received_at}",
                f"Furnizor: {request.supplier_name}",
                "Comenzi de aprovizionare deschise către acest furnizor:",
                json.dumps([o.model_dump() for o in request.supply_orders], ensure_ascii=False, indent=1),
                f"Subiect: {request.subject or ''}",
                "Mesajul furnizorului:",
                request.message,
            ])
            result = llm.parse(REPLY_SYSTEM, user, SupplierReplyExtraction, usage)
            valid = {o.id for o in request.supply_orders}
            items = [i for i in result.items if i.supply_order_id in valid]
            if not items and request.supply_orders:
                items = _rules_reply(request)
        except Exception as error:  # noqa: BLE001
            fallback_reason = str(error)
    if fallback_reason is not None or not use_llm:
        items = _rules_reply(request)
    trace = [TraceStep(agent=AGENT, title=f"Răspunsul furnizorului citit: {', '.join(i.outcome for i in items) or 'nimic'}",
                       detail="; ".join(f"{i.supply_order_id[:8]}: {i.outcome} {i.confirmed_date or ''}".strip() for i in items),
                       llm_calls=usage.llm_calls, duration_ms=int((time.perf_counter() - started) * 1000))]
    return SupplierReplyResponse(mode="agent" if fallback_reason is None and use_llm else "rules_fallback", items=items,
                                 usage=usage, latency_ms=int((time.perf_counter() - started) * 1000), trace=trace,
                                 fallback_reason=fallback_reason)
