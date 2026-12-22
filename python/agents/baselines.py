"""Baseline fără LLM: cuvinte-cheie și expresii regulate.

Servește drept referință în evaluare și drept fallback când serverul LLM nu răspunde.
Limitare voită: o singură constrângere pe mesaj. Nu aplică niciodată nimic automat.
"""
import re
import time
from datetime import datetime, timedelta

from agents import _norm, _received, decide, plan
from schemas import DECISION_ESCALATE, AnalyzeRequest, AnalyzeResponse, Proposal, TraceStep, Usage

KEYWORDS = [
    ("anulare", ["anul", "renunt", "nu mai avem nevoie", "nu mai vine", "nu mai trimite"]),
    ("amanare", ["amana", "amanam", "mutam", "mutat", "muta ", "mutati", "reprogram", "decala", "mai tarziu", "mai devreme"]),
    ("modificare_volum", ["inca ", "suplimentar", "in plus", "mai putin", "in loc de", "reduce", "creste"]),
    ("confirmare", ["e gata", "rezolvat", "s-a rezolvat", "putem turna", "a fost verificat", "receptionat", "s-a facut receptia", "am primit autorizatia", "confirm"]),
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
    # Expeditorul identificat cu o singură comandă deschisă: aceea e comanda.
    if request.sender and len(request.sender.client_order_codes) == 1:
        for o in request.orders:
            if o.order_code == request.sender.client_order_codes[0]:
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
    order = _find_order(request, text)
    if kind == "irelevant" and order and _norm(order.order_code) in text:
        # Codul comenzii + o oră sau un volum, fără alt cuvânt-cheie („DEMO-B la ora 9, si 45 mc”): tot o modificare.
        if TIME.search(text):
            kind = "amanare"
        elif VOLUME.search(text):
            kind = "modificare_volum"
    proposals = []
    if kind != "irelevant":
        p = Proposal(type=kind, order_code=order.order_code if order else None, order_found=order is not None)
        if kind == "restrictie":
            # Regulile nu pot rezuma; textul mesajului ajunge ca atare în câmpul Restricții al comenzii.
            p.description = p.evidence = request.message.strip()
        if kind == "amanare":
            found_date = _find_date(text, received)
            if "cu o zi mai tarziu" in text and order:
                found_date = (datetime.strptime(order.date, "%Y-%m-%d") + timedelta(days=1)).strftime("%Y-%m-%d")
            p.new_date = found_date or (order.date if order else None)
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
        v = VOLUME.search(text)
        if kind == "amanare" and v and order and not any(w in text for w in ("inca ", "in plus", "suplimentar", "mai putin")):
            # Amânare + volum nou în același mesaj: a doua propunere, pe aceeași comandă.
            proposals.append(Proposal(type="modificare_volum", order_code=order.order_code, order_found=True,
                                      new_volume=float(v.group(1).replace(",", "."))))
    proposals = decide(request, plan(request, proposals))
    for p in proposals:
        # Regulile greșesc 61% din mesaje în evaluare: niciodată aplicare automată.
        p.decision = DECISION_ESCALATE
        p.decision_reasons.insert(0, "Varianta cu reguli (fără LLM) nu aplică nimic automat.")
    latency = int((time.perf_counter() - start) * 1000)
    # Fără LLM nu se generează text; clientul primește totuși o confirmare de primire (nu și pe canalul manual).
    reply = None
    if request.channel != "manual" and (proposals or kind != "irelevant"):
        reply = ("Bună ziua, am primit mesajul dumneavoastră. Un dispecer îl verifică și revine cu confirmarea "
                 "modificărilor; până atunci programarea rămâne cea stabilită.")
    return AnalyzeResponse(
        mode="regex",
        proposals=proposals,
        reply_draft=reply,
        usage=Usage(),
        latency_ms=latency,
        trace=[TraceStep(agent="Reguli + regex", title=f"tip {kind}" + (f", comanda {proposals[0].order_code or '?'}" if proposals else ""),
                         detail="cuvinte-cheie și expresii regulate, fără LLM", duration_ms=latency)],
    )
