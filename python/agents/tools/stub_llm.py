"""LLM fals pentru teste fără cheie: endpoint compatibil OpenAI care răspunde pe reguli (baselines.py).
Nu se folosește la demo sau evaluare.

Pornire: python tools/stub_llm.py (port 8010), apoi LLM_BASE_URL=http://localhost:8010/v1 și LLM_API_KEY=stub.
"""
import json
import re
import sys
import time
from pathlib import Path

import uvicorn
from fastapi import FastAPI, Request

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
sys.stdout.reconfigure(encoding="utf-8", errors="replace", line_buffering=True)

from baselines import analyze_regex  # noqa: E402
from schemas import AnalyzeRequest, Sender  # noqa: E402

app = FastAPI(title="Stub LLM (doar pentru teste)")


def _block(text: str, title: str) -> str | None:
    # Un bloc se încheie la următorul titlu ("Titlu:" pe linie proprie sau "Cheie: valoare") sau la final.
    m = re.search(rf"{re.escape(title)}\n(.*?)(?:\n\n[A-ZĂÂÎȘȚ][^\n:]*:(?:\n|[^\n]*$)|\Z)", text, re.S | re.M)
    return m.group(1).strip() if m else None


def _request_from_prompt(prompt: str) -> AnalyzeRequest:
    received = re.search(r"Momentul primirii: [^,]+, (\d{4}-\d{2}-\d{2} \d{2}:\d{2})", prompt)
    orders = json.loads(_block(prompt, "Comenzi deschise:") or "[]")
    active = json.loads(_block(prompt, "Constrângeri active:") or "[]")
    sender_json = _block(prompt, "Expeditor (identificat de sistem):")
    message = prompt.split("Mesajul clientului:\n", 1)[-1]
    return AnalyzeRequest(
        message=message,
        received_at=(received.group(1).replace(" ", "T") if received else "2026-01-01T08:00"),
        orders=orders,
        active_constraints=active,
        sender=Sender(**json.loads(sender_json)) if sender_json else None,
        autonomy=True,
    )


def _extraction(prompt: str, with_resolution: bool) -> dict:
    request = _request_from_prompt(prompt)
    result = analyze_regex(request)
    constraints = []
    for p in result.proposals:
        item = {
            "type": p.type,
            "order_code": p.order_code,
            "new_date": p.new_date,
            "new_time": p.new_time,
            "new_volume": p.new_volume,
            "description": p.description or f"{p.type} pentru {p.order_code or 'comanda neidentificată'}",
            "evidence": p.evidence or request.message.strip().splitlines()[0][:120],
        }
        if with_resolution:
            item["resolves_constraint_id"] = p.resolves_constraint_id
        constraints.append(item)
    if not constraints:
        item = {"type": "irelevant", "order_code": None, "new_date": None, "new_time": None, "new_volume": None,
                "description": "Mesajul nu afectează nicio comandă.", "evidence": request.message.strip()[:120]}
        if with_resolution:
            item["resolves_constraint_id"] = None
        constraints.append(item)
    return {"constraints": constraints}


def _review(prompt: str) -> dict:
    active = json.loads(_block(prompt, "Constrângeri active:") or "[]")
    extracted = json.loads(_block(prompt, "Constrângeri extrase:") or "[]")
    decisions = []
    for c in extracted:
        same = [a for a in active if a.get("order_code") == c.get("order_code")]
        resolves = same[0]["id"] if c.get("type") == "confirmare" and same else None
        decisions.append({"index": c.get("index", 0), "resolves_constraint_id": resolves, "reason": "stub"})
    return {"decisions": decisions}


def _supplier_reply(prompt: str) -> dict:
    """Răspunsul furnizorului, citit cu regulile din supply.py (același comportament ca fallback-ul)."""
    from supply import _rules_reply  # noqa: E402
    from schemas import SupplierReplyRequest, SupplyOrderRef  # noqa: E402
    received = re.search(r"Momentul primirii: (\S+)", prompt)
    orders = json.loads(_block(prompt, "Comenzi de aprovizionare deschise către acest furnizor:") or "[]")
    message = prompt.split("Mesajul furnizorului:\n", 1)[-1]
    request = SupplierReplyRequest(message=message, received_at=received.group(1) if received else "2026-01-01T08:00",
                                   supply_orders=[SupplyOrderRef(**o) for o in orders])
    return {"items": [i.model_dump() for i in _rules_reply(request)]}


@app.post("/v1/chat/completions")
async def completions(request: Request) -> dict:
    body = await request.json()
    user = next((m["content"] for m in body["messages"] if m["role"] == "user"), "")
    schema_name = (body.get("response_format") or {}).get("json_schema", {}).get("name")
    if schema_name == "Extraction":
        content = json.dumps(_extraction(user, with_resolution=False), ensure_ascii=False)
    elif schema_name == "SingleAgentOutput":
        content = json.dumps(_extraction(user, with_resolution=True), ensure_ascii=False)
    elif schema_name == "Review":
        content = json.dumps(_review(user), ensure_ascii=False)
    elif schema_name == "SupplierReplyExtraction":
        content = json.dumps(_supplier_reply(user), ensure_ascii=False)
    else:
        content = ("Bună ziua, am notat modificările cerute. Cele marcate ca aplicate sunt deja în programare; "
                   "pentru restul dispecerul revine cu o confirmare. [răspuns generat de stub, nu de LLM]")
    return {
        "id": "stub", "object": "chat.completion", "created": int(time.time()), "model": body.get("model", "stub"),
        "choices": [{"index": 0, "message": {"role": "assistant", "content": content}, "finish_reason": "stop"}],
        "usage": {"prompt_tokens": len(user) // 4, "completion_tokens": len(content) // 4, "total_tokens": 0},
    }


if __name__ == "__main__":
    uvicorn.run(app, host="127.0.0.1", port=8010, log_level="warning")
