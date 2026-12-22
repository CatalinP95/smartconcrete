"""Teste fără API: LLM-ul e înlocuit cu răspunsuri fixe, ca să verificăm graful, verificările deterministe,
politica de autonomie și fallback-ul pe reguli."""
import sys
from pathlib import Path

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import agents  # noqa: E402
import llm  # noqa: E402
import service  # noqa: E402
from baselines import analyze_regex  # noqa: E402
from schemas import (  # noqa: E402
    DECISION_AUTO,
    DECISION_ESCALATE,
    AnalyzeRequest,
    Extraction,
    ExtractedConstraint,
    ResolutionDecision,
    Review,
    Sender,
)

ORDERS = [
    {"order_code": "C1", "client": "Alfa", "date": "2026-11-27", "time": "10:30", "volume": 36},
    {"order_code": "C2", "client": "Beta", "date": "2026-11-30", "time": "09:00", "volume": 60},
]
ALFA = Sender(email="office@alfa.ro", name="Alfa", client="Alfa", client_order_codes=["C1"])


def request(message: str, active=None, sender=None, autonomy=False, draft_reply=False) -> AnalyzeRequest:
    return AnalyzeRequest(message=message, received_at="2026-11-26T09:00", orders=ORDERS,
                          active_constraints=active or [], draft_reply=draft_reply,
                          sender=sender, autonomy=autonomy, channel="email" if sender else "manual")


def constraint(**kw) -> ExtractedConstraint:
    base = dict(type="amanare", order_code="C1", new_date=None, new_time=None, new_volume=None,
                description="", evidence="")
    return ExtractedConstraint(**{**base, **kw})


def fake_llm(monkeypatch, extracted, review=None, reply="Am notat."):
    calls = []

    def parse(system, user, schema, usage, model=None):
        calls.append(schema.__name__)
        usage.llm_calls += 1
        return Extraction(constraints=extracted) if schema is Extraction else review

    def text(system, user, usage):
        calls.append(("text", user))
        usage.llm_calls += 1
        return reply

    monkeypatch.setattr(llm, "parse", parse)
    monkeypatch.setattr(llm, "text", text)
    return calls


# ---------- graful și verificările (ca înainte) ----------

def test_postpone_gets_lrm_and_no_warnings(monkeypatch):
    fake_llm(monkeypatch, [constraint(new_date="2026-11-30", new_time="09:00", evidence="mutam pe luni")])
    r = agents.analyze_multi_agent(request("Mutăm pe luni la 9."))
    (p,) = r.proposals
    assert p.order_found and p.new_date == "2026-11-30"
    assert p.last_responsible_moment == "2026-11-29T09:00"
    assert p.warnings == []


def test_irrelevant_message_stops_after_agent_1(monkeypatch):
    calls = fake_llm(monkeypatch, [constraint(type="irelevant", order_code=None)])
    r = agents.analyze_multi_agent(request("Trimiteți factura."))
    assert r.proposals == [] and calls == ["Extraction"]
    assert [t.agent for t in r.trace] == ["Agent 1 · limbaj natural"]


def test_unknown_order_and_invented_evidence_are_flagged(monkeypatch):
    fake_llm(monkeypatch, [constraint(type="anulare", order_code="C9", evidence="anulati tot")])
    (p,) = agents.analyze_multi_agent(request("Renunțăm la comandă.")).proposals
    assert not p.order_found
    assert any("nu există" in w for w in p.warnings)
    assert any("nu apare exact" in w for w in p.warnings)


def test_past_lrm_is_urgent(monkeypatch):
    # Livrarea de mâine la 08:00 -> momentul limită (24 h) a trecut deja la 09:00 azi.
    fake_llm(monkeypatch, [constraint(new_date="2026-11-27", new_time="08:00", evidence="maine la 8")])
    (p,) = agents.analyze_multi_agent(request("Venim mâine la 8.")).proposals
    assert any("Momentul limită a trecut" in w for w in p.warnings)


def test_review_agent_called_only_with_active_constraints(monkeypatch):
    active = [{"id": "K1", "order_code": "C2", "type": "restrictie", "description": "Armătura nu e recepționată"}]
    review = Review(decisions=[ResolutionDecision(index=0, resolves_constraint_id="K1", reason="recepție făcută")])
    calls = fake_llm(monkeypatch, [constraint(type="confirmare", order_code="C2", evidence="armatura e receptionata")], review)
    (p,) = agents.analyze_multi_agent(request("Armătura e recepționată.", active)).proposals
    assert calls == ["Extraction", "Review"]
    assert p.resolves_constraint_id == "K1"


def test_review_cannot_resolve_unknown_constraint(monkeypatch):
    active = [{"id": "K1", "order_code": "C2", "type": "restrictie", "description": "x"}]
    review = Review(decisions=[ResolutionDecision(index=0, resolves_constraint_id="K999", reason="inventat")])
    fake_llm(monkeypatch, [constraint(type="confirmare", order_code="C2")], review)
    (p,) = agents.analyze_multi_agent(request("ok", active)).proposals
    assert p.resolves_constraint_id is None


# ---------- Agent 4: politica de autonomie ----------

def test_clean_postpone_from_known_sender_is_auto(monkeypatch):
    fake_llm(monkeypatch, [constraint(new_date="2026-11-30", new_time="09:00", evidence="mutam pe luni la 9")])
    r = agents.analyze_multi_agent(request("Mutăm pe luni la 9.", sender=ALFA, autonomy=True))
    (p,) = r.proposals
    assert p.decision == DECISION_AUTO and p.decision_reasons == []
    assert [t.agent.split(" ·")[0] for t in r.trace] == ["Agent 1", "Agent 2", "Agent 3", "Agent 4", "Agent 5"]


def test_manual_mode_never_auto(monkeypatch):
    fake_llm(monkeypatch, [constraint(new_date="2026-11-30", evidence="mutam pe luni")])
    (p,) = agents.analyze_multi_agent(request("Mutăm pe luni.", sender=ALFA, autonomy=False)).proposals
    assert p.decision == DECISION_ESCALATE
    assert any("Mod manual" in r for r in p.decision_reasons)


def test_unknown_sender_is_escalated(monkeypatch):
    fake_llm(monkeypatch, [constraint(new_date="2026-11-30", evidence="mutam pe luni")])
    unknown = Sender(email="ion@gmail.com", name="Ion", client=None)
    (p,) = agents.analyze_multi_agent(request("Mutăm pe luni.", sender=unknown, autonomy=True)).proposals
    assert p.decision == DECISION_ESCALATE
    assert any("Expeditorul nu a fost identificat" in r for r in p.decision_reasons)


def test_sender_of_other_client_is_escalated(monkeypatch):
    fake_llm(monkeypatch, [constraint(order_code="C2", new_date="2026-12-01", evidence="mutam pe marti")])
    (p,) = agents.analyze_multi_agent(request("Mutăm C2 pe marți.", sender=ALFA, autonomy=True)).proposals
    assert p.decision == DECISION_ESCALATE
    assert any("nu este clientul comenzii" in r for r in p.decision_reasons)


def test_cancel_and_warnings_always_escalate(monkeypatch):
    fake_llm(monkeypatch, [
        constraint(type="anulare", evidence="anulam"),
        constraint(new_date="2026-11-30", evidence="text inventat"),
    ])
    a, b = agents.analyze_multi_agent(request("Anulăm C1.", sender=ALFA, autonomy=True)).proposals
    assert a.decision == DECISION_ESCALATE and any("Anulările" in r for r in a.decision_reasons)
    assert b.decision == DECISION_ESCALATE and any("avertismente" in r for r in b.decision_reasons)


def test_big_volume_change_is_escalated_small_is_auto(monkeypatch):
    fake_llm(monkeypatch, [
        constraint(type="modificare_volum", new_volume=40, evidence="40 mc"),
        constraint(type="modificare_volum", new_volume=80, evidence="80 mc"),
    ])
    small, big = agents.analyze_multi_agent(request("40 mc sau 80 mc", sender=ALFA, autonomy=True)).proposals
    assert small.decision == DECISION_AUTO
    assert big.decision == DECISION_ESCALATE and any("pragul" in r for r in big.decision_reasons)


def test_confirmation_without_resolution_is_escalated(monkeypatch):
    fake_llm(monkeypatch, [constraint(type="confirmare", evidence="confirmam")])
    (p,) = agents.analyze_multi_agent(request("Confirmăm.", sender=ALFA, autonomy=True)).proposals
    assert p.decision == DECISION_ESCALATE


# ---------- Agent 5: comunicare ----------

def test_reply_tells_client_what_is_confirmed_and_what_is_pending(monkeypatch):
    calls = fake_llm(monkeypatch, [
        constraint(new_date="2026-11-30", new_time="09:00", evidence="mutam pe luni la 9"),
        constraint(type="anulare", order_code="C1", evidence="anulam restul"),
    ], reply="Am confirmat mutarea; anularea o verifică dispecerul.")
    r = agents.analyze_multi_agent(request("Mutăm pe luni la 9 și anulăm restul.", sender=ALFA, autonomy=True, draft_reply=True))
    prompt = next(c[1] for c in calls if isinstance(c, tuple))
    assert '"stare": "confirmată"' in prompt and '"stare": "în așteptare"' in prompt
    assert r.reply_draft.startswith("Am confirmat")
    assert r.trace[-1].agent == "Agent 5 · comunicare"


# ---------- reguli și fallback ----------

def test_regex_never_applies_automatically():
    r = analyze_regex(request("Va rog mutati C1 maine la ora 9.", sender=ALFA, autonomy=True))
    (p,) = r.proposals
    assert p.type == "amanare" and p.order_code == "C1" and p.new_date == "2026-11-27" and p.new_time == "09:00"
    assert p.decision == DECISION_ESCALATE and "reguli" in p.decision_reasons[0]
    assert r.trace[0].agent == "Reguli + regex"


def test_service_falls_back_to_rules_when_llm_is_down(monkeypatch):
    def parse(*args, **kwargs):
        raise llm.MissingApiKey("fără cheie")

    monkeypatch.setattr(llm, "parse", parse)
    r = service.run(request("Anulam C1.", sender=ALFA, autonomy=True), "multi_agent", fallback=True)
    assert r.mode == "regex_fallback" and "fără cheie" in r.fallback_reason
    assert r.proposals[0].type == "anulare" and r.proposals[0].decision == DECISION_ESCALATE
    assert r.trace[0].title.startswith("LLM indisponibil")


def test_service_without_fallback_raises(monkeypatch):
    def parse(*args, **kwargs):
        raise llm.MissingApiKey("fără cheie")

    monkeypatch.setattr(llm, "parse", parse)
    with pytest.raises(Exception) as info:
        service.run(request("Anulam C1."), "multi_agent", fallback=False)
    assert getattr(info.value, "status_code", None) == 503


def test_regex_reply_only_for_non_manual_channels():
    from baselines import analyze_regex
    from schemas import AnalyzeRequest, OrderRef, Sender
    order = OrderRef(order_code="DEMO-B", client="Gama Instal", date="2026-12-27", time="07:00", volume=42.0,
                     product="C25/30", address="Bd. Industriilor 45")
    sender = Sender(email="office@gama-instal.ro", name="Gama Instal", client="Gama Instal", client_order_codes=["DEMO-B"])
    base = dict(message="Va rog frumos DEMO-B la ora 9 nu la 7, si 45 mc.", received_at="2026-12-22T10:00",
                orders=[order], active_constraints=[], sender=sender, autonomy=True)
    by_email = analyze_regex(AnalyzeRequest(channel="email", **base))
    assert [p.type for p in by_email.proposals] == ["amanare", "modificare_volum"]
    assert by_email.reply_draft and "dispecer" in by_email.reply_draft
    assert all(p.decision == "escalate" for p in by_email.proposals)
    manual = analyze_regex(AnalyzeRequest(channel="manual", **base))
    assert manual.reply_draft is None
