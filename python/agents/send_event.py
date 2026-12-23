r"""Trimite un eveniment extern (vreme, trafic, pană la stație) către SmartConcrete, ca un webhook.

Exemple:
  .venv\Scripts\python send_event.py                           (ploaie mâine 06:00-12:00)
  .venv\Scripts\python send_event.py --kind statie --station Bc --title "Pană la stația Bc" --starts 2026-12-26T06:00 --ends 2026-12-26T14:00
  .venv\Scripts\python send_event.py --kind trafic --severity scazut --title "Drum închis pe DN1"

Variabile: SMARTCONCRETE_API (http://localhost:22745), MAILBOX_API_KEY (demo-mailbox-key).
"""
import argparse
import json
import os
import sys
import urllib.error
import urllib.request
from datetime import datetime, timedelta

sys.stdout.reconfigure(encoding="utf-8", errors="replace", line_buffering=True)

API_URL = os.environ.get("SMARTCONCRETE_API", "http://localhost:22745").rstrip("/")
API_KEY = os.environ.get("MAILBOX_API_KEY", "demo-mailbox-key")


def main() -> int:
    tomorrow = (datetime.now() + timedelta(days=1)).date()
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--kind", default="vreme", choices=["vreme", "trafic", "statie", "altul"])
    parser.add_argument("--title", default="Ploaie torențială")
    parser.add_argument("--description", default="Cod portocaliu de ploi abundente și descărcări electrice (ANM).")
    parser.add_argument("--starts", default=f"{tomorrow:%Y-%m-%d}T06:00", help="ISO, ex. 2026-12-26T06:00")
    parser.add_argument("--ends", default=f"{tomorrow:%Y-%m-%d}T12:00")
    parser.add_argument("--station", default=None, help="codul stației (obligatoriu pentru kind=statie)")
    parser.add_argument("--severity", default="ridicat", choices=["scazut", "mediu", "ridicat"])
    parser.add_argument("--source", default="send_event.py")
    args = parser.parse_args()

    payload = {
        "apiKey": API_KEY,
        "kind": args.kind,
        "title": args.title,
        "description": args.description,
        "startsAt": args.starts,
        "endsAt": args.ends,
        "station": args.station,
        "severity": args.severity,
        "source": args.source,
    }
    request = urllib.request.Request(f"{API_URL}/api/app/events/receive", data=json.dumps(payload, ensure_ascii=False).encode("utf-8"),
                                     headers={"Content-Type": "application/json"}, method="POST")
    try:
        with urllib.request.urlopen(request, timeout=120) as response:
            result = json.loads(response.read().decode("utf-8", "replace"))
    except urllib.error.HTTPError as error:
        print(f"Backend-ul a răspuns {error.code}: {error.read().decode('utf-8', 'replace')[:500]}")
        return 1
    except urllib.error.URLError as error:
        print(f"Backend-ul nu răspunde ({error}). Porniți MOPS.SmartConcrete.HttpApi.Host.")
        return 1

    print(f"Eveniment {result.get('id')} · stare {result.get('state')} · mod {result.get('mode')} · {result.get('affectedCount', 0)} livrări afectate")
    for impact in result.get("impacts", []):
        slot = impact.get("suggestedTime") and f" → {impact.get('suggestedDate')} {impact.get('suggestedTime')} {impact.get('suggestedStation') or ''}".rstrip()
        print(f"  - {impact['orderCode']} ({impact['client']}) {impact['date']} {impact.get('time') or ''}: {impact['recommendation']}{slot or ''} · {impact['reason']}")
    if result.get("clientNoticeDraft"):
        print("\nÎnștiințare redactată pentru clienți (se trimite din aplicație, la cererea dispecerului):\n")
        print(result["clientNoticeDraft"])
    if result.get("error"):
        print(f"\nEroare: {result['error']}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
