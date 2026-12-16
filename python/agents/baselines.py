"""Baseline fără LLM: cuvinte-cheie și expresii regulate.

Servește drept referință în evaluare: sistemul cu agenți are sens doar dacă îl depășește clar.
Limitare voită: o singură constrângere pe mesaj.
"""
import re
import time
from datetime import datetime, timedelta

from agents import _norm, _received, plan
from schemas import AnalyzeRequest, AnalyzeResponse, Proposal, Usage

KEYWORDS = [
    ("anulare", ["anul", "renunt", "nu mai avem nevoie", "nu mai vine", "nu mai trimite"]),
    ("amanare", ["amana", "amanam", "mutam", "mutat", "muta ", "reprogram", "decala", "mai tarziu", "mai devreme"]),
    ("modificare_volum", ["inca ", "suplimentar", "in plus", "mai putin", "in loc de", "reduce", "creste"]),
    ("confirmare", ["e gata", "rezolvat", "s-a rezolvat", "putem turna", "a fost verificat", "receptionat", "am primit autorizatia", "confirm"]),
    ("restrictie", ["armatur", "acces", "pompa", "ploua", "ploaie", "autoriza", "drum", "receptie", "nu turnati", "plata", "blocat"]),
]

WEEKDAYS = ["luni", "marti", "miercuri", "joi", "vineri", "sambata", "duminica"]
VOLUME = re.compile(r"(\d+(?:[.,]\d+)?)\s*(?:mc|m3|metri cubi|cuburi)")
DATE = re.compile(r"\b(\d{1,2})[./](\d{1,2})(?:[./](\d{2,4}))?\b")
TIME = re.compile(r"\b(?:ora|la)\s*(\d{1,2})(?:[:.](\d{2}))?\b")


def _find_order(request: AnalyzeRequest, text: str):
    for o in request.orders:
        if _norm(o.order_code) in text:
            return o
    by_client = [o for o in request.orders if o.client and _norm(o.client).split()[0] in text]
    return by_client[0] if len(by_client) == 1 else None


def _find_date(text: str, received: datetime) -> str | None:
    if "poimaine" in text:
        return (received + timedelta(days=2)).strftime("%Y-%m-%d")
    if "maine" in text:
        return (received + timedelta(days=1)).strftime("%Y-%m-%d")
    m = DATE.search(text)
    if m:
        day, month = int(m.group(1)), int(m.group(2))
        year = received.year if not m.group(3) else int(m.group(3)) % 100 + 2000
        try:
            return datetime(year, month, day).strftime("%Y-%m-%d")
        except ValueError:
            return None
    for i, name in enumerate(WEEKDAYS):
        if re.search(rf"\b(pe |de |)({name})\b", text):
            delta = (i - received.weekday()) % 7 or 7
            return (received + timedelta(days=delta)).strftime("%Y-%m-%d")
    return None


def _find_kind(text: str) -> str:
    """Primul tip ale cărui cuvinte-cheie apar în mesaj; altfel irelevant."""
    for kind, words in KEYWORDS:
        for w in words:
            if w in text:
                return kind
    return "irelevant"


def analyze_regex(request: AnalyzeRequest) -> AnalyzeResponse:
    start = time.perf_counter()
    text = _norm(request.message)
    received = _received(request)
    kind = _find_kind(text)
    proposals = []
    if kind != "irelevant":
        order = _find_order(request, text)
        p = Proposal(type=kind, order_code=order.order_code if order else None, order_found=order is not None)
        if kind == "restrictie":
            # Regulile nu pot rezuma; textul mesajului ajunge ca atare în câmpul Restricții al comenzii.
            p.description = p.evidence = request.message.strip()
        if kind == "amanare":
            p.new_date = _find_date(text, received) or (order.date if order else None)
            t = TIME.search(text)
            if t:
                p.new_time = f"{int(t.group(1)):02d}:{t.group(2) or '00'}"
        if kind == "modificare_volum":
            v = VOLUME.search(text)
            if v:
                value = float(v.group(1).replace(",", "."))
                if order and ("inca" in text or "in plus" in text or "suplimentar" in text):
                    value += order.volume
                elif order and "mai putin" in text:
                    value = order.volume - value
                p.new_volume = value
        if kind == "confirmare" and order:
            active = [a for a in request.active_constraints if a.order_code == order.order_code]
            p.resolves_constraint_id = active[0].id if len(active) == 1 else None
        proposals.append(p)
    return AnalyzeResponse(
        mode="regex",
        proposals=plan(request, proposals),
        usage=Usage(),
        latency_ms=int((time.perf_counter() - start) * 1000),
    )
