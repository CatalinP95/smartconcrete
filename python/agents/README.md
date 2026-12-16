# Agenți LLM pentru constrângerile comenzilor (SmartConcrete)

Reproducerea și adaptarea articolului Zhao, Kuang și Kim (2025), *Leveraging Multi-agent System Powered by Large Language Model to Improve Transparency and Reliability in Automated Supply Chain Coordination* (IGLC33), pe comenzile de beton din SmartConcrete.

| Fișier | Rol |
| --- | --- |
| `agents.py` | Cei 3 agenți și graful LangGraph; varianta cu un singur apel LLM (ablație) |
| `baselines.py` | Baseline fără LLM (reguli și regex) |
| `llm.py` | Apelurile LLM către endpoint-ul facultății (SDK `openai`), cu ieșire JSON pe schemă |
| `schemas.py` | Modelele de date, comune cu backend-ul .NET |
| `service.py` | API HTTP apelat de SmartConcrete (`POST /analyze`) |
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

## Pornire

```powershell
.venv\Scripts\python -m uvicorn service:app --port 8000
```

Backend-ul SmartConcrete citește adresa din `appsettings.json` → `AgentService:Url`. În aplicație: meniul **Mesaje clienți**.

## Teste și evaluare

```powershell
.venv\Scripts\python -m pytest tests
.venv\Scripts\python eval\evaluate.py --modes regex
.venv\Scripts\python eval\evaluate.py --modes single_agent,multi_agent --limit 20
.venv\Scripts\python eval\evaluate.py --modes regex,single_agent,multi_agent --runs 3
.venv\Scripts\python eval\evaluate.py --modes single_agent,multi_agent --no-calendar
.venv\Scripts\python eval\evaluate.py --modes multi_agent --effort medium
```

Rezultatele complete (predicții pe fiecare mesaj, metrici pe tip și pe categorie) se salvează în `eval/results/`.
