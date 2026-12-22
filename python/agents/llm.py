"""Apelurile către LLM, cu ieșire structurată (JSON pe schemă) și contorizarea tokenilor.

Folosește endpoint-ul compatibil OpenAI al facultății (vLLM, modelul Qwen3.8-27B).
Cheia se citește din variabila de mediu LLM_API_KEY; nu se scrie niciodată în cod.
"""
import json
import os

import openai
from pydantic import BaseModel

from schemas import Usage

BASE_URL = os.environ.get("LLM_BASE_URL", "https://api.llm.acc.unibuc.ro/v1")
MODEL = os.environ.get("AGENTS_MODEL", "Qwen3.8-27B")
EFFORT = os.environ.get("AGENTS_EFFORT", "low")

_client = None


class MissingApiKey(Exception):
    pass


def client() -> openai.OpenAI:
    """Clientul OpenAI, creat la primul apel (atunci verificăm și cheia)."""
    global _client
    if _client is None:
        key = os.environ.get("LLM_API_KEY")
        if not key:
            raise MissingApiKey("Setați LLM_API_KEY cu cheia primită de la facultate.")
        # Un apel durează de obicei 5-20 s. Fără reîncercări: dacă serverul e blocat,
        # eșuăm repede și dispecerul poate trece pe varianta cu reguli.
        _client = openai.OpenAI(base_url=BASE_URL, api_key=key, timeout=60, max_retries=0)
    return _client


def _chat(system: str, user: str, usage: Usage, response_format: dict | None) -> str:
    """Un apel chat: adună tokenii în usage și întoarce textul răspunsului."""
    args = {
        "model": MODEL,
        "messages": [
            {"role": "system", "content": system},
            {"role": "user", "content": user},
        ],
        "reasoning_effort": EFFORT,
        "temperature": 0,  # răspunsuri reproductibile
    }
    if response_format:
        args["response_format"] = response_format

    response = client().chat.completions.create(**args)

    usage.llm_calls += 1
    if response.usage:
        usage.input_tokens += response.usage.prompt_tokens
        usage.output_tokens += response.usage.completion_tokens

    choice = response.choices[0]
    if choice.finish_reason == "length":
        raise RuntimeError("Răspunsul LLM a fost trunchiat (limita de tokeni).")
    return (choice.message.content or "").strip()


def parse(system: str, user: str, schema: type[BaseModel], usage: Usage):
    """Apel cu răspuns JSON constrâns pe schema Pydantic dată; întoarce obiectul validat."""
    response_format = {
        "type": "json_schema",
        "json_schema": {
            "name": schema.__name__,
            "strict": True,
            "schema": schema.model_json_schema(),
        },
    }
    content = _chat(system, user, usage, response_format)
    return schema.model_validate(json.loads(content))


def text(system: str, user: str, usage: Usage) -> str:
    """Apel cu răspuns în text liber (folosit pentru răspunsul propus către client)."""
    return _chat(system, user, usage, None)


def has_api_key() -> bool:
    return bool(os.environ.get("LLM_API_KEY"))
