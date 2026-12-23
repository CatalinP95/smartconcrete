"""Agentul 7: evenimente externe (vreme, trafic, stație) peste planul de livrări; propune, nu aplică."""
from __future__ import annotations

import json
import time
from datetime import datetime, timedelta

import llm
import planning
from schemas import EventAssessRequest, EventAssessResponse, EventImpact, Slot, TraceStep, Usage

AGENT = "Agent 7 · risc"

NOTICE_SYSTEM = """Scrii, în numele dispeceratului unei stații de betoane, o înștiințare scurtă (3-5 propoziții) către clienții
ale căror livrări pot fi afectate de un eveniment extern, în română. Spui ce s-a întâmplat, în ce interval, și ce propune
stația (menținerea programării, mutarea la un alt interval sau o verificare telefonică). Nu inventa detalii și nu promite
nimic ce nu apare în datele primite. Nu semna cu un nume de persoană."""


def _dt(text: str) -> datetime:
    return datetime.fromisoformat(text.replace("Z", "")).replace(tzinfo=None)


def _job_window(order, cap) -> tuple[datetime, datetime]:
    start = datetime.strptime(f"{order.date} {order.time or planning.DEFAULT_TIME}", "%Y-%m-%d %H:%M")
    hours = max(order.volume / max(cap.pour_rate_m3_per_hour, 1), 0.5)
    return start, start + timedelta(hours=hours)


def _after(event_end: datetime) -> datetime:
    # o marjă de siguranță după eveniment
    return event_end + timedelta(minutes=30)


def assess_event(request: EventAssessRequest, use_llm: bool = True) -> EventAssessResponse:
    started = time.perf_counter()
    usage = Usage()
    ev = request.event
    ev_start, ev_end = _dt(ev.starts_at), _dt(ev.ends_at)
    cap = request.capacity
    impacts: list[EventImpact] = []
    for order in request.orders:
        if ev.kind == "statie" and ev.station and order.station and order.station != ev.station:
            continue
        job_start, job_end = _job_window(order, cap)
        if not (job_start < ev_end and job_end > ev_start):
            continue
        schedule = planning.Schedule(request.orders, cap, exclude_code=order.order_code)
        slot: Slot | None = None
        if ev.kind == "statie":
            # întâi cealaltă stație la aceeași oră, apoi după repornire
            for st in schedule.stations():
                if st and st != (order.station or st):
                    if schedule.check(order.date, order.time, st, order.volume, order.pump).ok:
                        slot = Slot(date=order.date, time=order.time or planning.DEFAULT_TIME, station=st, note=f"la stația {st}")
                        break
            if slot is None:
                alts = schedule.alternatives(order.date, order.time, order.station, order.volume, order.pump, not_before=_after(ev_end))
                slot = alts[0] if alts else None
            risk = f"stația {ev.station or order.station} este oprită în intervalul turnării"
            recommendation = "muta"
        elif ev.kind == "vreme":
            alts = schedule.alternatives(order.date, order.time, order.station, order.volume, order.pump, not_before=_after(ev_end))
            slot = alts[0] if alts else None
            risk = f"turnare pe {ev.title.lower()}" + (", cu pompă" if order.pump else "")
            recommendation = "muta" if ev.severity == "ridicat" else "notifica" if ev.severity == "mediu" else "verifica"
        elif ev.kind == "trafic":
            risk = f"traseul spre șantier afectat: {ev.title.lower()}"
            recommendation = "verifica"
        else:
            risk = ev.title
            recommendation = "notifica"
        reason = (f"Livrarea {order.order_code} ({order.client}) programată {order.date} {order.time or ''} se suprapune cu "
                  f"„{ev.title}” ({ev_start:%d.%m %H:%M}–{ev_end:%d.%m %H:%M}).").replace("  ", " ")
        if slot:
            reason += f" Interval alternativ liber: {slot.date} {slot.time}" + (f" {slot.note}" if slot.note else "") + "."
        elif recommendation == "muta":
            reason += " Planificatorul nu a găsit un interval liber în zilele următoare."
        impacts.append(EventImpact(order_code=order.order_code, client=order.client, date=order.date, time=order.time,
                                   risk=risk, recommendation=recommendation, suggested_slot=slot, reason=reason))

    notice = None
    fallback_reason = None
    if impacts and request.draft_notice:
        template = (f"Bună ziua,\n\nVă informăm că {ev.title.lower()} ({ev_start:%d.%m.%Y %H:%M}–{ev_end:%H:%M}) poate afecta "
                    f"livrarea de beton programată. Dispeceratul vă va contacta pentru a confirma menținerea programării sau "
                    f"mutarea ei într-un interval apropiat. Vă mulțumim pentru înțelegere.\n\nDispeceratul stației de betoane")
        if use_llm:
            try:
                user = json.dumps({"eveniment": ev.model_dump(), "livrari_afectate": [i.model_dump() for i in impacts]},
                                  ensure_ascii=False, indent=1, default=str)
                notice = llm.text(NOTICE_SYSTEM, user, usage)
            except Exception as error:  # noqa: BLE001
                fallback_reason = str(error)
                notice = template
        else:
            notice = template
    counts = {}
    for i in impacts:
        counts[i.recommendation] = counts.get(i.recommendation, 0) + 1
    trace = [TraceStep(agent=AGENT, title=f"{len(impacts)} livrări afectate de „{ev.title}”",
                       detail=("; ".join(f"{i.order_code}: {i.recommendation}" + (f" → {i.suggested_slot.date} {i.suggested_slot.time}" if i.suggested_slot else "")
                                         for i in impacts) or "nicio comandă în fereastra evenimentului"),
                       llm_calls=usage.llm_calls, duration_ms=int((time.perf_counter() - started) * 1000))]
    return EventAssessResponse(mode="agent" if fallback_reason is None and use_llm else "rules_fallback", impacts=impacts,
                               client_notice_draft=notice, usage=usage, latency_ms=int((time.perf_counter() - started) * 1000),
                               trace=trace, fallback_reason=fallback_reason)
