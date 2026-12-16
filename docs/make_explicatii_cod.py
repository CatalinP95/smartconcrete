"""Generează PDF-ul succint cu explicațiile codului (partea de AI) și scenariul de demo.

Rulare (are nevoie de reportlab și de fonturile Arial/Consolas din Windows):
  python docs/make_explicatii_cod.py docs/Explicatii_cod_si_demo.pdf
"""
import sys

from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.units import cm
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import (KeepTogether, PageBreak, Paragraph, Preformatted, SimpleDocTemplate, Spacer,
                                Table, TableStyle)

OUT = sys.argv[1] if len(sys.argv) > 1 else "docs/Explicatii_cod_si_demo.pdf"

F = "C:/Windows/Fonts/"
pdfmetrics.registerFont(TTFont("Arial", F + "arial.ttf"))
pdfmetrics.registerFont(TTFont("Arial-Bold", F + "arialbd.ttf"))
pdfmetrics.registerFont(TTFont("Arial-Italic", F + "ariali.ttf"))
pdfmetrics.registerFont(TTFont("Arial-BoldItalic", F + "arialbi.ttf"))
pdfmetrics.registerFont(TTFont("Consolas", F + "consola.ttf"))
pdfmetrics.registerFontFamily("Arial", normal="Arial", bold="Arial-Bold", italic="Arial-Italic", boldItalic="Arial-BoldItalic")

INK = colors.HexColor("#1F2A33")
MUTED = colors.HexColor("#4A5560")
ACCENT = colors.HexColor("#1F5F8B")
LINE = colors.HexColor("#D6D0C6")
HEAD = colors.HexColor("#E8EEF3")
CODE_BG = colors.HexColor("#F4F4F0")
SAY_BG = colors.HexColor("#FFF6E8")
NOTE_BG = colors.HexColor("#EEF4EA")
WARN_BG = colors.HexColor("#FBECEC")

base = ParagraphStyle("base", fontName="Arial", fontSize=10, leading=14, textColor=INK, spaceAfter=5)
S = {
    "title": ParagraphStyle("title", parent=base, fontName="Arial-Bold", fontSize=22, leading=28, spaceAfter=8),
    "subtitle": ParagraphStyle("subtitle", parent=base, fontSize=12, leading=17, textColor=MUTED, spaceAfter=16),
    "h1": ParagraphStyle("h1", parent=base, fontName="Arial-Bold", fontSize=15, leading=20, spaceBefore=12, spaceAfter=6, textColor=ACCENT, keepWithNext=1),
    "h2": ParagraphStyle("h2", parent=base, fontName="Arial-Bold", fontSize=11.5, leading=16, spaceBefore=8, spaceAfter=4, keepWithNext=1),
    "p": base,
    "small": ParagraphStyle("small", parent=base, fontSize=8.5, leading=12, textColor=MUTED),
    "bullet": ParagraphStyle("bullet", parent=base, leftIndent=12, bulletIndent=2, spaceAfter=3),
    "cell": ParagraphStyle("cell", parent=base, fontSize=8.8, leading=11.5, spaceAfter=0),
    "cellb": ParagraphStyle("cellb", parent=base, fontName="Arial-Bold", fontSize=8.8, leading=11.5, spaceAfter=0),
    "code": ParagraphStyle("code", parent=base, fontName="Consolas", fontSize=7.6, leading=9.8, spaceAfter=0),
    "codesmall": ParagraphStyle("codesmall", parent=base, fontName="Consolas", fontSize=6.8, leading=8.8, spaceAfter=0),
    "codecap": ParagraphStyle("codecap", parent=base, fontName="Arial-Italic", fontSize=8.5, leading=11, textColor=MUTED, spaceBefore=2, spaceAfter=8),
    "box": ParagraphStyle("box", parent=base, fontSize=9.5, leading=13.5, spaceAfter=0),
}

story = []
W = 17.0  # lățimea utilă, cm


def p(t): story.append(Paragraph(t, S["p"]))
def small(t): story.append(Paragraph(t, S["small"]))
def h1(t): story.append(Paragraph(t, S["h1"]))
def h2(t): story.append(Paragraph(t, S["h2"]))
def sp(h=6): story.append(Spacer(1, h))


def bullets(items):
    for it in items:
        story.append(Paragraph(it, S["bullet"], bulletText="•"))
    sp(2)


def code(text, caption=None, small_font=False):
    pre = Preformatted(text.strip("\n"), S["codesmall" if small_font else "code"])
    t = Table([[pre]], colWidths=[W * cm])
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, -1), CODE_BG),
        ("BOX", (0, 0), (-1, -1), 0.5, LINE),
        ("LEFTPADDING", (0, 0), (-1, -1), 8), ("RIGHTPADDING", (0, 0), (-1, -1), 8),
        ("TOPPADDING", (0, 0), (-1, -1), 6), ("BOTTOMPADDING", (0, 0), (-1, -1), 6),
    ]))
    items = [t]
    if caption:
        items.append(Paragraph(caption, S["codecap"]))
    else:
        items.append(Spacer(1, 8))
    story.append(KeepTogether(items))


def table(rows, widths, zebra=True):
    data = [[Paragraph(c, S["cellb"] if i == 0 else S["cell"]) for c in row] for i, row in enumerate(rows)]
    t = Table(data, colWidths=[w * cm for w in widths], repeatRows=1)
    style = [
        ("BACKGROUND", (0, 0), (-1, 0), HEAD),
        ("LINEBELOW", (0, 0), (-1, 0), 0.8, ACCENT),
        ("LINEBELOW", (0, 1), (-1, -1), 0.3, LINE),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 5), ("RIGHTPADDING", (0, 0), (-1, -1), 5),
        ("TOPPADDING", (0, 0), (-1, -1), 3.5), ("BOTTOMPADDING", (0, 0), (-1, -1), 3.5),
    ]
    if zebra:
        for r in range(2, len(rows), 2):
            style.append(("BACKGROUND", (0, r), (-1, r), colors.HexColor("#FAF9F6")))
    t.setStyle(TableStyle(style))
    story.append(t)
    sp(8)


def box(title, text, bg):
    inner = [Paragraph(f"<b>{title}</b>", S["box"]), Paragraph(text, S["box"])]
    t = Table([[inner]], colWidths=[W * cm])
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, -1), bg), ("BOX", (0, 0), (-1, -1), 0.5, LINE),
        ("LEFTPADDING", (0, 0), (-1, -1), 9), ("RIGHTPADDING", (0, 0), (-1, -1), 9),
        ("TOPPADDING", (0, 0), (-1, -1), 6), ("BOTTOMPADDING", (0, 0), (-1, -1), 6),
    ]))
    story.append(KeepTogether([t, Spacer(1, 8)]))


def say(text): box("Ce spuneți", text, SAY_BG)
def note(text): box("De reținut", text, NOTE_BG)
def warn(text): box("Atenție", text, WARN_BG)


def footer(canvas, doc):
    canvas.saveState()
    canvas.setFont("Arial", 8)
    canvas.setFillColor(MUTED)
    canvas.drawString(2 * cm, 1.2 * cm, "Explicațiile codului și scenariul de demo · SmartConcrete · agenți LLM (Zhao et al., 2025)")
    canvas.drawRightString(A4[0] - 2 * cm, 1.2 * cm, f"pagina {doc.page}")
    canvas.restoreState()


# =====================================================================================
# TITLU
# =====================================================================================
story.append(Paragraph("Explicațiile codului și scenariul de demo", S["title"]))
story.append(Paragraph("Modulul „Mesaje clienți” din SmartConcrete: agenți LLM pentru constrângerile comenzilor, "
                       "după Zhao, Kuang și Kim (2025)", S["subtitle"]))
p("Documentul răspunde la trei întrebări: <b>ce</b> am adăugat peste aplicația existentă, <b>cum</b> funcționează codul "
  "(fișier cu fișier, cu fragmentele esențiale) și <b>cum</b> se prezintă în demo. Este scris ca să poată fi învățat "
  "într-o seară. Teoria completă, critica articolului și raportul tehnic sunt în celelalte două PDF-uri din docs/.")

table([
    ["Secțiune", "La ce folosește", "Timp de citit"],
    ["1–3. Ce exista, articolul, fluxul", "Să puteți explica în două minute ce face modulul și de ce așa", "15 min"],
    ["4–6. Codul Python, .NET, Angular", "Să puteți deschide orice fișier și să spuneți ce face fiecare funcție", "45 min"],
    ["7. Teste și evaluare", "Dovezile: 16 teste și cifrele din evaluarea pe 177 de mesaje", "10 min"],
    ["8–9. Demo și turul codului", "Pașii exacți, mesajele, ce spuneți, ce faceți dacă nu merge", "20 min + repetiție"],
    ["10–11. Întrebări, ce știți pe de rost", "Răspunsuri scurte și lista de cifre", "10 min"],
], [5.2, 9.0, 2.8])

note("<b>Cifrele de ținut minte:</b> 3 agenți · 6 tipuri de constrângeri · 5 stări · fereastra de comenzi: de ieri până la "
     "+21 de zile · momentul limită = livrarea − 24 h · 177 de mesaje de evaluare · 39,0% (reguli) față de 97,7% (LLM) "
     "corect cap-coadă · 0 halucinații · ~2.600 tokeni și ~12 s pe mesaj · 16 teste automate (10 xUnit + 6 pytest) · "
     "model Qwen3.8-27B, temperatură 0, reasoning effort low.")

# =====================================================================================
# 1. CE EXISTA ȘI CE AM ADĂUGAT
# =====================================================================================
h1("1. Ce exista și ce am adăugat")
p("<b>Exista:</b> SmartConcrete, aplicația stației de betoane (ABP Framework, .NET 9, Angular, SQL Server): comenzi "
  "(Order: client, adresă, produs, dată, oră, volum, status, restricții), livrări, clienți, produse, stații, șoferi. Exista "
  "și o parte de AI clasic: predicția consumului săptămânal pe produs (scriptul python/run.py, regresie liniară cu "
  "sezonalitate pe lună), care citește datele din API și trimite predicția înapoi, afișată pe ecranul principal.")
p("<b>Am adăugat:</b> modulul „Mesaje clienți”. Dispecerul lipește un mesaj liber al clientului (email, SMS, notiță după "
  "telefon); trei agenți LLM extrag ce schimbări cere mesajul, le verifică pe comenzile reale și le propun; dispecerul "
  "aprobă sau respinge; abia atunci comanda se modifică. Nimic nu se schimbă automat.")

table([
    ["Strat", "Fișiere noi sau modificate", "Rol"],
    ["Python (nou)", "python/agents/: schemas.py, llm.py, agents.py, baselines.py, service.py, tests/, eval/",
     "Agenții, apelurile LLM, serviciul HTTP, testele și evaluarea"],
    [".NET Domain", "Domain/OrderConstraints/OrderConstraint.cs", "Entitatea nouă și regulile ApplyTo, Reject, Resolve"],
    [".NET Application", "Application.Contracts/OrderConstraints/ (DTO-uri, interfață); Application/OrderConstraints/OrderConstraintsAppService.cs",
     "GetAll, Analyze (apelul la Python), Apply, Reject, Resolve"],
    [".NET EF Core", "SmartConcreteDbContext.cs (DbSet nou), migrarea AddOrderConstraints", "Tabelul OrderConstraint, cu cheie străină spre Order"],
    [".NET Host", "appsettings.json → AgentService: Url, Mode; ro-RO.json", "Adresa serviciului Python și varianta implicită"],
    ["Angular", "order-constraints/order-constraint.component.ts + .html; proxy/order-constraints/; app.routes.ts; route.provider.ts",
     "Ecranul, serviciul generat, ruta și intrarea din meniu"],
    ["Teste", "Domain.Tests/OrderConstraints/OrderConstraint_Tests.cs; python/agents/tests/test_agents.py", "10 teste xUnit + 6 teste pytest"],
    ["Documente", "docs/: raport, ghid, scenariu, demo_comenzi.sql, prezentare", "Materialele temei"],
], [2.6, 8.0, 6.4])

p("<b>De ce Python separat, apelat prin HTTP:</b> același tipar folosit deja la predicții (Python comunică cu backend-ul "
  "prin API), iar bibliotecile pentru agenți (LangGraph, SDK-ul OpenAI, Pydantic) sunt native în Python. Backend-ul .NET "
  "rămâne stăpânul datelor: el decide ce comenzi trimite și el salvează propunerile.")

# =====================================================================================
# 2. ARTICOLUL
# =====================================================================================
h1("2. Articolul în zece rânduri și ce am păstrat din el")
p("Zhao, Kuang și Kim (2025), <i>Leveraging Multi-agent System Powered by Large Language Model to Improve Transparency and "
  "Reliability in Automated Supply Chain Coordination</i>, IGLC33. <b>Problema:</b> în construcții, constrângerile "
  "(materiale întârziate, condiții de acces, avize) stau ascunse în emailuri și nu ajung în plan la timp; în Lean "
  "Construction / Last Planner System o activitate intră în planul săptămânal doar dacă are toate constrângerile rezolvate. "
  "<b>Soluția:</b> trei agenți LLM (GPT-4) orchestrați în LangGraph, cu o stare partajată: agentul de limbaj natural "
  "extrage constrângerile din email, agentul de constrângeri le ține active până la rezolvare, agentul de plan actualizează "
  "planul și calculează momentul limită (Last Responsible Moment). <b>Validare:</b> un singur scenariu, fără metrici, fără "
  "cod publicat, planul se modifică automat.")

table([
    ["În articol", "La noi (SmartConcrete)", "Unde în cod"],
    ["Agent 1: limbaj natural", "Extrage din mesaj constrângerile pe comenzile deschise (LLM, mereu)", "agents.py → extract_node"],
    ["Agent 2: constrângeri", "Verifică propunerile pe datele reale (cod) și decide ce constrângeri active sunt rezolvate (LLM, doar dacă există active)", "agents.py → review_node, ground"],
    ["Agent 3: plan", "Calculează momentul limită (cod) și scrie răspunsul propus către client (LLM)", "agents.py → plan, plan_node"],
    ["Stare partajată (LangGraph)", "AgentState: request, extracted, resolutions, proposals, reply, usage", "agents.py → AgentState, build_graph"],
    ["Constrângere", "OrderConstraint: tabel nou, legat de comandă, cu stări", "OrderConstraint.cs"],
    ["Last Responsible Moment", "Data și ora livrării minus 24 h (PLAN_LEAD_HOURS)", "agents.py → plan"],
    ["Email de la furnizor", "Mesajul clientului către stație (sensul comunicării e invers față de articol)", "AnalyzeMessageInput.Message"],
    ["Plan actualizat automat", "Comanda se schimbă doar la „Aplică”, apăsat de dispecer", "OrderConstraintsAppService.Apply"],
], [3.6, 8.6, 4.8])

h2("Ce am schimbat față de articol și de ce")
bullets([
    "<b>Om în buclă.</b> Propunerile au stări (Propusă → Aplicată / Respinsă). O greșeală înseamnă un camion de beton trimis degeaba.",
    "<b>Verificări deterministe</b> (funcția ground): comandă inexistentă, citat care nu apare în mesaj, dată în trecut, volum negativ, "
    "id de constrângere inventat. Articolul nu tratează halucinațiile.",
    "<b>Răspuns JSON pe schemă strictă</b> (response_format json_schema + Pydantic), în loc de text liber care trebuie interpretat.",
    "<b>Calendar în prompt</b>: următoarele 14 zile cu numele zilei, ca modelul să nu calculeze singur „marți”. Efect nedemonstrat; "
    "spuneți mereu „ipoteză”.",
    "<b>Evaluare cantitativă</b>, care în articol lipsește: 177 de mesaje etichetate, baseline cu reguli, ablație cu un singur apel LLM.",
])

# =====================================================================================
# 3. FLUXUL
# =====================================================================================
story.append(PageBreak())
h1("3. Fluxul cap-coadă")
code("""
 Angular: Mesaje clienti            .NET: OrderConstraintsAppService            Python: service.py + agents.py
 +------------------------+  POST   +----------------------------------+  POST   +------------------------------+
 | mesaj + varianta       | ------> | Analyze():                       | ------> | GRAPH.invoke(...)            |
 | "Analizeaza mesajul"   |         |  comenzi de ieri .. +21 zile     |         |  extract (LLM)               |
 |                        |         |  + restrictii active -> JSON     |         |   -> review (LLM doar daca   |
 | tabel de propuneri     | <------ |  salveaza fiecare propunere      | <------ |      exista active) + ground |
 | Aplica / Respinge      |  JSON   |  ca OrderConstraint "Propusa"    |  JSON   |   -> plan (LRM) + reply (LLM)|
 +------------------------+         +----------------------------------+         +------------------------------+
            |  Aplica (cu confirmare)
            v
   Apply(id) -> OrderConstraint.ApplyTo(order) -> comanda se schimba -> SignalR "DatabaseUpdated" -> ecranul Comenzi
""", "Cinci pași: mesaj → context → agenți → propuneri salvate → aprobare. LLM-ul nu atinge niciodată baza de date.", small_font=True)

table([
    ["Pas", "Ce se întâmplă", "Unde"],
    ["1", "Dispecerul lipește mesajul, alege varianta (implicit „Multi-agent”) și apasă Analizează.", "order-constraint.component.ts → analyze()"],
    ["2", "Backend-ul adună contextul: comenzile din fereastra de ieri până la +21 de zile, fără cele anulate (AN) sau finalizate (FZ), "
          "plus restricțiile active ale acestor comenzi. Le trimite în JSON snake_case la POST /analyze?mode=…", "OrderConstraintsAppService.Analyze"],
    ["3", "Serviciul Python rulează graful: Agentul 1 extrage; dacă totul e irelevant, se oprește. Altfel Agentul 2 verifică și rezolvă, "
          "Agentul 3 calculează termenul limită și scrie răspunsul.", "service.py → analyze; agents.py → GRAPH"],
    ["4", "Răspunsul (propuneri, răspuns propus, apeluri, tokeni, latență) se salvează: o linie OrderConstraint pe propunere, starea Propusă. "
          "UI reîncarcă filtrul „Propuse”.", "Analyze (foreach) → InsertAsync"],
    ["5", "Aplică: regula din entitate schimbă comanda (dată/oră, volum, status anulat, restricție), starea devine Aplicată sau Activă; "
          "SignalR anunță ecranul Comenzi.", "Apply → ApplyTo"],
], [0.9, 11.6, 4.5])

note("Trei argumente de design pe care le repetați oricui întreabă: (1) agenții doar <b>propun</b>; (2) tot ce spune modelul se "
     "<b>verifică pe datele reale</b> înainte să ajungă pe ecran; (3) fiecare modificare a unei comenzi are <b>trasabilitate</b>: "
     "mesajul sursă, citatul exact, varianta folosită, cine a aprobat (câmpurile de audit ABP).")

# =====================================================================================
# 4. PYTHON
# =====================================================================================
story.append(PageBreak())
h1("4. Codul Python (python/agents)")

h2("4.1 schemas.py: contractul de date")
p("Toate modelele Pydantic într-un loc: ce primește serviciul (AnalyzeRequest cu mesaj, moment, comenzi, constrângeri active), "
  "ce întoarce LLM-ul (ExtractedConstraint, Review) și ce întoarce serviciul (Proposal, AnalyzeResponse). Backend-ul .NET are "
  "aceleași câmpuri, în record-urile private din OrderConstraintsAppService.")
code("""
ConstraintType = Literal["amanare", "modificare_volum", "anulare",
                         "restrictie", "confirmare", "irelevant"]

class ExtractedConstraint(BaseModel):
    model_config = ConfigDict(extra="forbid")   # modelul nu poate adăuga câmpuri
    type: ConstraintType
    order_code: str | None    # codul din listă, sau null dacă nu se poate identifica
    new_date: str | None      # YYYY-MM-DD, doar la amânare
    new_time: str | None      # HH:MM, dacă e precizată
    new_volume: float | None  # volumul TOTAL nou în mc, doar la modificare_volum
    description: str          # o propoziție în română
    evidence: str             # fragmentul exact din mesaj care justifică constrângerea
""", "schemas.py. Toate câmpurile sunt obligatorii (fără valori implicite) pentru că schema JSON strictă cere asta; „lipsă” înseamnă null.")
say("„Modelul nu răspunde în text liber. Îi dăm această schemă și serverul îl constrânge să genereze exact aceste câmpuri. "
    "Apoi Pydantic validează. Citatul (evidence) este cheia trasabilității: îl verificăm literal în mesaj.”")

h2("4.2 llm.py: singurul loc care vorbește cu modelul")
p("Un client OpenAI spre serverul facultății (vLLM, compatibil OpenAI). Două funcții: <b>parse</b> (răspuns JSON pe schemă) și "
  "<b>text</b> (răspuns liber, pentru replica către client). Cheia se citește din variabila de mediu LLM_API_KEY; dacă lipsește, "
  "excepția MissingApiKey devine HTTP 503 în service.py. Fără reîncercări și cu timeout de 60 s: dacă serverul e blocat, "
  "eșuăm repede și dispecerul poate trece pe varianta cu reguli.")
code("""
def _chat(system, user, usage, response_format):
    args = {
        "model": MODEL,                      # Qwen3.8-27B
        "messages": [{"role": "system", "content": system},
                     {"role": "user", "content": user}],
        "reasoning_effort": EFFORT,          # low: extragere, nu raționament lung
        "temperature": 0,                    # răspunsuri reproductibile
    }
    if response_format:
        args["response_format"] = response_format
    response = client().chat.completions.create(**args)
    usage.llm_calls += 1                     # contorizăm apelurile și tokenii
    usage.input_tokens += response.usage.prompt_tokens
    usage.output_tokens += response.usage.completion_tokens
    return response.choices[0].message.content.strip()

def parse(system, user, schema, usage):
    response_format = {"type": "json_schema", "json_schema": {
        "name": schema.__name__, "strict": True, "schema": schema.model_json_schema()}}
    content = _chat(system, user, usage, response_format)
    return schema.model_validate(json.loads(content))
""", "llm.py (fragment ușor condensat). Fiecare agent apelează parse cu promptul lui de sistem și cu schema lui.")

h2("4.3 agents.py: cei trei agenți și graful")
p("<b>Agentul 1 (extract_node).</b> Promptul de sistem EXTRACT_SYSTEM descrie cele șase tipuri și regulile: o intrare pe comandă "
  "și pe schimbare, order_code doar din listă (null dacă rămân mai multe comenzi posibile), datele relative calculate față de "
  "momentul primirii, nimic inventat, citatul copiat exact. Mesajul utilizator îl construiește _context: momentul primirii cu ziua "
  "săptămânii, calendarul pe 14 zile, comenzile deschise în JSON și mesajul clientului.")
code("""
def extract_node(state):
    request = state["request"]
    result = llm.parse(EXTRACT_SYSTEM, _context(request, with_active=False),
                       Extraction, state["usage"])
    return {"extracted": result.constraints}     # scrie în starea partajată
""")
p("<b>Agentul 2 (review_node + ground).</b> Partea cu LLM rulează doar dacă comenzile afectate au constrângeri active: modelul "
  "primește mesajul, constrângerile extrase (cu index) și cele active și spune, pentru fiecare, ce id rezolvă. Un id care nu "
  "există în listă devine None. Partea deterministă, <b>ground</b>, confruntă fiecare extragere cu datele reale și adaugă "
  "avertismente, fără LLM:")
code("""
def ground(request, extracted, resolutions):
    orders = {o.order_code: o for o in request.orders}
    message = _norm(request.message)          # litere mici, fără diacritice
    proposals = []
    for i, c in enumerate(extracted):
        if c.type == "irelevant":
            continue
        warnings = []
        found = c.order_code in orders
        if c.order_code and not found:
            warnings.append("Comanda ... nu există în lista comenzilor deschise.")
        if not c.order_code:
            warnings.append("Comanda nu a putut fi identificată; alegeți-o manual.")
        if c.evidence and _norm(c.evidence) not in message:
            warnings.append("Fragmentul citat nu apare exact în mesaj; verificați extragerea.")
        if c.new_date and data(c.new_date) < received.date():
            warnings.append("Data nouă este în trecut.")
        if c.new_volume is not None and c.new_volume <= 0:
            warnings.append("Volumul nou trebuie să fie pozitiv.")
        proposals.append(Proposal(type=c.type, order_code=c.order_code, order_found=found,
                                  new_date=c.new_date, new_time=c.new_time, new_volume=c.new_volume,
                                  description=c.description, evidence=c.evidence,
                                  resolves_constraint_id=resolutions.get(i), warnings=warnings))
    return proposals
""", "agents.py → ground (fragment condensat). Avertismentele ajung în coloana „Propunere” din ecran; o comandă negăsită dezactivează butonul Aplică.")
p("<b>Agentul 3 (plan + plan_node).</b> Calculează momentul limită: data și ora livrării (noi, dacă s-au schimbat) minus "
  "PLAN_LEAD_HOURS (24 h, timpul pentru producție, camioane și pompă). La anulare contează ora inițială. Dacă momentul a "
  "trecut, adaugă avertismentul „confirmați imediat”. Apoi, dacă există propuneri, un apel LLM scrie răspunsul propus către client.")
code("""
def plan(request, proposals):
    orders = {o.order_code: o for o in request.orders}
    received = _received(request)
    for p in proposals:
        order = orders.get(p.order_code)
        if not order or p.type in ("confirmare", "restrictie"):
            continue                                  # nu au termen de replanificare
        day = p.new_date or order.date
        hour = p.new_time or order.time or DEFAULT_TIME
        delivery = datetime.strptime(f"{day} {hour}", "%Y-%m-%d %H:%M")
        if p.type == "anulare":                       # producția se oprește înainte de ora inițială
            delivery = datetime.strptime(f"{order.date} {order.time}", "%Y-%m-%d %H:%M")
        lrm = delivery - timedelta(hours=PLAN_LEAD_HOURS)
        p.last_responsible_moment = lrm.strftime("%Y-%m-%dT%H:%M")
        if lrm < received:
            p.warnings.append("Momentul limită a trecut: confirmați imediat cu stația și șoferii.")
    return proposals
""")
p("<b>Graful.</b> Exact structura din articol: trei noduri, o stare comună (AgentState, un TypedDict) și o muchie condiționată "
  "care oprește graful după Agentul 1 când mesajul e irelevant. Graful se construiește o dată, la import.")
code("""
def build_graph():
    graph = StateGraph(AgentState)
    graph.add_node("extract", extract_node)     # Agent 1: limbaj natural
    graph.add_node("review", review_node)       # Agent 2: constrângeri
    graph.add_node("plan", plan_node)           # Agent 3: plan
    graph.add_edge(START, "extract")
    graph.add_conditional_edges("extract", _has_relevant, {"review": "review", "done": END})
    graph.add_edge("review", "plan")
    graph.add_edge("plan", END)
    return graph.compile()

GRAPH = build_graph()

def analyze_multi_agent(request):
    usage = Usage()
    state = GRAPH.invoke({"request": request, "usage": usage})
    return AnalyzeResponse(mode="multi_agent", proposals=state.get("proposals", []),
                           reply_draft=state.get("reply"), usage=usage, latency_ms=...)
""", "agents.py → build_graph. Varianta analyze_single_agent (ablație) face extragerea și rezolvarea într-un singur apel, apoi aceleași ground și plan.")
say("„Cei trei agenți din articol sunt trei noduri într-un graf LangGraph cu stare comună. Am păstrat împărțirea pe roluri, dar am "
    "mutat în cod tot ce se poate calcula exact: verificările și termenul limită. LLM-ul face doar ce știe el: să citească text.”")

h2("4.4 baselines.py: varianta cu reguli, fără LLM")
p("Cuvinte-cheie pentru tip, expresii regulate pentru volum, dată și oră, o singură constrângere pe mesaj. Există ca <b>referință</b> "
  "în evaluare (sistemul cu LLM are sens doar dacă o depășește clar) și ca <b>fallback</b> când serverul LLM nu răspunde.")
code("""
KEYWORDS = [
    ("anulare", ["anul", "renunt", "nu mai avem nevoie", "nu mai vine"]),
    ("amanare", ["amana", "mutam", "reprogram", "decala", "mai tarziu", "mai devreme"]),
    ("modificare_volum", ["inca ", "suplimentar", "in plus", "mai putin", "in loc de"]),
    ("confirmare", ["e gata", "rezolvat", "putem turna", "receptionat", "confirm"]),
    ("restrictie", ["armatur", "acces", "pompa", "ploua", "autoriza", "nu turnati"]),
]
VOLUME = re.compile(r"(\\d+(?:[.,]\\d+)?)\\s*(?:mc|m3|metri cubi)")

def _find_kind(text):
    for kind, words in KEYWORDS:
        for w in words:
            if w in text:
                return kind
    return "irelevant"
""", "baselines.py (fragment). Regulile folosesc aceleași ground și plan, deci comparația izolează strict partea de LLM.")

h2("4.5 service.py: API-ul apelat de .NET")
code("""
app = FastAPI(title="SmartConcrete – agenți pentru constrângeri")
MODES = {
    "multi_agent": analyze_multi_agent,
    "single_agent": analyze_single_agent,
    "regex": analyze_regex,
}

@app.post("/analyze", response_model=AnalyzeResponse)
def analyze(request: AnalyzeRequest, mode: str = "multi_agent"):
    try:
        return MODES[mode](request)
    except llm.MissingApiKey as e:
        raise HTTPException(status_code=503, detail=str(e))
    except openai.APIConnectionError:
        raise HTTPException(status_code=503, detail="Nu se poate contacta endpoint-ul LLM.")
""", "service.py. Pornire: .venv\\Scripts\\python -m uvicorn service:app --port 8000. GET /health arată endpoint-ul și modelul.")

h2("4.6 eval/: setul de date și metricile")
bullets([
    "<b>build_dataset.py</b> generează determinist (seed fix) 177 de mesaje pe 12 comenzi fictive (C1041–C1052), primite joi 26.11.2026: "
    "155 din șabloane cu zgomot controlat (fără diacritice, greșeli, email/SMS, comenzi fără cod, date relative) și 22 grele, scrise manual. "
    "Fiecare are eticheta corectă (expected) și categorii (tags).",
    "<b>evaluate.py</b> rulează o variantă pe tot setul (4 cereri în paralel) și calculează: macro-F1 pe tip, precizie/recall/F1 pe "
    "constrângeri (perechea comandă + tip), acuratețea câmpurilor, acuratețea cap-coadă pe mesaj (totul exact), rata de halucinații "
    "(comandă inexistentă sau valoare inventată), tokeni și latență. Rezultatele se scriu în eval/results/.",
])

# =====================================================================================
# 5. .NET
# =====================================================================================
story.append(PageBreak())
h1("5. Codul .NET")

h2("5.1 OrderConstraint.cs: entitatea și regulile")
p("Un AuditedAggregateRoot (ABP adaugă automat cine și când a creat sau modificat). Câmpuri: legătura cu comanda (OrderId, "
  "OrderCode), Type și State, ce propune (ProposedDate, ProposedTime, ProposedVolume, Description), trasabilitatea (SourceMessage, "
  "ReceivedAt, Evidence, Mode, Warnings), ResolvesConstraintId și LastResponsibleMoment. Tipurile au exact valorile din Python "
  "(amanare, modificare_volum, anulare, restrictie, confirmare).")
table([
    ["Stare", "Cum se ajunge", "Ce urmează"],
    ["Propusa", "Analyze a salvat propunerea agenților", "Aplică → Aplicata (sau Activa la restricție); Respinge → Respinsa"],
    ["Activa", "O restricție aplicată: textul ei intră în câmpul Restricții al comenzii", "Rezolvata, printr-o confirmare a clientului sau manual (buton „Rezolvată”)"],
    ["Aplicata", "Amânare, volum, anulare sau confirmare aplicată pe comandă", "Finală"],
    ["Respinsa", "Dispecerul a respins propunerea", "Finală"],
    ["Rezolvata", "Restricția a fost închisă și scoasă din textul comenzii", "Finală"],
], [2.2, 7.0, 7.8])
code("""
public void ApplyTo(Order order, Guid? cancelledStatusId)
{
    if (State != OrderConstraintStates.Proposed)
        throw new BusinessException("SmartConcrete:ConstraintNotProposed");
    if (OrderId == null || order.Id != OrderId)
        throw new BusinessException("SmartConcrete:ConstraintWithoutOrder");

    switch (Type)
    {
        case OrderConstraintTypes.Postpone:            // amanare
            order.Date = ProposedDate?.Date ?? order.Date;
            order.Time = ProposedTime ?? order.Time;
            State = OrderConstraintStates.Applied;
            break;
        case OrderConstraintTypes.VolumeChange:        // modificare_volum
            order.RequestVolume = ProposedVolume.Value;
            State = OrderConstraintStates.Applied;
            break;
        case OrderConstraintTypes.Cancel:              // anulare: statusul cu codul AN
            order.StatusId = cancelledStatusId;
            State = OrderConstraintStates.Applied;
            break;
        case OrderConstraintTypes.Restriction:         // restrictie: rămâne activă
            order.Restrictions = string.IsNullOrWhiteSpace(order.Restrictions)
                ? Description : $"{order.Restrictions}; {Description}";
            State = OrderConstraintStates.Active;
            break;
        default:                                       // confirmare
            State = OrderConstraintStates.Applied;
            break;
    }
}
""", "OrderConstraint.cs → ApplyTo (fragment condensat; în cod sunt și validările: amânare fără dată, volum lipsă, status anulat lipsă). "
     "Reject trece Propusa → Respinsa. Resolve trece Activa → Rezolvata și scoate descrierea din câmpul Restricții al comenzii.")
say("„Regula care schimbă o comandă stă în entitate, nu în serviciu. De aceea o putem testa cu 10 teste xUnit fără bază de date "
    "și fără LLM.”")

h2("5.2 OrderConstraintsAppService.cs: Analyze și Apply")
p("Un ApplicationService ABP obișnuit, protejat cu permisiunea Orders (Default pentru citire și analiză, Edit pentru Aplică, "
  "Respinge, Rezolvă). ABP generează automat API-ul REST: /api/app/order-constraints, …/analyze, …/{id}/apply.")
code("""
public async Task<AnalyzeMessageOutput> Analyze(AnalyzeMessageInput input)
{
    var receivedAt = input.ReceivedAt ?? Clock.Now;
    var mode = input.Mode ?? _configuration["AgentService:Mode"] ?? "multi_agent";

    // 1. Contextul: comenzile de ieri până la +21 de zile, fără cele anulate (AN) sau finalizate (FZ)
    var from = receivedAt.Date.AddDays(-1);
    var to = receivedAt.Date.AddDays(21);
    var orders = await AsyncExecuter.ToListAsync(orderQuery.Where(o =>
        o.Date >= from && o.Date <= to &&
        (o.StatusFk == null || (o.StatusFk.Code != "AN" && o.StatusFk.Code != "FZ"))));

    // 2. Restricțiile încă active ale acestor comenzi
    var active = await _constraintRepository.GetListAsync(c =>
        c.State == OrderConstraintStates.Active && orderIds.Contains(c.OrderId.Value));

    // 3. Apelul către Python: JSON în snake_case, aceleași câmpuri ca în schemas.py
    var request = new AgentRequest(input.Message, receivedAt.ToString("yyyy-MM-ddTHH:mm"),
                                   orders.Select(o => new AgentOrder(...)).ToList(),
                                   active.Select(c => new AgentActiveConstraint(...)).ToList(), true);
    var url = $"{_configuration["AgentService:Url"]}/analyze?mode={mode}";
    var http = await _agentClient.PostAsJsonAsync(url, request, _snakeCase);
    var response = await http.Content.ReadFromJsonAsync<AgentResponse>(_snakeCase);

    // 4. Fiecare propunere devine o constrângere „Propusa”, legată de comandă dacă a fost găsită
    foreach (var p in response.Proposals)
    {
        var order = ordersByCode.GetValueOrDefault(p.OrderCode);
        var entity = new OrderConstraint
        {
            OrderId = order?.Id, OrderCode = p.OrderCode, Type = p.Type,
            State = OrderConstraintStates.Proposed,
            SourceMessage = input.Message, ReceivedAt = receivedAt, Evidence = p.Evidence,
            ProposedDate = ParseDate(p.NewDate, "yyyy-MM-dd"), ProposedTime = p.NewTime,
            ProposedVolume = p.NewVolume, Description = p.Description,
            ResolvesConstraintId = Guid.TryParse(p.ResolvesConstraintId, out var r) ? r : null,
            LastResponsibleMoment = ParseDate(p.LastResponsibleMoment, "yyyy-MM-ddTHH:mm"),
            Warnings = string.Join("\\n", p.Warnings), Mode = response.Mode,
        };
        await _constraintRepository.InsertAsync(entity, autoSave: true);
        output.Proposals.Add(ToDto(entity));
    }
    output.Success = true;  output.ReplyDraft = response.ReplyDraft;  // + apeluri, tokeni, latență
    return output;
}
""", "OrderConstraintsAppService.cs → Analyze (fragment condensat). Erorile de rețea sau timeout-ul (180 s) nu aruncă excepție: "
     "întorc Success = false și un mesaj clar („Serviciul de agenți nu răspunde. Porniți-l din python/agents.”).")
code("""
[Authorize(SmartConcretePermissions.Orders.Edit)]
public async Task<OrderConstraintDto> Apply(Guid id)
{
    var constraint = await _constraintRepository.GetAsync(id);
    var order = await _orderRepository.GetAsync(constraint.OrderId ?? Guid.Empty);

    Guid? cancelledStatusId = null;
    if (constraint.Type == OrderConstraintTypes.Cancel)
        cancelledStatusId = /* statusul de comandă cu Code == "AN" */;

    constraint.ApplyTo(order, cancelledStatusId);          // regula din entitate

    // O confirmare închide restricția activă pe care o rezolvă.
    if (constraint.Type == OrderConstraintTypes.Confirmation
        && constraint.ResolvesConstraintId != null)
    {
        var resolved = await _constraintRepository.FindAsync(constraint.ResolvesConstraintId.Value);
        if (resolved?.State == OrderConstraintStates.Active)
            resolved.Resolve(order);
    }
    await _orderRepository.UpdateAsync(order);
    await _constraintRepository.UpdateAsync(constraint, autoSave: true);
    await _hubContext.Clients.All.SendAsync("DatabaseUpdated");  // ecranul Comenzi se reîmprospătează
    return ToDto(constraint);
}
""", "OrderConstraintsAppService.cs → Apply. Reject și Resolve au aceeași formă: încarcă, apelează regula din entitate, salvează.")

h2("5.3 Infrastructura")
bullets([
    "<b>SmartConcreteDbContext.cs</b>: un DbSet nou, OrderConstraint. <b>Migrarea AddOrderConstraints</b> creează tabelul OrderConstraint "
    "cu cheie străină spre Order și index pe OrderId. Se aplică o singură dată (DbMigrator sau dotnet ef database update).",
    "<b>appsettings.json</b> → AgentService: Url (http://localhost:8000) și Mode (multi_agent). Serviciul Python poate rula pe altă mașină.",
    "<b>Permisiuni</b>: refolosim SmartConcrete.Orders (Default și Edit); nu am introdus permisiuni noi.",
    "<b>ro-RO.json</b>: etichete noi (Restricții etc.).",
])

# =====================================================================================
# 6. ANGULAR
# =====================================================================================
story.append(PageBreak())
h1("6. Codul Angular")
p("Un singur ecran, componentă standalone: sus caseta de mesaj, varianta (Multi-agent, Un singur apel LLM, Reguli) și butonul "
  "Analizează; în dreapta răspunsul propus pentru client și statistica (propuneri, apeluri LLM, tokeni, secunde); jos tabelul "
  "de constrângeri filtrat pe stare, cu Aplică / Respinge / Rezolvată.")
code("""
analyze() {
  this.analyzing = true;
  this.constraintService.analyze({ message: this.message, mode: this.mode }).subscribe({
    next: result => {
      this.analyzing = false;
      this.lastResult = result;                 // răspuns propus, apeluri LLM, tokeni, latență
      if (!result.success) { this.toaster.error(result.error); return; }
      this.stateFilter = 'Propusa';
      this.load();                              // reîncarcă tabelul cu propunerile noi
    },
    error: () => {
      this.analyzing = false;
      this.toaster.error('Analiza nu a primit răspuns. Verificați serviciul de agenți.');
    },
  });
}

apply(row: OrderConstraintDto) {
  const label = this.typeLabels[row.type] ?? row.type;
  this.confirmation.warn(`Aplicați „${label}” pe comanda ${row.orderCode}?`, 'Confirmare')
    .subscribe(status => {
      if (status === Confirmation.Status.confirm) {
        this.constraintService.apply(row.id).subscribe(() => {
          this.toaster.success('Comanda a fost actualizată.');
          this.load();
        });
      }
    });
}

// Aplică e activ doar dacă comanda a fost identificată și există valorile cerute de tip.
canApply(row: OrderConstraintDto): boolean {
  if (!row.orderId) return false;
  if (row.type === 'amanare') return !!row.proposedDate || !!row.proposedTime;
  if (row.type === 'modificare_volum') return (row.proposedVolume ?? 0) > 0;
  return true;
}
""", "order-constraint.component.ts (fragment). isLate colorează cu roșu termenul limită depășit.")
bullets([
    "<b>proxy/order-constraints/</b>: serviciul și DTO-urile generate de ABP (abp generate-proxy) din API-ul .NET; nu se scriu de mână.",
    "<b>app.routes.ts</b>: ruta /order-constraints, cu authGuard și permissionGuard pe SmartConcrete.Orders.",
    "<b>route.provider.ts</b>: intrarea „Mesaje clienți” în meniul din stânga, lângă Comenzi.",
    "<b>Ecranul Comenzi</b> afișează coloana Restricții, unde apare textul restricțiilor active.",
])

# =====================================================================================
# 7. TESTE ȘI EVALUARE
# =====================================================================================
h1("7. Testele și evaluarea: ce arătați ca dovadă")
table([
    ["Ce", "Unde", "Ce verifică"],
    ["10 teste xUnit", "Domain.Tests/OrderConstraints/OrderConstraint_Tests.cs",
     "Amânare cu și fără oră, volum (și volum lipsă → excepție), anulare cu și fără status, restricție care rămâne activă și apoi se rezolvă "
     "(inclusiv curățarea textului din comandă), aplicare dublă interzisă, comandă greșită sau lipsă"],
    ["6 teste pytest", "python/agents/tests/test_agents.py",
     "Cu LLM simulat (monkeypatch pe llm.parse): termen limită calculat, graful se oprește la mesaj irelevant, comandă inexistentă și citat "
     "inventat semnalate, termen depășit, Agentul 2 apelat doar cu constrângeri active, id inventat de model respins"],
], [2.6, 5.6, 8.8])
code("""
cd python\\agents
.venv\\Scripts\\python -m pytest tests            # 6 passed

cd MOPS.SmartConcrete
dotnet test test\\MOPS.SmartConcrete.Domain.Tests   # 10 teste OrderConstraint
""", "Rulează fără bază de date și fără cheie LLM; le puteți rula live la final.")

h2("Rezultatele evaluării (177 de mesaje, Qwen3.8-27B, effort low, temperatură 0)")
table([
    ["Variantă", "Mesaje", "Macro-F1 tip", "F1 constrângeri", "Cap-coadă", "Halucinații", "Apeluri LLM", "Latență"],
    ["Reguli + regex", "177", "0,602", "0,469", "39,0%", "0,7%", "0", "&lt; 1 ms"],
    ["Un apel LLM", "177", "0,994", "0,988", "97,7%", "0%", "1", "11,8 s"],
    ["Un apel LLM", "primele 20", "1,000", "1,000", "90%", "0%", "1", "11,1 s"],
    ["Multi-agent (3 agenți)", "primele 20", "1,000", "1,000", "90%", "0%", "~2", "11,0 s"],
], [2.9, 1.8, 1.9, 2.3, 2.1, 2.3, 1.6, 1.7])
table([
    ["Categorie de mesaje (acuratețe cap-coadă)", "Reguli", "Un apel LLM"],
    ["Mai multe schimbări într-un mesaj", "0%", "100%"],
    ["Constrângere activă de rezolvat", "15%", "100%"],
    ["Comandă fără cod (identificată după client / adresă)", "28,9%", "97,4%"],
    ["Scrise manual (grele)", "27,3%", "95,5%"],
    ["Dată relativă („marți”, „săptămâna viitoare”)", "50%", "90,9%"],
], [10.0, 3.5, 3.5])
table([
    ["Cele 4 greșeli ale LLM-ului", "Ce s-a întâmplat"],
    ["M008 „reprogramăm săptămâna viitoare, marți”", "corect 1 dec.; modelul a pus 8 dec."],
    ["M013 „mutați betonul Hidro de sâmbătă marți la 7:30”", "corect 1 dec.; modelul a pus 30 nov."],
    ["M157 „Betonul pentru Bd. Muncii îl mutăm pe luni” (2 comenzi la adresă)", "modelul a ales singur o comandă în loc de null → doar dispecerul o prinde (pasul 4 din demo)"],
    ["M025 „la ora 11 în loc de 11:00”", "etichetă greșită în generator; fără ea, 98,3%"],
], [8.5, 8.5])
warn("Spuneți limitele înainte să fie întrebați: (1) multi-agentul a fost evaluat doar pe 20 de mesaje, pentru că serverul LLM al "
     "facultății a căzut în timpul rulării; pe acele 20, un apel și 3 agenți dau același rezultat; (2) 155 din 177 mesaje sunt "
     "sintetice, mai regulate decât cele reale, de aceea raportăm separat subsetul scris manual; (3) efectul calendarului nu e demonstrat.")

# =====================================================================================
# 8. DEMO
# =====================================================================================
story.append(PageBreak())
h1("8. Scenariul de demo (aproximativ 6 minute)")
p("Un mesaj liber devine o propunere, dispecerul o aprobă, comanda se schimbă. Patru mesaje, de la simplu la greu; ultimul e un "
  "caz în care modelul greșește și aprobarea umană îl prinde. Dumneavoastră controlați aplicația; un coleg poate citi mesajele cu voce tare.")

h2("8.1 Planul prezentării și locul demo-ului")
table([
    ["Min.", "Partea", "De ce în această ordine"],
    ["0–2", "Problema și articolul: constrângeri ascunse în mesaje; cei 3 agenți; ce lipsește articolului (evaluare, om în buclă)", "Publicul trebuie să știe ce problemă rezolvăm înainte să vadă ecranul"],
    ["2–4", "Ce am construit: fluxul din §3 (o singură imagine), cele 5 îmbunătățiri", "Pregătește ce vor vedea în demo"],
    ["4–10", "Demo live (sau video), pașii 1–4", "Dovada că funcționează; pasul 4 justifică designul cu aprobare"],
    ["10–14", "Turul codului (§9) și testele rulate live", "După ce au văzut ecranul, codul răspunde la „cum merge?”"],
    ["14–16", "Evaluarea: tabelul 39% vs 97,7%, cele 4 greșeli, limitele", "Închideți cu cifre și onestitate"],
    ["16+", "Întrebări (§10)", ""],
], [1.3, 9.3, 6.4])

h2("8.2 Pregătirea, cu o zi înainte")
bullets([
    "Aplicați migrarea AddOrderConstraints (o singură dată). Verificați că există statusul de comandă cu codul <b>AN</b> (anulat).",
    "Rulați în SSMS <b>docs/demo_comenzi.sql</b>: creează clienții, adresele și comenzile DEMO-A, DEMO-B, DEMO-C, DEMO-D1/D2 cu status PA, "
    "la ziua rulării + 3…6 zile. Se poate rula oricând din nou (șterge întâi comenzile DEMO-*). Rulați-l și în ziua prezentării, ca să plecați de la zero.",
    "Porniți serviciul de agenți, apoi backend-ul .NET și aplicația Angular (npm start din folderul angular):",
])
code("""
cd python\\agents
$env:LLM_API_KEY = "<cheia de la facultate>"
.venv\\Scripts\\python -m uvicorn service:app --port 8000
""")
bullets([
    "Deschideți două taburi: <b>Comenzi</b> și <b>Mesaje clienți</b>. Lăsați varianta „Multi-agent (3 agenți)”.",
    "<b>Repetiție completă obligatorie</b> și <b>înregistrați-o</b> (Win + G sau OBS): serverul LLM al facultății a căzut o dată în timpul "
    "evaluării. Tema acceptă demo live sau video.",
])
table([
    ["Comandă", "Client", "Adresă", "Zi", "Oră", "Volum", "Rol în demo"],
    ["DEMO-A", "Beta Construct", "Str. Morilor 7", "+3", "10:30", "36 mc", "Pasul 1: amânare"],
    ["DEMO-B", "Gama Instal", "Bd. Industriilor 45", "+5", "07:00", "42 mc", "Pasul 2: oră + volum"],
    ["DEMO-C", "Delta Imobiliare", "Str. Lalelelor 3", "+4", "09:00", "60 mc", "Pasul 3: restricție, confirmare"],
    ["DEMO-D1, D2", "Alfa Residence", "Str. Fabricii 12", "+3, +6", "08:30", "30 mc", "Pasul 4: ambiguitate"],
], [2.3, 2.7, 3.0, 1.3, 1.2, 1.6, 4.9])
small("Doar comenzile dintre ieri și +21 de zile, neanulate și nefinalizate, sunt trimise agenților. Scriptul afișează la final mesajele de mai jos cu codurile completate.")

h2("8.3 Cu 15 minute înainte")
code("""
curl https://api.llm.acc.unibuc.ro/v1/models -H "Authorization: Bearer $env:LLM_API_KEY"
""", "Apoi analizați un mesaj de probă în aplicație. Dacă nu primiți propuneri în 30 de secunde, treceți pe video.")

h2("8.4 Pașii")
p("Analiza durează 10–20 de secunde: folosiți timpul ca să explicați ce se întâmplă (Agentul 1 citește, Agentul 2 verifică, Agentul 3 calculează).")
table([
    ["Pas", "Mesajul (citit de coleg)", "Ce trebuie să apară", "Acțiunea", "Ce spuneți"],
    ["1 · Amânare simplă (1 min)",
     "Bună ziua, vă rog să mutați comanda [A] cu o zi mai târziu, la ora 9.",
     "O propunere Amânare pe [A]: data = ziua comenzii + 1, ora 09:00, termen limită = cu 24 h înainte, citatul din mesaj. În dreapta, răspunsul propus.",
     "Aplică → confirmați. În tabul Comenzi, [A] are data și ora noi.",
     "„Agentul 1 a extras, agentul 2 a verificat că [A] există și că citatul e în mesaj, agentul 3 a calculat termenul limită. Comanda se schimbă doar după ce aprob eu.”"],
    ["2 · Două schimbări, fără diacritice (1 min)",
     "Va rog frumos [B] la ora 9 nu la 7, si 45 mc.",
     "Două propuneri pe [B]: Amânare (aceeași zi, 09:00) și Modificare volum (45 mc).",
     "Aplicați-le pe amândouă.",
     "„Regulile prind o singură schimbare pe mesaj: la mesajele cu mai multe schimbări au avut 0%. LLM-ul le-a prins pe toate.”"],
    ["3a · Restricție (45 s)",
     "La [C] nu turnați până nu se face recepția la armătură, vă sunăm noi.",
     "O propunere Restricție pe [C].",
     "Aplică. Starea devine Activa (filtrul „Active”); în Comenzi, textul apare la Restricții pentru [C].",
     "„O restricție nu are dată: rămâne activă pe comandă până vine mesajul care o rezolvă.”"],
    ["3b · Confirmare (45 s)",
     "Pentru [C]: s-a făcut recepția armăturii, puteți veni cum era stabilit.",
     "O propunere Confirmare pe [C] care rezolvă restricția activă. În dreapta: 3 apeluri LLM în loc de 2 (acum a rulat și Agentul 2).",
     "Aplică. Restricția trece în Rezolvata și dispare din câmpul Restricții.",
     "„Exact ideea din articol: constrângerea stă în obiectul afectat până la rezolvare.”"],
    ["4 · Ambiguitate (1 min)",
     "Alfa Residence aici. Betonul pentru Str. Fabricii 12 îl mutăm pe luni.",
     "Fie Amânare cu „Comandă neidentificată” și Aplică dezactivat (corect), fie modelul alege singur una din cele două comenzi (ca în evaluare, M157).",
     "Dacă a ales o comandă: Respinge.",
     "„Clientul are două comenzi la aceeași adresă. Comanda aleasă există, deci verificările automate nu au ce prinde. Singura protecție e dispecerul. "
     "Asta e diferența principală față de articol, unde planul se modifică automat.”"],
    ["Final (30 s)", "", "Filtrul Toate: toate propunerile, cu starea, mesajul sursă și citatul exact.", "",
     "„Pentru fiecare modificare a unei comenzi știm din ce mesaj vine și cine a aprobat-o.”"],
], [2.2, 3.4, 4.0, 3.0, 4.4])

h2("8.5 Dacă ceva nu merge")
table([
    ["Problemă", "Ce faceți"],
    ["„Serviciul de agenți nu răspunde”", "Serviciul Python nu e pornit: porniți-l (8.2)"],
    ["„Lipsește cheia API” / 503", "LLM_API_KEY nu e setată în terminalul serviciului Python"],
    ["Analiza durează peste 30 de secunde", "Serverul facultății e lent sau căzut: treceți pe video"],
    ["Modelul nu găsește comanda", "Comanda nu e în fereastra de ieri până la +21 de zile sau e anulată. La comenzile DEMO: sunt din repetiția anterioară; rulați din nou demo_comenzi.sql"],
    ["Eroare la Aplică pe anulare", "Lipsește statusul cu codul AN"],
    ["Modelul răspunde altfel decât aici", "E un model probabilistic; descrieți ce vedeți și treceți mai departe"],
], [6.0, 11.0])
small("Varianta „Reguli (fără LLM)” merge fără server, dar prinde doar mesaje simple. O puteți arăta ca să ilustrați de ce e nevoie de LLM (de exemplu pasul 2 dă o singură propunere).")

# =====================================================================================
# 9. TURUL CODULUI
# =====================================================================================
story.append(PageBreak())
h1("9. Turul codului (4 minute, după demo)")
p("Pregătiți cele cinci fișiere deschise în taburi, în ordinea de mai jos, cu fontul mărit. Căutați funcțiile cu Ctrl+F, nu "
  "după numărul liniei.")
table([
    ["#", "Fișier → funcție", "Ce arătați și ce spuneți"],
    ["1", "agents.py → build_graph", "„Cei 3 agenți din articol, ca noduri într-un graf LangGraph cu stare comună. Muchia condiționată oprește graful la mesaje irelevante.”"],
    ["2", "schemas.py → ExtractedConstraint", "„Modelul nu răspunde în text liber, ci pe această schemă: tip, comandă, dată, oră, volum, descriere, citat. extra=forbid: nu poate adăuga nimic.”"],
    ["3", "agents.py → ground și plan", "„Adăugat de noi față de articol: tot ce spune modelul se verifică pe datele reale, fără LLM. Aici se calculează și termenul limită, livrarea minus 24 de ore.”"],
    ["4", "OrderConstraintsAppService.cs → Analyze; OrderConstraint.cs → ApplyTo", "„Backend-ul trimite doar comenzile din fereastra de 21 de zile. Comanda se schimbă doar în ApplyTo, adică doar când dispecerul aprobă.”"],
    ["5", "eval/evaluate.py → score", "„177 de mesaje etichetate; aici se calculează precizia, recall-ul, F1 și acuratețea cap-coadă pentru fiecare variantă.”"],
], [0.7, 5.3, 11.0])
p("Încheiați rulând live testele (comenzile din §7): 16 din 16 trec fără bază de date și fără LLM.")

# =====================================================================================
# 10. ÎNTREBĂRI
# =====================================================================================
h1("10. Întrebări probabile, răspunsuri scurte")
QA = [
    ("De ce nu GPT-4, ca în articol?",
     "Am folosit resursa facultății: Qwen3.8-27B, open-source, pe vLLM, prin API compatibil OpenAI. Context de 262.144 tokeni față de 8.000, "
     "fără cost per token. Rezultatele arată că e suficient pentru extragere."),
    ("Dacă LLM-ul are 97,7%, de ce mai e nevoie de om?",
     "2,3% din 177 sunt 4 mesaje; la sute de mesaje pe săptămână ar fi comenzi greșite, adică camioane trimise degeaba. M157 e o greșeală "
     "pe care verificările automate nu o pot prinde. Aprobarea durează două secunde."),
    ("Dacă 3 agenți dau același rezultat ca un apel, de ce îi păstrați?",
     "Pentru roluri testabile separat, pentru gestiunea constrângerilor active și pentru cost: Agentul 2 e apelat doar când există constrângeri "
     "active. Nu am demonstrat un câștig de acuratețe și o spunem deschis; articolul nu a comparat deloc."),
    ("Ce înseamnă „0 halucinații”?",
     "Nicio propunere cu o comandă inexistentă sau cu o valoare care nu reiese din mesaj. Ajută schema JSON strictă și faptul că codurile "
     "comenzilor sunt în context."),
    ("De ce 24 de ore pentru momentul limită?",
     "Timpul de care are nevoie stația pentru producție, camioane și pompă. E un parametru (PLAN_LEAD_HOURS), configurabil."),
    ("Ce se întâmplă când serverul LLM cade?",
     "Am trăit-o în evaluare. Aplicația arată o eroare după cel mult 60 de secunde, iar dispecerul poate trece pe varianta cu reguli. "
     "Pentru producție: acest fallback plus un al doilea endpoint."),
    ("De ce temperatură 0 și effort low?",
     "Temperatura 0 face evaluarea reproductibilă. Effort low pentru că sarcina e extragere, nu raționament lung, și latența contează."),
    ("Cum tratați datele relative („marți”, „săptămâna viitoare”)?",
     "Modelul primește momentul primirii cu ziua săptămânii și un calendar pe 14 zile. Efectul nu e demonstrat: 2 din 4 erori sunt tot date "
     "relative. Rămâne punctul slab."),
    ("Setul de date e realist?",
     "155 de mesaje sunt generate din șabloane cu seed fix, 22 sunt scrise manual. Limita: cele sintetice sunt mai regulate. De aceea "
     "raportăm separat subsetul greu (95,5%). Pasul următor: mesaje reale, anonimizate."),
    ("Unde e cheia API?",
     "Într-o variabilă de mediu a terminalului în care rulează serviciul Python. Nu e în cod și nu e în git."),
]
for q, a in QA:
    story.append(KeepTogether([Paragraph(f"<b>{q}</b>", S["p"]), Paragraph(a, S["bullet"])]))

# =====================================================================================
# 11. PE DE ROST
# =====================================================================================
h1("11. Ce trebuie să știți pe de rost")
bullets([
    "Articolul: Zhao, Kuang și Kim, 2025, IGLC33. Trei agenți LLM (limbaj natural, constrângeri, plan) în LangGraph; validare pe un scenariu, fără metrici.",
    "Cele șase tipuri: amânare, modificare volum, anulare, restricție, confirmare, irelevant. Cele cinci stări: Propusă, Activă, Aplicată, Respinsă, Rezolvată.",
    "Fluxul: Angular → .NET (comenzi de ieri până la +21 de zile + restricții active) → Python (extract → review → plan) → propuneri salvate „Propusă” → Aplică.",
    "Agentul 1 = LLM mereu. Agentul 2 = verificări în cod + LLM doar dacă există constrângeri active. Agentul 3 = termen limită în cod + LLM pentru răspuns.",
    "Verificările din ground: comandă inexistentă, comandă neidentificată, citat care nu apare în mesaj, dată în trecut, volum nepozitiv; plus id inventat în review.",
    "Momentul limită = livrarea − 24 h (PLAN_LEAD_HOURS); la anulare contează ora inițială.",
    "Model: Qwen3.8-27B pe serverul facultății, temperatură 0, effort low, JSON pe schemă strictă, fără reîncercări, timeout 60 s.",
    "Evaluare: 177 de mesaje (155 sintetice + 22 manuale), 12 comenzi fictive. Reguli 39,0% vs un apel LLM 97,7% cap-coadă, 0 halucinații, ~2.600 tokeni și ~12 s pe mesaj.",
    "Limite: multi-agent doar pe 20 de mesaje (server căzut), set sintetic, calendar nedemonstrat, o singură rulare.",
    "Teste: 10 xUnit pe ApplyTo/Reject/Resolve + 6 pytest cu LLM simulat. Toate trec fără bază de date și fără LLM.",
])

doc = SimpleDocTemplate(OUT, pagesize=A4, leftMargin=2 * cm, rightMargin=2 * cm, topMargin=1.8 * cm, bottomMargin=1.8 * cm,
                        title="Explicațiile codului și scenariul de demo – SmartConcrete, agenți LLM",
                        author="Echipa SmartConcrete")
doc.build(story, onFirstPage=footer, onLaterPages=footer)
print("scris", OUT)
