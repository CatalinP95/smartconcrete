# Agenți LLM pentru constrângerile comenzilor (SmartConcrete)

Reproducerea și adaptarea articolului Zhao, Kuang și Kim (2025), *Leveraging Multi-agent System Powered by Large Language Model to Improve Transparency and Reliability in Automated Supply Chain Coordination* (IGLC33), pe comenzile de beton din SmartConcrete.

| Fișier | Rol |
| --- | --- |
| `agents.py` | Cei 5 agenți și graful LangGraph (extragere → verificare → plan → supervizor → comunicare); varianta cu un singur apel LLM (ablație) |
| `baselines.py` | Baseline fără LLM (reguli și regex); e și fallback-ul când serverul LLM nu răspunde |
| `llm.py` | Apelurile LLM către endpoint-ul facultății (SDK `openai`), cu ieșire JSON pe schemă |
| `schemas.py` | Modelele de date, comune cu backend-ul .NET (inclusiv expeditorul, decizia și trace-ul) |
| `service.py` | API HTTP apelat de SmartConcrete (`POST /analyze?mode=&fallback=`, `GET /health`) |
| `mailserver.py` | Server SMTP mock: arhivează emailurile și le livrează în SmartConcrete (`/api/app/mailbox/receive`) |
| `send_email.py` | Trimite emailuri de test (scenarii gata scrise sau text liber) către serverul mock |
| `tools/stub_llm.py` | Server „LLM” fals pentru teste automate, pe reguli; nu se folosește la demo sau evaluare |
| `eval/build_dataset.py` | Generează setul de evaluare (177 de mesaje, seed fix) |
| `eval/evaluate.py` | Metricile: F1, cap-coadă, halucinații, cost, latență |
| `tests/` | Teste fără API (LLM simulat) |

## Instalare

```powershell
cd python\agents
python -m venv .venv
.venv\Scripts\python -m pip install -r requirements.txt
$env:LLM_API_KEY = "<cheia primită de la facultate>"
```

Implicit se folosește endpoint-ul facultății (`https://api.llm.acc.unibuc.ro/v1`, compatibil OpenAI, modelul `Qwen3.8-27B`). Cheia nu se scrie în cod și nu se pune în git.

| Variabilă | Implicit | Rol |
| --- | --- | --- |
| `LLM_BASE_URL` | endpoint-ul facultății | alt server compatibil OpenAI |
| `AGENTS_MODEL` | `Qwen3.8-27B` | modelul folosit |
| `AGENTS_EFFORT` | `low` | `reasoning_effort`: low, medium sau high |
| `AGENTS_CALENDAR` | `1` | `0` scoate calendarul din prompt (ablație) |
| `PLAN_LEAD_HOURS` | `24` | cu câte ore înainte trebuie confirmată replanificarea |
| `AUTO_MAX_VOLUME_CHANGE_PCT` | `50` | peste acest procent de schimbare a volumului, modificarea se escaladează |
| `MOCK_SMTP_PORT` / `SMARTCONCRETE_API` | `1025` / `http://localhost:22745` | portul serverului SMTP mock și adresa backend-ului către care livrează |

## Pornire

```powershell
.venv\Scripts\python -m uvicorn service:app --port 8000     # serviciul de agenți
.venv\Scripts\python mailserver.py                           # serverul SMTP mock (port 1025)
.venv\Scripts\python send_email.py --scenario amanare --code DEMO-A --client "Beta Construct"
```

Backend-ul SmartConcrete citește adresa serviciului din `appsettings.json` → `AgentService:Url`. În aplicație: **Centru de coordonare** (inboxul procesat automat) și **Mesaje clienți** (analiză manuală). Scenariile pentru `send_email.py`: `amanare`, `doua_schimbari`, `restrictie`, `confirmare`, `anulare`, `irelevant`; sau `--subject` și `--body` pentru text liber. Fluxul complet este descris în [README-ul proiectului](../../README.md).

Când `LLM_API_KEY` lipsește sau serverul LLM nu răspunde, `POST /analyze?fallback=true` întoarce analiza pe reguli (`mode: regex_fallback`, cu `fallback_reason`), în care nicio propunere nu este marcată `auto`.

## Teste și evaluare

```powershell
.venv\Scripts\python -m pytest tests                      # 18 teste, LLM simulat
.venv\Scripts\python tools\stub_llm.py                    # pentru testarea manuală a buclei fără cheie: LLM_BASE_URL=http://localhost:8010/v1, LLM_API_KEY=stub
.venv\Scripts\python eval\evaluate.py --modes regex
.venv\Scripts\python eval\evaluate.py --modes single_agent,multi_agent --limit 20
.venv\Scripts\python eval\evaluate.py --modes regex,single_agent,multi_agent --runs 3
.venv\Scripts\python eval\evaluate.py --modes single_agent,multi_agent --no-calendar
.venv\Scripts\python eval\evaluate.py --modes multi_agent --effort medium
```

Rezultatele complete (predicții pe fiecare mesaj, metrici pe tip și pe categorie) se salvează în `eval/results/`.
