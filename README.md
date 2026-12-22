# SmartConcrete – coordonare agentică a comenzilor de beton

Proiect de echipă (Universitatea din București). Un ERP pentru o stație de betoane (ABP / .NET 9 + Angular 20 + SQL Server) peste care rulează un **sistem multi-agent** care citește singur mesajele clienților, decide ce modificări de planificare sunt sigure și le aplică, iar restul le escaladează la dispecer. Arhitectura urmează articolul Zhao, Kuang și Kim (2025), *Leveraging Multi-agent System Powered by Large Language Model to Improve Transparency and Reliability in Automated Supply Chain Coordination* (IGLC33), adaptat la comenzi de beton și mesaje în română.

## Ce face sistemul (nivelul 1: bucla agentică)

```
 client ──email──▶ server SMTP mock ──POST /api/app/mailbox/receive──▶ InboundMessage (Nou)
 (sau simulatorul din aplicație)                                            │
                                                                            ▼ la fiecare 5 s
                                                InboxProcessingWorker (ABP background worker)
                                                   1. identifică expeditorul (email → nume → mențiune în text)
                                                   2. POST /analyze la serviciul Python
                                                        Agent 1 · limbaj natural   extrage constrângerile (LLM)
                                                        Agent 2 · constrângeri      le verifică față de cele active (determinist, LLM doar la conflict)
                                                        Agent 3 · plan              calculează propunerile și momentul-limită (LRM = livrare − 24 h)
                                                        Agent 4 · supervizor        politica de autonomie: auto / escalate, cu motive
                                                        Agent 5 · comunicare        redactează răspunsul către client
                                                   3. aplică în planificare ce e „auto”; restul rămâne „Propusa” pentru dispecer
                                                   4. trimite răspunsul clientului (SMTP) și, la nevoie, alerta pentru dispecer
                                                   5. SignalR → ecranul „Centru de coordonare” se actualizează live
```

**Politica de autonomie** (Agent 4, `python/agents/agents.py → decide`). O modificare se aplică automat doar dacă: modul autonom e pornit, comanda a fost identificată fără ambiguitate, expeditorul e un client cunoscut și comanda e a lui, nu există avertismente de la agenții 2–3, tipul nu e anulare, amânarea are dată și oră, iar volumul nou nu diferă cu mai mult de `AUTO_MAX_VOLUME_CHANGE_PCT` (implicit 50 %). Orice altceva se escaladează, cu motivele scrise în constrângere și în alerta către dispecer.

**Fallback fără LLM.** Dacă serverul LLM nu răspunde, serviciul Python trece pe reguli + regex (`baselines.py`), marchează analiza `regex_fallback` și **nu aplică nimic automat**: propunerile ajung la dispecer, clientul primește o confirmare de primire, iar mesajele de la clienți cunoscuți în care regulile nu găsesc nimic sunt escaladate ca „neanalizate”, nu marcate irelevante.

**Jurnal.** Fiecare mesaj păstrează trace-ul agenților (ce a făcut fiecare, câte apeluri LLM, cât a durat), modul (`multi_agent`, `single_agent`, `regex`, `regex_fallback`), tokenii și latența; constrângerile rețin decizia, motivele și cine le-a aplicat (`agent` sau `dispecer`).

## Structura depozitului

| Cale | Conținut |
| --- | --- |
| `MOPS.SmartConcrete/src/MOPS.SmartConcrete.Domain/Mailbox` | `InboundMessage`, `OutboundMessage`, `ClientMatcher`/`SenderResolver` |
| `MOPS.SmartConcrete/src/MOPS.SmartConcrete.Application/Mailbox` | `InboxProcessingWorker`, `InboxProcessor` (bucla), `MailboxAppService` (API), `ScenarioCatalog` (simulator) |
| `MOPS.SmartConcrete/src/MOPS.SmartConcrete.Application/Agents` | `AgentAnalysisService`: puntea .NET ↔ serviciul Python |
| `MOPS.SmartConcrete/angular/src/app/mailbox` | ecranul **Centru de coordonare** (inbox, outbox, trace, aprobare/respingere, simulator) |
| `python/agents` | agenții (LangGraph), serviciul HTTP, baseline-ul, serverul SMTP mock, evaluarea; vezi [README-ul lui](python/agents/README.md) |

## Pornire locală

Cerințe: .NET 9 SDK, Node 20+, SQL Server local, Python 3.13.

1. **Baza de date.** Conexiunea e în `MOPS.SmartConcrete/src/MOPS.SmartConcrete.HttpApi.Host/appsettings.json` (`ConnectionStrings:Default`). Migrările se aplică cu `MOPS.SmartConcrete.DbMigrator` sau cu
   ```powershell
   cd MOPS.SmartConcrete\src\MOPS.SmartConcrete.EntityFrameworkCore
   dotnet ef database update --connection "<connection string>"
   ```
2. **Serviciul de agenți** (port 8000) – instalare și cheie LLM în [python/agents/README.md](python/agents/README.md):
   ```powershell
   cd python\agents
   $env:LLM_API_KEY = "<cheia de la facultate>"
   .venv\Scripts\python -m uvicorn service:app --port 8000
   ```
3. **Serverul de email mock** (port 1025; livrează emailurile către `dispecerat@smartconcrete.local` în API și arhivează tot în `python/agents/mailbox/`):
   ```powershell
   .venv\Scripts\python mailserver.py
   ```
4. **Backend-ul** (port 22745):
   ```powershell
   cd MOPS.SmartConcrete
   dotnet run --project src\MOPS.SmartConcrete.HttpApi.Host --urls http://localhost:22745
   ```
   Sau din Visual Studio, profilul `MOPS.SmartConcrete.HttpApi.Host`. Workerul pornește odată cu aplicația (`Mailbox:WorkerEnabled`).
5. **Interfața** (port 4200): `cd MOPS.SmartConcrete\angular; npm install; npm start`, apoi meniul **Centru de coordonare**.

### Demo cap-coadă

Comenzile de probă (`DEMO-A` … `DEMO-D2`, clienții Beta Construct, Gama Instal, Delta Imobiliare, Alfa Residence) se creează cu scriptul SQL al echipei. Apoi, fără să atingi aplicația:

```powershell
cd python\agents
.venv\Scripts\python send_email.py --scenario amanare       --code DEMO-A --client "Beta Construct" --from "Beta Construct <office@beta-construct.ro>"
.venv\Scripts\python send_email.py --scenario doua_schimbari --code DEMO-B --client "Gama Instal"    --from "Gama Instal <office@gama-instal.ro>"
.venv\Scripts\python send_email.py --scenario anulare        --code DEMO-B --client "Gama Instal"    --from "Gama Instal <office@gama-instal.ro>"
.venv\Scripts\python send_email.py --scenario amanare        --code DEMO-C --client "Ion Popescu"    --from "Ion Popescu <ion.popescu@gmail.com>"
.venv\Scripts\python send_email.py --scenario irelevant      --from "Promo <newsletter@oferte-online.ro>"
```

Rezultatul așteptat, vizibil în **Centru de coordonare** și în `python/agents/mailbox/sent/`:

| Email | Ce face sistemul |
| --- | --- |
| amânare DEMO-A „cu o zi mai târziu, la ora 9” | comanda se mută automat; constrângere `auto` / aplicată de `agent`; răspuns trimis clientului |
| DEMO-B „la ora 9 nu la 7, si 45 mc” | ambele schimbări aplicate automat (volum +7 %, sub prag) |
| anulare DEMO-B | escaladată: anulările trec întotdeauna pe la dispecer; alertă pe `dispecer@smartconcrete.local` |
| amânare DEMO-C de pe Gmail | escaladată: expeditor necunoscut |
| mulțumiri / newsletter | irelevant, fără propuneri și fără răspuns |

Aceleași scenarii (plus ambiguitate, restricție, confirmare) se pot rula și din butoanele simulatorului de pe ecran, pe comenzile deschise reale. Dacă oprești serverul LLM și retrimiți un email, mesajul este analizat cu reguli, nimic nu se aplică automat și dispecerul primește alerta.

### Configurare (`appsettings.json → Mailbox`)

| Cheie | Implicit | Rol |
| --- | --- | --- |
| `WorkerEnabled` / `PollSeconds` | `true` / `5` | pornește workerul și intervalul de verificare a inboxului |
| `Autonomy` | `true` | `false` = tot ce propun agenții așteaptă dispecerul |
| `MaxAttempts` | `3` | reîncercări înainte ca un mesaj să intre în „Eroare” |
| `InboundApiKey` | `demo-mailbox-key` | cheia pe care o trimite serverul de email către `/api/app/mailbox/receive` |
| `PlantAddress` / `DispatcherEmail` | `dispecerat@…` / `dispecer@…` | adresa stației și adresa pentru alerte |
| `Smtp.Enabled`, `Host`, `Port` | `true`, `localhost`, `1025` | trimiterea răspunsurilor; dacă SMTP pică, mesajul rămâne în aplicație ca „Mock” |
| `AgentService.Url` | `http://localhost:8000` | serviciul Python |

## Teste și evaluare

```powershell
cd python\agents;            .venv\Scripts\python -m pytest tests          # 18 teste, fără LLM
cd MOPS.SmartConcrete;        dotnet test test\MOPS.SmartConcrete.Domain.Tests
cd MOPS.SmartConcrete\angular; npx ng build --configuration development
```

Evaluarea pe setul de 177 de mesaje (`python/agents/eval`) compară baseline-ul cu reguli, varianta cu un singur agent și sistemul multi-agent; metricile și predicțiile sunt în `python/agents/eval/results/`.

## Pașii următori

- **Nivelul 2:** planificator cu optimizare (pompe, autobetoniere, capacitatea stației), agenți pentru furnizorii din amonte (ciment, agregate), negociere automată a ferestrelor de livrare, evenimente externe (vreme, trafic).
- **Nivelul 3:** evaluare într-un simulator cu evenimente discrete: zile întregi de mesaje, comparație dispecer uman vs. agenți pe întârzieri, volum livrat și intervenții manuale.
