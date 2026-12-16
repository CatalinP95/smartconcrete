# Scenariul demo-ului: „Mesaje clienți” în SmartConcrete

Durată: aproximativ 6 minute. Prezintă: Cătălin (cine controlează aplicația). Un coleg poate citi mesajele cu voce tare.

Ce arată demo-ul: un mesaj liber de la client devine o propunere de modificare a comenzii, dispecerul o aprobă, iar comanda se schimbă. Patru mesaje, de la simplu la greu, ultimul fiind un caz în care modelul greșește și aprobarea umană îl prinde.

## 1. Pregătire (cu o zi înainte)

### 1.1 Comenzile de demo

Codurile din setul de evaluare (C1041–C1052) nu există în baza de date. Rulați în SSMS scriptul [`demo_comenzi.sql`](demo_comenzi.sql), după migrare (pasul 1.2.1). Scriptul creează clienții, adresele și comenzile de mai jos, cu statusul PA. Îl puteți rula de câte ori vreți: șterge întâi comenzile DEMO-* și constrângerile lor. Rulați-l din nou chiar înainte de prezentare, ca să plecați de la zero.

| Comandă | Client | Adresă | Zi | Oră | Volum |
| --- | --- | --- | --- | --- | --- |
| DEMO-A | Beta Construct | Str. Morilor 7 | ziua prezentării + 3 | 10:30 | 36 mc |
| DEMO-B | Gama Instal | Bd. Industriilor 45 | ziua prezentării + 5 | 07:00 | 42 mc |
| DEMO-C | Delta Imobiliare | Str. Lalelelor 3 | ziua prezentării + 4 | 09:00 | 60 mc |
| DEMO-D1, DEMO-D2 | **Alfa Residence** | **Str. Fabricii 12** | + 3 și + 6 | 08:30 | 30 mc |

Implicit, „ziua prezentării” e ziua în care rulați scriptul. Pentru repetiție puneți data reală în `@Ziua`, la începutul scriptului. La final, scriptul afișează comenzile create și mesajele de mai jos, deja completate: `[A]` = DEMO-A, `[B]` = DEMO-B, `[C]` = DEMO-C.

Comenzile trebuie să fie între ziua de ieri și 21 de zile înainte: doar acestea sunt trimise agenților. Comenzile anulate sau finalizate nu sunt trimise.

### 1.2 Baza de date și serviciile

1. Aplicați migrarea `AddOrderConstraints` (o singură dată): DbMigrator sau `dotnet ef database update` din `src/MOPS.SmartConcrete.EntityFrameworkCore`.
2. Verificați că există statusul de comandă cu codul `AN` (anulat); fără el, „Aplică” pe o anulare dă eroare.
3. Porniți serviciul de agenți:
   ```powershell
   cd python\agents
   $env:LLM_API_KEY = "<cheia de la facultate>"
   .venv\Scripts\python -m uvicorn service:app --port 8000
   ```
4. Porniți `MOPS.SmartConcrete.HttpApi.Host` și aplicația Angular (`npm start`, din folderul `MOPS.SmartConcrete\angular`, nu din cel al soluției .NET).
5. Deschideți două taburi: **Comenzi** și **Mesaje clienți**.

### 1.3 Repetiție generală (obligatoriu)

Fluxul complet .NET → Python → bază de date a fost rulat cap-coadă pe 1 decembrie 2026 (pasul 1: propunere, Aplică, comanda modificată). Rulați totuși demo-ul o dată în întregime cu o zi înainte, pe comenzile de mai sus: serverul LLM și răspunsurile modelului se pot schimba de la o zi la alta.

### 1.4 Video de rezervă

Serverul LLM al facultății a căzut în timpul evaluării noastre. Înregistrați demo-ul la repetiție (de exemplu cu Win + G sau OBS). Dacă în ziua prezentării serverul nu răspunde, rulați video-ul. Tema acceptă „demo live SAU demo movie”.

### 1.5 În ziua prezentării, cu 15 minute înainte

```powershell
curl https://api.llm.acc.unibuc.ro/v1/models -H "Authorization: Bearer $env:LLM_API_KEY"
```

Apoi analizați un mesaj de probă în aplicație. Dacă nu primiți propuneri în 30 de secunde, treceți pe video.

## 2. Pe ecran

Ecranul **Mesaje clienți** (meniul din stânga): o casetă pentru mesaj, varianta de agenți (lăsați „Multi-agent (3 agenți)”), butonul **Analizează mesajul**, iar dedesubt tabelul de constrângeri filtrat pe „Propuse”. Analiza durează în jur de 10–20 de secunde: folosiți timpul ca să explicați ce se întâmplă.

## 3. Pașii

### Pasul 1 · Amânare simplă (1 minut)

**Mesaj:**
> Bună ziua, vă rog să mutați comanda [A] cu o zi mai târziu, la ora 9.

**Ce trebuie să apară:** o propunere **Amânare** pe [A], cu data nouă = ziua comenzii + 1, ora 09:00, termen limită = cu 24 de ore înainte și citatul din mesaj. În dreapta, un răspuns propus pentru client.

**Acțiune:** **Aplică** → confirmați. Treceți în tabul **Comenzi**: [A] are data și ora noi.

**De spus:** „Agentul 1 a extras constrângerea, agentul 2 a verificat că [A] există și că citatul apare în mesaj, agentul 3 a calculat termenul limită. Comanda se schimbă doar după ce aprob eu.”

### Pasul 2 · Două schimbări, fără diacritice (1 minut)

**Mesaj:**
> Va rog frumos [B] la ora 9 nu la 7, si 45 mc.

**Ce trebuie să apară:** două propuneri pe [B]: **Amânare** (aceeași zi, ora 09:00) și **Modificare volum** (45 mc).

**Acțiune:** aplicați-le pe amândouă.

**De spus:** „Regulile din baseline prind o singură schimbare pe mesaj; la mesajele cu mai multe schimbări au avut 0% corect. LLM-ul le-a prins pe toate în evaluare.”

### Pasul 3 · Restricție, apoi rezolvarea ei (1,5 minute)

**Mesaj 3a:**
> La [C] nu turnați până nu se face recepția la armătură, vă sunăm noi.

**Ce trebuie să apară:** o propunere **Restricție** pe [C].

**Acțiune:** **Aplică**. Starea devine **Activa** (filtrul „Active”), iar în ecranul de comenzi textul apare la Restricții pentru [C].

**Mesaj 3b:**
> Pentru [C]: s-a făcut recepția armăturii, puteți veni cum era stabilit.

**Ce trebuie să apară:** o propunere **Confirmare** pe [C] care rezolvă restricția activă. Abia aici se apelează LLM-ul și pentru agentul 2, pentru că există o constrângere activă: în dreapta se văd 3 apeluri LLM în loc de 2.

**Acțiune:** **Aplică**. Restricția trece în **Rezolvata** și dispare din câmpul Restricții al comenzii.

**De spus:** „Exact ideea din articol: o constrângere rămâne activă până vine mesajul care o rezolvă.”

### Pasul 4 · Ambiguitate: modelul greșește (1 minut)

**Mesaj:**
> Alfa Residence aici. Betonul pentru Str. Fabricii 12 îl mutăm pe luni.

**Ce poate să apară:**
- **Varianta corectă:** o amânare cu „Comandă neidentificată” și butonul Aplică dezactivat.
- **Varianta din evaluare (mesajul M157):** modelul alege singur una dintre cele două comenzi.

**Acțiune:** dacă alege o comandă, **Respinge**.

**De spus:** „Clientul are două comenzi la aceeași adresă. În evaluare, modelul a ales singur una. Verificările automate nu au ce prinde, pentru că acea comandă există. Singura protecție e dispecerul. Asta e diferența principală față de articol, unde planul se modifică automat.”

### Final (30 de secunde)

Filtrul **Toate**: se văd toate propunerile, cu starea, mesajul sursă și citatul exact. „Pentru fiecare modificare a unei comenzi știm din ce mesaj vine și cine a aprobat-o.”

## 4. Dacă ceva nu merge

| Problemă | Ce faceți |
| --- | --- |
| „Serviciul de agenți nu răspunde” | Serviciul Python nu e pornit; porniți-l (1.2, pasul 3) |
| Analiza durează peste 30 de secunde | Serverul facultății e lent: treceți pe video |
| „Lipsește cheia API” | `LLM_API_KEY` nu e setată în terminalul serviciului Python |
| Modelul nu găsește comanda | Comanda nu e în fereastra de 21 de zile sau e anulată; folosiți alta |
| Eroare la Aplică pe anulare | Lipsește statusul cu codul `AN` |
| Modelul răspunde altfel decât aici | E un model probabilistic; descrieți ce vedeți și treceți mai departe |

Varianta „Reguli (fără LLM)” din listă merge fără server, dar prinde doar mesaje simple. O puteți arăta ca să ilustrați de ce e nevoie de LLM, nu ca înlocuitor.
