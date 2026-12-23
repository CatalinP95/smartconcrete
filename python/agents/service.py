"""Serviciul HTTP apelat de backend-ul SmartConcrete.

POST /analyze?mode&fallback   mesaj client -> constrângeri, decizii, răspuns (agenții 1-5)
POST /plan/lookahead          planul pe zile și stații
POST /supply/plan             proiecția stocurilor și comenzile către furnizori (agentul 6)
POST /supply/reply            răspunsul unui furnizor (agentul 6)
POST /events/assess           impactul unui eveniment extern (agentul 7)
GET  /health
"""
from typing import Literal

import openai
from fastapi import FastAPI, HTTPException

import agents
import events
import llm
import planning
import supply
from agents import analyze_multi_agent, analyze_single_agent
from baselines import analyze_regex
from schemas import (
    AnalyzeRequest,
    AnalyzeResponse,
    EventAssessRequest,
    EventAssessResponse,
    LookaheadRequest,
    LookaheadResponse,
    SupplierReplyRequest,
    SupplierReplyResponse,
    SupplyPlanRequest,
    SupplyPlanResponse,
    TraceStep,
)

app = FastAPI(title="SmartConcrete – agenți pentru coordonarea livrărilor")

MODES = {
    "multi_agent": analyze_multi_agent,
    "single_agent": analyze_single_agent,
    "regex": analyze_regex,
}

Mode = Literal["multi_agent", "single_agent", "regex"]


def _describe(error: Exception) -> tuple[int, str]:
    """Codul HTTP și explicația pentru o eroare a LLM-ului."""
    if isinstance(error, llm.MissingApiKey):
        return 503, str(error)
    if isinstance(error, openai.AuthenticationError):
        return 503, "Cheia API pentru LLM este invalidă."
    if isinstance(error, openai.RateLimitError):
        return 429, "Limita de cereri către LLM a fost atinsă; reîncercați."
    if isinstance(error, openai.APIConnectionError):
        return 503, "Nu se poate contacta endpoint-ul LLM al facultății."
    if isinstance(error, openai.APIStatusError):
        return 502, f"Eroare API LLM ({error.status_code}): {error.message}"
    return 500, f"Eroare internă a agenților: {error}"


def run(request: AnalyzeRequest, mode: str, fallback: bool) -> AnalyzeResponse:
    """Rulează varianta cerută; cu fallback=True trece pe reguli dacă LLM-ul nu răspunde."""
    try:
        return MODES[mode](request)
    except (llm.MissingApiKey, openai.OpenAIError, RuntimeError) as error:
        status, reason = _describe(error)
        if not fallback or mode == "regex":
            raise HTTPException(status_code=status, detail=reason)
        response = analyze_regex(request)
        response.mode = "regex_fallback"
        response.fallback_reason = reason
        response.trace.insert(0, TraceStep(agent="Dispecer automat", title="LLM indisponibil: fallback pe reguli", detail=reason))
        return response


def _explain_fallback(response, fallback: bool):
    """Agenții 6 și 7 au fallback propriu pe șabloane; aici doar traducem motivul."""
    if response.fallback_reason is None:
        return response
    error = response.fallback_reason
    reason = error
    for cls, text in ((llm.MissingApiKey, error), (openai.APIConnectionError, "Nu se poate contacta endpoint-ul LLM al facultății.")):
        if cls.__name__ in error:
            reason = text
    if not fallback:
        raise HTTPException(status_code=503, detail=reason)
    response.fallback_reason = reason
    return response


@app.get("/health")
def health() -> dict:
    return {
        "status": "ok",
        "endpoint": llm.BASE_URL,
        "model": llm.MODEL,
        "effort": llm.EFFORT,
        "api_key_set": llm.has_api_key(),
        "autonomy": {"plan_lead_hours": agents.PLAN_LEAD_HOURS, "max_volume_change_pct": agents.AUTO_MAX_VOLUME_CHANGE_PCT},
        "agents": ["extract", "review", "plan", "decide", "reply", "supply", "events"],
    }


@app.post("/analyze", response_model=AnalyzeResponse)
def analyze(request: AnalyzeRequest, mode: Mode = "multi_agent", fallback: bool = False) -> AnalyzeResponse:
    return run(request, mode, fallback)


@app.post("/plan/lookahead", response_model=LookaheadResponse)
def plan_lookahead(request: LookaheadRequest) -> LookaheadResponse:
    """Determinist, fără LLM: planul cu capacitate pe zilele următoare."""
    return planning.lookahead(request)


@app.post("/supply/plan", response_model=SupplyPlanResponse)
def supply_plan(request: SupplyPlanRequest, fallback: bool = True) -> SupplyPlanResponse:
    return _explain_fallback(supply.plan_supply(request), fallback)


@app.post("/supply/reply", response_model=SupplierReplyResponse)
def supply_reply(request: SupplierReplyRequest, fallback: bool = True) -> SupplierReplyResponse:
    return _explain_fallback(supply.parse_supplier_reply(request), fallback)


@app.post("/events/assess", response_model=EventAssessResponse)
def events_assess(request: EventAssessRequest, fallback: bool = True) -> EventAssessResponse:
    return _explain_fallback(events.assess_event(request), fallback)
