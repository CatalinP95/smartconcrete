"""Evaluarea cantitativă a extragerii de constrângeri.

Exemple:
  python eval/evaluate.py --modes regex
  python eval/evaluate.py --modes regex,single_agent,multi_agent --runs 3
  python eval/evaluate.py --modes single_agent,multi_agent --no-calendar
  python eval/evaluate.py --modes multi_agent --effort medium --limit 20

Metrici: macro-F1 pe tipuri, P/R/F1 pe constrângeri (comandă + tip), acuratețea câmpurilor,
acuratețe cap-coadă pe mesaj, rata de halucinații, tokeni și latență.
"""
import argparse
import json
import os
import statistics
import sys
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

HERE = Path(__file__).parent
ROOT = HERE.parent

parser = argparse.ArgumentParser()
parser.add_argument("--modes", default="regex")
parser.add_argument("--model", help="implicit: Qwen3.8-27B")
parser.add_argument("--effort", help="reasoning_effort: low (implicit), medium sau high")
parser.add_argument("--runs", type=int, default=1)
parser.add_argument("--no-calendar", action="store_true", help="ablație: fără calendarul explicit în prompt")
parser.add_argument("--limit", type=int, default=0, help="doar primele N mesaje (pentru teste rapide)")
parser.add_argument("--workers", type=int, default=4)
args = parser.parse_args()

# Modelul și effort-ul se citesc la importul modulului llm.
if args.model:
    os.environ["AGENTS_MODEL"] = args.model
if args.effort:
    os.environ["AGENTS_EFFORT"] = args.effort
if args.no_calendar:
    os.environ["AGENTS_CALENDAR"] = "0"
sys.path.insert(0, str(ROOT))

import llm  # noqa: E402
from agents import analyze_multi_agent, analyze_single_agent  # noqa: E402
from baselines import analyze_regex  # noqa: E402
from schemas import CONSTRAINT_TYPES, AnalyzeRequest  # noqa: E402

args.model, args.effort = llm.MODEL, llm.EFFORT

MODES = {"regex": analyze_regex, "single_agent": analyze_single_agent, "multi_agent": analyze_multi_agent}
TYPES = [t for t in CONSTRAINT_TYPES if t != "irelevant"]
FIELDS = ["new_date", "new_time", "new_volume", "resolves_constraint_id"]

ORDERS = json.loads((HERE / "orders.json").read_text(encoding="utf-8"))
ORDER_TIME = {o["order_code"]: o["time"] for o in ORDERS}
DATASET = [json.loads(line) for line in (HERE / "dataset.jsonl").read_text(encoding="utf-8").splitlines() if line]
if args.limit:
    DATASET = DATASET[: args.limit]


def normalize(c: dict) -> dict:
    """Aduce gold și predicție la aceeași formă (ex. ora originală repetată = nicio oră nouă)."""
    c = {k: c.get(k) for k in ["type", "order_code", *FIELDS]}
    if c["new_time"] and c["new_time"] == ORDER_TIME.get(c["order_code"]):
        c["new_time"] = None
    if c["new_volume"] is not None:
        c["new_volume"] = round(float(c["new_volume"]), 2)
    return c


def prf(tp: int, fp: int, fn: int) -> tuple[float, float, float]:
    p = tp / (tp + fp) if tp + fp else 1.0
    r = tp / (tp + fn) if tp + fn else 1.0
    return p, r, (2 * p * r / (p + r) if p + r else 0.0)


def run_item(mode: str, item: dict) -> dict:
    request = AnalyzeRequest(message=item["message"], received_at=item["received_at"], orders=ORDERS,
                             active_constraints=item["active_constraints"], draft_reply=False)
    try:
        response = MODES[mode](request)
        return {"id": item["id"], "pred": [p.model_dump() for p in response.proposals],
                "usage": response.usage.model_dump(), "latency_ms": response.latency_ms, "error": None}
    except Exception as e:  # o eroare = predicție goală, numărată separat
        return {"id": item["id"], "pred": [], "usage": {"llm_calls": 0, "input_tokens": 0, "output_tokens": 0},
                "latency_ms": 0, "error": f"{type(e).__name__}: {e}"}


def score(results: list[dict]) -> dict:
    by_id = {r["id"]: r for r in results}
    type_counts = {t: [0, 0, 0] for t in [*TYPES, "irelevant"]}
    tp = fp = fn = 0
    field_ok = {f: [0, 0] for f in FIELDS}
    exact = 0
    invented = unknown_order = predicted = 0
    per_tag: dict[str, list[int]] = {}
    for item in DATASET:
        r = by_id[item["id"]]
        gold = [normalize(g) for g in item["expected"]]
        pred = [normalize(p) for p in r["pred"]]
        predicted += len(pred)

        # Clasificare multi-etichetă pe tipuri; "irelevant" = nicio constrângere.
        gold_types = {g["type"] for g in gold} or {"irelevant"}
        pred_types = {p["type"] for p in pred} or {"irelevant"}
        for t, c in type_counts.items():
            c[0] += t in gold_types and t in pred_types
            c[1] += t in pred_types and t not in gold_types
            c[2] += t in gold_types and t not in pred_types

        # Potrivire pe constrângeri după (comandă, tip).
        unmatched = list(pred)
        for g in gold:
            match = next((p for p in unmatched if p["order_code"] == g["order_code"] and p["type"] == g["type"]), None)
            if match is None:
                fn += 1
                continue
            unmatched.remove(match)
            tp += 1
            for f in FIELDS:
                if g[f] is not None or match[f] is not None:
                    field_ok[f][1] += 1
                    field_ok[f][0] += g[f] == match[f]
                    invented += g[f] is None and match[f] is not None
        fp += len(unmatched)
        unknown_order += sum(1 for p in pred if p["order_code"] and p["order_code"] not in ORDER_TIME)

        key = lambda c: json.dumps(c, sort_keys=True)  # noqa: E731
        ok = sorted(map(key, gold)) == sorted(map(key, pred))
        exact += ok
        for tag in item["tags"]:
            per_tag.setdefault(tag, [0, 0])
            per_tag[tag][0] += ok
            per_tag[tag][1] += 1

    type_f1 = {t: prf(*c)[2] for t, c in type_counts.items()}
    p, rcl, f1 = prf(tp, fp, fn)
    n = len(DATASET)
    usage = [r["usage"] for r in results]
    latencies = sorted(r["latency_ms"] for r in results)
    return {
        "macro_f1_tip": statistics.mean(type_f1.values()),
        "f1_pe_tip": type_f1,
        "precizie": p, "recall": rcl, "f1_constrangeri": f1,
        "acuratete_campuri": {f: (ok / tot if tot else None) for f, (ok, tot) in field_ok.items()},
        "acuratete_cap_coada": exact / n,
        "rata_halucinatii": (invented + unknown_order) / predicted if predicted else 0.0,
        "acuratete_pe_categorie": {t: ok / tot for t, (ok, tot) in sorted(per_tag.items())},
        "erori": sum(1 for r in results if r["error"]),
        "apeluri_llm_medii": statistics.mean(u["llm_calls"] for u in usage),
        "tokeni_intrare_medii": statistics.mean(u["input_tokens"] for u in usage),
        "tokeni_iesire_medii": statistics.mean(u["output_tokens"] for u in usage),
        "latenta_medie_ms": statistics.mean(latencies),
        "latenta_p95_ms": latencies[int(0.95 * (len(latencies) - 1))],
    }


def main() -> None:
    out_dir = HERE / "results"
    out_dir.mkdir(exist_ok=True)
    stamp = time.strftime("%Y%m%d-%H%M%S")
    headline = ["macro_f1_tip", "f1_constrangeri", "acuratete_cap_coada", "rata_halucinatii"]
    print(f"{len(DATASET)} mesaje, model {args.model}, effort {args.effort}, {args.runs} rulări\n")
    print("| Variantă | Macro-F1 tip | F1 constrângeri | Cap-coadă | Halucinații | Apeluri LLM | Latență medie | Tokeni / mesaj |")
    print("|---|---|---|---|---|---|---|---|")
    for mode in args.modes.split(","):
        runs = []
        for run in range(args.runs if mode != "regex" else 1):
            with ThreadPoolExecutor(max_workers=args.workers if mode != "regex" else 1) as pool:
                results = list(pool.map(lambda item: run_item(mode, item), DATASET))
            metrics = score(results)
            runs.append(metrics)
            variant = "regex" if mode == "regex" else f"{args.model}_{args.effort}" + ("_fara-calendar" if args.no_calendar else "")
            name = f"{mode}_{variant}_{stamp}_r{run + 1}.json"
            (out_dir / name).write_text(json.dumps({"mode": mode, "model": args.model, "effort": args.effort,
                                                    "calendar": not args.no_calendar,
                                                    "metrics": metrics, "results": results}, ensure_ascii=False, indent=1),
                                        encoding="utf-8")

        def fmt(key: str) -> str:
            values = [m[key] for m in runs]
            mean = statistics.mean(values)
            return f"{mean:.3f}" + (f" ± {statistics.stdev(values):.3f}" if len(values) > 1 else "")

        label = mode if mode == "regex" else f"{mode} ({args.model}, {args.effort}" + (", fără calendar)" if args.no_calendar else ")")
        last = runs[-1]
        print(f"| {label} | " + " | ".join(fmt(k) for k in headline)
              + f" | {last['apeluri_llm_medii']:.2f} | {last['latenta_medie_ms']:.0f} ms | {last['tokeni_intrare_medii'] + last['tokeni_iesire_medii']:.0f} |")
        if last["erori"]:
            print(f"|   ↳ {last['erori']} mesaje au dat eroare (vezi fișierul din eval/results) | | | | | | | |")
    print("\nDetaliile (F1 pe tip, câmpuri, categorii, predicții) sunt în eval/results/.")


if __name__ == "__main__":
    main()
