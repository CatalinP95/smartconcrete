"""Nivelul 2: capacitate, negociere, aprovizionare, evenimente."""
import sys
from pathlib import Path

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import agents  # noqa: E402
import events  # noqa: E402
import llm  # noqa: E402
import planning  # noqa: E402
import supply  # noqa: E402
from schemas import (  # noqa: E402
    DECISION_AUTO,
    DECISION_ESCALATE,
    DECISION_NEGOTIATE,
    STATE_NEGOTIATING,
    ActiveConstraint,
    AnalyzeRequest,
    CapacityModel,
    EventAssessRequest,
    ExternalEvent,
    Extraction,
    ExtractedConstraint,
    LookaheadRequest,
    MaterialDemand,
    MaterialState,
    OrderRef,
    Review,
    Sender,
    Slot,
    StationCapacity,
    SupplierReplyRequest,
    SupplyOrderRef,
    SupplyPlanRequest,
)

CAP = CapacityModel(stations=[StationCapacity(code="Bc", hourly_capacity_m3=40), StationCapacity(code="ML", hourly_capacity_m3=40)],
                    truck_count=12, truck_capacity_m3=8, truck_cycle_minutes=60, pump_count=2, pour_rate_m3_per_hour=20)

ORDERS = [
    OrderRef(order_code="A", client="Alfa", date="2026-12-26", time="09:00", volume=36, station="Bc", pump=True),
    OrderRef(order_code="C", client="Gama", date="2026-12-26", time="09:00", volume=60, station="Bc", pump=True),
    OrderRef(order_code="D", client="Delta", date="2026-12-25", time="08:30", volume=30, station="Bc"),
]
DELTA = Sender(email="office@delta.ro", name="Delta", client="Delta", client_order_codes=["D"])


def fake_llm(monkeypatch, extracted, review=None, reply="Am notat."):
    def parse(system, user, schema, usage, model=None):
        usage.llm_calls += 1
        return Extraction(constraints=extracted) if schema is Extraction else review

    def text(system, user, usage):
        usage.llm_calls += 1
        return reply

    monkeypatch.setattr(llm, "parse", parse)
    monkeypatch.setattr(llm, "text", text)


def request(message, active=None, sender=DELTA, autonomy=True, channel="email"):
    return AnalyzeRequest(message=message, received_at="2026-12-22T10:00", orders=ORDERS, active_constraints=active or [],
                          sender=sender, autonomy=autonomy, channel=channel, capacity=CAP, draft_reply=True)


# ---------- planificatorul ----------

def test_slot_with_two_pours_is_full_and_third_is_rejected():
    schedule = planning.Schedule(ORDERS, CAP, exclude_code="D")
    ok = schedule.check("2026-12-25", "08:30", "Bc", 30, False)
    assert ok.ok and ok.load_m3 == 20
    over = schedule.check("2026-12-26", "09:00", "Bc", 30, False)
    assert not over.ok
    assert "60 mc/h" in over.detail and "40 mc/h" in over.detail


def test_pumps_are_a_separate_resource():
    schedule = planning.Schedule(ORDERS, CAP, exclude_code="D")
    # la 09:00 sunt deja 2 pompe ocupate: o a treia comandă cu pompă nu încape nici la cealaltă stație
    assert not schedule.check("2026-12-26", "09:00", "ML", 10, True).ok
    assert schedule.check("2026-12-26", "09:00", "ML", 10, False).ok


def test_alternatives_come_after_the_requested_slot_and_fit():
    schedule = planning.Schedule(ORDERS, CAP, exclude_code="D")
    alts = schedule.alternatives("2026-12-26", "09:00", "Bc", 30, False)
    assert len(alts) == CAP.max_alternatives
    assert alts[0].date == "2026-12-26" and alts[0].time > "09:00"
    for s in alts:
        assert schedule.check(s.date, s.time, s.station, 30, False).ok


def test_lookahead_marks_conflicts():
    heavy = ORDERS + [OrderRef(order_code="X", client="Omega", date="2026-12-26", time="09:00", volume=40, station="Bc")]
    plan = planning.lookahead(LookaheadRequest(from_date="2026-12-25", days=2, orders=heavy, capacity=CAP))
    assert [d.date for d in plan.days] == ["2026-12-25", "2026-12-26"]
    day = plan.days[1]
    assert day.orders == 3 and day.conflicts > 0 and day.max_load_pct > 100
    bc = next(s for s in day.stations if s.station == "Bc")
    nine = next(s for s in bc.slots if s.time == "09:00")
    assert nine.status == "depasit" and set(nine.orders) == {"A", "C", "X"}


# ---------- negocierea (agenții 3, 4, 5) ----------

def test_request_for_full_slot_is_negotiated_with_alternatives(monkeypatch):
    fake_llm(monkeypatch, [ExtractedConstraint(type="amanare", order_code="D", new_date="2026-12-26", new_time="09:00",
                                               new_volume=None, description="mutare", evidence="mutați D pe 26.12 la 9")])
    result = agents.analyze_multi_agent(request("mutați D pe 26.12 la 9"))
    p = result.proposals[0]
    assert p.decision == DECISION_NEGOTIATE
    assert p.capacity is not None and not p.capacity.ok
    assert len(p.alternatives) == 3
    assert "capacitatea" in p.decision_reasons[0]
    assert any("negociere" in t.title for t in result.trace if t.agent.startswith("Agent 4"))


def test_full_slot_from_manual_channel_or_with_other_reasons_is_escalated(monkeypatch):
    extracted = [ExtractedConstraint(type="amanare", order_code="D", new_date="2026-12-26", new_time="09:00",
                                     new_volume=None, description="mutare", evidence="mutați D pe 26.12 la 9")]
    fake_llm(monkeypatch, extracted)
    manual = agents.analyze_multi_agent(request("mutați D pe 26.12 la 9", sender=None, autonomy=False, channel="manual"))
    assert manual.proposals[0].decision == DECISION_ESCALATE
    assert manual.proposals[0].alternatives  # dispecerul vede totuși alternativele
    fake_llm(monkeypatch, extracted)
    stranger = agents.analyze_multi_agent(request("mutați D pe 26.12 la 9", sender=Sender(email="x@y.ro", name="X")))
    assert stranger.proposals[0].decision == DECISION_ESCALATE
    assert any("capacitatea" in r for r in stranger.proposals[0].decision_reasons)


def test_fitting_slot_is_still_auto(monkeypatch):
    fake_llm(monkeypatch, [ExtractedConstraint(type="amanare", order_code="D", new_date="2026-12-26", new_time="13:00",
                                               new_volume=None, description="mutare", evidence="mutați D pe 26.12 la 13")])
    result = agents.analyze_multi_agent(request("mutați D pe 26.12 la 13"))
    assert result.proposals[0].decision == DECISION_AUTO
    assert result.proposals[0].capacity.ok


NEGOTIATION = ActiveConstraint(id="neg-1", order_code="D", type="amanare", description="în negociere", state=STATE_NEGOTIATING,
                               new_date="2026-12-26", new_time="09:00",
                               alternatives=[Slot(date="2026-12-26", time="11:00", station="Bc"),
                                             Slot(date="2026-12-26", time="13:00", station="Bc")])


def test_client_accepting_an_alternative_closes_the_negotiation_and_is_auto(monkeypatch):
    # Agentul 1 extrage amânarea la alternativa acceptată; Agentul 2 o leagă de negociere
    fake_llm(monkeypatch,
             [ExtractedConstraint(type="amanare", order_code="D", new_date="2026-12-26", new_time="11:00", new_volume=None,
                                  description="acceptă 11:00", evidence="ok la 11")],
             review=Review(decisions=[]))
    result = agents.analyze_multi_agent(request("ok la 11", active=[NEGOTIATION]))
    p = result.proposals[0]
    assert p.type == "amanare" and p.new_time == "11:00" and p.resolves_constraint_id == "neg-1"
    assert p.decision == DECISION_AUTO
    assert p.capacity.ok


def test_bare_confirmation_picks_the_alternative_mentioned_in_the_message(monkeypatch):
    fake_llm(monkeypatch,
             [ExtractedConstraint(type="confirmare", order_code="D", new_date=None, new_time=None, new_volume=None,
                                  description="confirmă", evidence="rămâne 13:00")],
             review=Review(decisions=[]))
    result = agents.analyze_multi_agent(request("rămâne 13:00, mulțumim", active=[NEGOTIATION]))
    p = result.proposals[0]
    assert p.type == "amanare" and (p.new_date, p.new_time) == ("2026-12-26", "13:00")
    assert p.resolves_constraint_id == "neg-1" and p.decision == DECISION_AUTO


def test_ambiguous_acceptance_is_escalated(monkeypatch):
    fake_llm(monkeypatch,
             [ExtractedConstraint(type="confirmare", order_code="D", new_date=None, new_time=None, new_volume=None,
                                  description="confirmă", evidence="ok")],
             review=Review(decisions=[]))
    result = agents.analyze_multi_agent(request("ok, mersi", active=[NEGOTIATION]))
    p = result.proposals[0]
    assert p.type == "confirmare" and p.decision == DECISION_ESCALATE
    assert any("alternativele" in w for w in p.warnings)


def test_negotiation_context_is_visible_to_agent_1():
    text = agents._context(request("ok la 11", active=[NEGOTIATION]), with_active=False)
    assert "Negocieri în curs" in text and "2026-12-26 11:00" in text


def test_reply_prompt_lists_alternatives_for_negotiated_changes(monkeypatch):
    seen = {}

    def text(system, user, usage):
        seen["user"] = user
        usage.llm_calls += 1
        return "Nu putem la 9; putem la 11 sau 13."

    fake_llm(monkeypatch, [ExtractedConstraint(type="amanare", order_code="D", new_date="2026-12-26", new_time="09:00",
                                               new_volume=None, description="mutare", evidence="mutați D pe 26.12 la 9")])
    monkeypatch.setattr(llm, "text", text)
    agents.analyze_multi_agent(request("mutați D pe 26.12 la 9"))
    assert "de negociat" in seen["user"] and "2026-12-26 11:00" in seen["user"]


# ---------- aprovizionarea (agentul 6) ----------

MATERIALS = [
    MaterialState(code="ING-002", name="Nisip Silicat N45", unit="kg", stock=20000, reorder_point=5000, min_order_qty=5000,
                  auto_max_qty=30000, lead_time_days=2, supplier_name="Agregate SRL", supplier_email="comenzi@agregate.ro"),
    MaterialState(code="ING-001", name="Ciment X100", unit="kg", stock=100000, reorder_point=10000, min_order_qty=10000,
                  auto_max_qty=20000, lead_time_days=3, supplier_name="Ciment SA", supplier_email="vanzari@ciment.ro"),
]
DEMAND = [
    MaterialDemand(date="2026-12-25", material_code="ING-002", qty=7800, order_codes=["D"]),
    MaterialDemand(date="2026-12-26", material_code="ING-002", qty=24960, order_codes=["A", "C"]),
    MaterialDemand(date="2026-12-26", material_code="ING-001", qty=3000, order_codes=["A"]),
]


def test_supply_projection_finds_the_shortage_day_and_orders_in_time(monkeypatch):
    monkeypatch.setattr(llm, "text", lambda s, u, usage: "Vă rugăm să livrați.")
    result = supply.plan_supply(SupplyPlanRequest(today="2026-12-22", horizon_days=7, materials=MATERIALS, demand=DEMAND))
    nisip = next(p for p in result.projections if p.material_code == "ING-002")
    assert nisip.shortage_date == "2026-12-26" and nisip.covered_until == "2026-12-25"
    assert len(result.proposals) == 1
    p = result.proposals[0]
    assert p.material_code == "ING-002" and p.qty >= 24960 - 20000 + 7800 and p.qty % 5000 == 0
    assert p.needed_by == "2026-12-25" and p.order_by == "2026-12-23"
    assert p.decision == DECISION_AUTO and p.affected_orders == ["A", "C"]
    assert p.message_body == "Vă rugăm să livrați." and result.mode == "agent"


def test_large_or_late_supply_orders_are_escalated_and_llm_failure_uses_template():
    def boom(system, user, usage):
        raise RuntimeError("LLM oprit")

    saved = llm.text
    llm.text = boom
    try:
        late = [MaterialState(code="ING-001", name="Ciment X100", unit="kg", stock=1000, reorder_point=500, min_order_qty=1000,
                              auto_max_qty=500, lead_time_days=5, supplier_name="Ciment SA", supplier_email="v@c.ro")]
        demand = [MaterialDemand(date="2026-12-23", material_code="ING-001", qty=3000, order_codes=["A"])]
        result = supply.plan_supply(SupplyPlanRequest(today="2026-12-22", horizon_days=5, materials=late, demand=demand))
    finally:
        llm.text = saved
    p = result.proposals[0]
    assert p.decision == DECISION_ESCALATE
    assert any("pragul" in r for r in p.decision_reasons) and any("Termenul" in r for r in p.decision_reasons)
    assert result.mode == "agent_fallback" and "livrați" in p.message_body


def test_incoming_supply_removes_the_shortage(monkeypatch):
    from schemas import IncomingSupply
    monkeypatch.setattr(llm, "text", lambda s, u, usage: "ok")
    # 20 000 − 7 800 + 20 000 − 24 960 = 7 240 kg la finalul zilei de 26.12, peste pragul de 5 000
    incoming = [IncomingSupply(material_code="ING-002", qty=20000, date="2026-12-25", state="Trimisa")]
    result = supply.plan_supply(SupplyPlanRequest(today="2026-12-22", horizon_days=7, materials=MATERIALS, demand=DEMAND, incoming=incoming))
    assert result.proposals == []


@pytest.mark.parametrize("message,outcome,date", [
    ("Bună ziua, confirmăm livrarea pentru 25.12, mulțumim.", "confirmat", None),
    ("Din păcate nu putem livra săptămâna aceasta.", "respins", None),
    ("Putem livra abia pe 27.12.2026.", "intarziat", "2026-12-27"),
    ("Confirmăm, dar livrăm pe 27.12.", "intarziat", "2026-12-27"),
])
def test_supplier_reply_rules(message, outcome, date):
    req = SupplierReplyRequest(message=message, received_at="2026-12-23T09:00", supplier_name="Agregate SRL",
                               supply_orders=[SupplyOrderRef(id="so-1", material_name="Nisip Silicat N45", qty=15000, unit="kg",
                                                             needed_by="2026-12-25", state="Trimisa")])
    result = supply.parse_supplier_reply(req, use_llm=False)
    assert result.items[0].outcome == outcome and result.items[0].confirmed_date == date and result.mode == "rules_fallback"


# ---------- evenimentele externe (agentul 7) ----------

def test_rain_event_affects_overlapping_orders_and_suggests_slots_after_it(monkeypatch):
    monkeypatch.setattr(llm, "text", lambda s, u, usage: "Vă anunțăm că plouă.")
    event = ExternalEvent(kind="vreme", title="Ploaie torențială", starts_at="2026-12-26T06:00", ends_at="2026-12-26T12:00", severity="ridicat")
    result = events.assess_event(EventAssessRequest(event=event, received_at="2026-12-25T18:00", orders=ORDERS, capacity=CAP))
    assert sorted(i.order_code for i in result.impacts) == ["A", "C"]
    for i in result.impacts:
        assert i.recommendation == "muta" and i.suggested_slot is not None
        assert (i.suggested_slot.date, i.suggested_slot.time) >= ("2026-12-26", "12:30")
    assert result.client_notice_draft == "Vă anunțăm că plouă." and result.mode == "agent"


def test_station_outage_moves_orders_to_the_other_station_and_template_without_llm():
    def boom(system, user, usage):
        raise RuntimeError("LLM oprit")

    saved = llm.text
    llm.text = boom
    try:
        event = ExternalEvent(kind="statie", title="Pană la stația Berceni", starts_at="2026-12-25T06:00", ends_at="2026-12-25T14:00", station="Bc")
        result = events.assess_event(EventAssessRequest(event=event, received_at="2026-12-24T18:00", orders=ORDERS, capacity=CAP))
    finally:
        llm.text = saved
    assert [i.order_code for i in result.impacts] == ["D"]
    assert result.impacts[0].suggested_slot.station == "ML" and result.impacts[0].suggested_slot.time == "08:30"
    assert result.mode == "rules_fallback" and "Dispeceratul" in result.client_notice_draft


def test_event_outside_any_pour_has_no_impact():
    event = ExternalEvent(kind="trafic", title="Drum închis", starts_at="2026-12-27T06:00", ends_at="2026-12-27T12:00")
    result = events.assess_event(EventAssessRequest(event=event, received_at="2026-12-26T18:00", orders=ORDERS, capacity=CAP, draft_notice=False))
    assert result.impacts == [] and result.client_notice_draft is None


def test_extract_node_detects_acceptance_when_llm_says_irrelevant(monkeypatch):
    """Un „ok, rămâne 11:00” pe o comandă în negociere nu se pierde chiar dacă modelul îl clasifică irelevant."""
    import agents
    from schemas import Extraction, ExtractedConstraint, Usage

    def fake_parse(system, user, model, usage):
        return Extraction(constraints=[ExtractedConstraint(type="irelevant", order_code=None, new_date=None, new_time=None,
                                                           new_volume=None, description="nimic", evidence="ok")])

    monkeypatch.setattr(agents.llm, "parse", fake_parse)
    neg = ActiveConstraint(id="neg-1", order_code="DEMO-D1", type="amanare", description="mutare cerută", state=STATE_NEGOTIATING,
                           new_date="2026-12-26", new_time="09:00",
                           alternatives=[Slot(date="2026-12-26", time="11:00", station="Bc"), Slot(date="2026-12-26", time="12:00", station="Bc")])
    request = AnalyzeRequest(message="Pentru DEMO-D1: ok, rămâne 11:00 pe 26.12.", received_at="2026-12-22T09:00",
                             orders=[OrderRef(order_code="DEMO-D1", client="Alfa Residence", date="2026-12-25", time="08:30", volume=30,
                                              product="RT-200", address="", station="Bc")],
                             active_constraints=[neg], channel="email",
                             sender=Sender(email="office@alfa-residence.ro", name="Alfa Residence", client="Alfa Residence", client_order_codes=["DEMO-D1"]))
    state = agents.extract_node({"request": request, "usage": Usage(), "trace": []})
    assert [c.type for c in state["extracted"]] == ["confirmare"]
    assert state["extracted"][0].order_code == "DEMO-D1"
    proposals = agents.ground(request, state["extracted"], {})
    assert proposals[0].type == "amanare"
    assert (proposals[0].new_date, proposals[0].new_time) == ("2026-12-26", "11:00")
    assert proposals[0].resolves_constraint_id == "neg-1"


def test_rules_reply_reads_delay_with_two_dates_as_delay_not_refusal():
    """Textul „nu putem livra … până pe X; cea mai apropiată dată Y” e întârziere, nu refuz, cu data Y."""
    req = SupplierReplyRequest(
        message="Bună ziua,\n\nDin păcate nu putem livra Pietris Bazaltic BZ-32 până pe 25.12.2026; cea mai apropiată dată "
                "de livrare este 27.12.2026. Vă rugăm să ne spuneți dacă rămâne valabilă comanda.\n\nReferință comandă: abc",
        received_at="2026-12-22T11:40", supplier_name="Furnizor Pietris",
        supply_orders=[SupplyOrderRef(id="abc", material_name="Pietris Bazaltic BZ-32", qty=28500, unit="kg",
                                      needed_by="2026-12-25", state="Trimisa")])
    items = supply._rules_reply(req)
    assert len(items) == 1
    assert items[0].outcome == "intarziat"
    assert items[0].confirmed_date == "2026-12-27"

    refusal = SupplierReplyRequest(message="Nu avem materialul în stoc și nu putem onora comanda. Ne pare rău.",
                                   received_at="2026-12-22T11:40", supplier_name="Furnizor Pietris",
                                   supply_orders=req.supply_orders)
    assert supply._rules_reply(refusal)[0].outcome == "respins"


@pytest.mark.parametrize("message,qty", [
    ("Bună ziua,\n\nPutem livra pe 25.12.2026 doar 14250 kg; restul în următorul transport.", 14250),
    ("Livrăm pe 25.12 numai 14 250 kg, diferența săptămâna viitoare.", 14250),
])
def test_rules_reply_reads_partial_delivery_with_quantity(message, qty):
    req = SupplierReplyRequest(message=message, received_at="2026-12-22T11:40", supplier_name="Furnizor Pietris",
                               supply_orders=[SupplyOrderRef(id="abc", material_name="Pietris Bazaltic BZ-32", qty=28500, unit="kg",
                                                             needed_by="2026-12-25", state="Trimisa")])
    item = supply._rules_reply(req)[0]
    assert item.outcome == "partial" and item.confirmed_qty == qty and item.confirmed_date is None
