"""Serviciul HTTP apelat de backend-ul SmartConcrete.

Pornire:  .venv\\Scripts\\python -m uvicorn service:app --port 8000
"""
from typing import Literal

import openai
from fastapi import FastAPI, HTTPException

import agents
import llm
from agents import analyze_multi_agent, analyze_single_agent
from baselines import analyze_regex
from schemas import AnalyzeRequest, AnalyzeResponse, TraceStep

app = FastAPI(title="SmartConcrete – agenți pentru constrângeri")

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
    """Rulează varianta cerută; cu fallback=True, trece pe reguli dacă LLM-ul nu răspunde.

    Future work din prezentare: sistemul nu se oprește când serverul facultății cade,
    dar varianta cu reguli nu aplică nimic automat, totul ajunge la dispecer.
    """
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


@app.get("/health")
def health() -> dict:
    return {
        "status": "ok",
        "endpoint": llm.BASE_URL,
        "model": llm.MODEL,
        "effort": llm.EFFORT,
        "api_key_set": llm.has_api_key(),
        "autonomy": {"plan_lead_hours": agents.PLAN_LEAD_HOURS, "max_volume_change_pct": agents.AUTO_MAX_VOLUME_CHANGE_PCT},
    }


@app.post("/analyze", response_model=AnalyzeResponse)
def analyze(request: AnalyzeRequest, mode: Mode = "multi_agent", fallback: bool = False) -> AnalyzeResponse:
    return run(request, mode, fallback)
