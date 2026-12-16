"""Teste fără API: LLM-ul e înlocuit cu răspunsuri fixe, ca să verificăm graful și verificările deterministe."""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))

import agents  # noqa: E402
import llm  # noqa: E402
from schemas import AnalyzeRequest, Extraction, ExtractedConstraint, ResolutionDecision, Review  # noqa: E402

ORDERS = [
    {"order_code": "C1", "client": "Alfa", "date": "2026-11-27", "time": "10:30", "volume": 36},
    {"order_code": "C2", "client": "Beta", "date": "2026-11-30", "time": "09:00", "volume": 60},
]


def request(message: str, active=None) -> AnalyzeRequest:
    return AnalyzeRequest(message=message, received_at="2026-11-26T09:00", orders=ORDERS,
                          active_constraints=active or [], draft_reply=False)


def constraint(**kw) -> ExtractedConstraint:
    base = dict(type="amanare", order_code="C1", new_date=None, new_time=None, new_volume=None,
                description="", evidence="")
    return ExtractedConstraint(**{**base, **kw})


def fake_llm(monkeypatch, extracted, review=None):
    calls = []

    def parse(system, user, schema, usage, model=None):
        calls.append(schema.__name__)
        usage.llm_calls += 1
        return Extraction(constraints=extracted) if schema is Extraction else review

    monkeypatch.setattr(llm, "parse", parse)
    return calls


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
