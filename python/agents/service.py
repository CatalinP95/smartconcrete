"""Serviciul HTTP apelat de backend-ul SmartConcrete.

Pornire:  .venv\\Scripts\\python -m uvicorn service:app --port 8000
"""
from typing import Literal

import openai
from fastapi import FastAPI, HTTPException

import llm
from agents import analyze_multi_agent, analyze_single_agent
from baselines import analyze_regex
from schemas import AnalyzeRequest, AnalyzeResponse

app = FastAPI(title="SmartConcrete – agenți pentru constrângeri")

MODES = {
    "multi_agent": analyze_multi_agent,
    "single_agent": analyze_single_agent,
    "regex": analyze_regex,
}


@app.get("/health")
def health() -> dict:
    return {"status": "ok", "endpoint": llm.BASE_URL, "model": llm.MODEL, "effort": llm.EFFORT}


@app.post("/analyze", response_model=AnalyzeResponse)
def analyze(request: AnalyzeRequest, mode: Literal["multi_agent", "single_agent", "regex"] = "multi_agent") -> AnalyzeResponse:
    try:
        return MODES[mode](request)
    except llm.MissingApiKey as e:
        raise HTTPException(status_code=503, detail=str(e))
    except openai.AuthenticationError:
        raise HTTPException(status_code=503, detail="Cheia API pentru LLM este invalidă.")
    except openai.RateLimitError:
        raise HTTPException(status_code=429, detail="Limita de cereri către LLM a fost atinsă; reîncercați.")
    except openai.APIConnectionError:
        raise HTTPException(status_code=503, detail="Nu se poate contacta endpoint-ul LLM al facultății.")
    except openai.APIStatusError as e:
        raise HTTPException(status_code=502, detail=f"Eroare API LLM ({e.status_code}): {e.message}")
