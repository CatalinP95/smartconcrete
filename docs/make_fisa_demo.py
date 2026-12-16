"""Generează fișa prezentatorului pentru demo-ul live (PDF): scenarii, dovezi, codul de arătat, ce faci dacă nu merge.

Rulare (are nevoie de reportlab și de fonturile Arial/Consolas din Windows):
  python docs/make_fisa_demo.py docs/Fisa_demo.pdf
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

OUT = sys.argv[1] if len(sys.argv) > 1 else "docs/Fisa_demo.pdf"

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
    "subtitle": ParagraphStyle("subtitle", parent=base, fontSize=12, leading=17, textColor=MUTED, spaceAfter=14),
    "h1": ParagraphStyle("h1", parent=base, fontName="Arial-Bold", fontSize=15, leading=20, spaceBefore=12, spaceAfter=6, textColor=ACCENT, keepWithNext=1),
    "h2": ParagraphStyle("h2", parent=base, fontName="Arial-Bold", fontSize=11.5, leading=16, spaceBefore=8, spaceAfter=4, keepWithNext=1),
    "p": base,
    "small": ParagraphStyle("small", parent=base, fontSize=8.5, leading=12, textColor=MUTED),
    "bullet": ParagraphStyle("bullet", parent=base, leftIndent=12, bulletIndent=2, spaceAfter=3),
    "cell": ParagraphStyle("cell", parent=base, fontSize=8.8, leading=11.5, spaceAfter=0),
    "cellb": ParagraphStyle("cellb", parent=base, fontName="Arial-Bold", fontSize=8.8, leading=11.5, spaceAfter=0),
    "code": ParagraphStyle("code", parent=base, fontName="Consolas", fontSize=7.8, leading=10, spaceAfter=0),
    "codecap": ParagraphStyle("codecap", parent=base, fontName="Arial-Italic", fontSize=8.5, leading=11, textColor=MUTED, spaceBefore=2, spaceAfter=8),
    "box": ParagraphStyle("box", parent=base, fontSize=9.5, leading=13.5, spaceAfter=0),
}

story = []
W = 17.0


def p(t): story.append(Paragraph(t, S["p"]))
def small(t): story.append(Paragraph(t, S["small"]))
def h1(t): story.append(Paragraph(t, S["h1"]))
def h2(t): story.append(Paragraph(t, S["h2"]))
def sp(h=6): story.append(Spacer(1, h))


def bullets(items):
    for it in items:
        story.append(Paragraph(it, S["bullet"], bulletText="•"))
    sp(2)


def code(text, caption=None):
    pre = Preformatted(text.strip("\n"), S["code"])
    t = Table([[pre]], colWidths=[W * cm])
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, -1), CODE_BG), ("BOX", (0, 0), (-1, -1), 0.5, LINE),
        ("LEFTPADDING", (0, 0), (-1, -1), 8), ("RIGHTPADDING", (0, 0), (-1, -1), 8),
        ("TOPPADDING", (0, 0), (-1, -1), 6), ("BOTTOMPADDING", (0, 0), (-1, -1), 6),
    ]))
    items = [t, Paragraph(caption, S["codecap"]) if caption else Spacer(1, 8)]
    story.append(KeepTogether(items))


def table(rows, widths, zebra=True):
    data = [[Paragraph(c, S["cellb"] if i == 0 else S["cell"]) for c in row] for i, row in enumerate(rows)]
    t = Table(data, colWidths=[w * cm for w in widths], repeatRows=1)
    style = [
        ("BACKGROUND", (0, 0), (-1, 0), HEAD), ("LINEBELOW", (0, 0), (-1, 0), 0.8, ACCENT),
        ("LINEBELOW", (0, 1), (-1, -1), 0.3, LINE), ("VALIGN", (0, 0), (-1, -1), "TOP"),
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


def say(text): box("Ce spui", text, SAY_BG)
def note(text): box("De reținut", text, NOTE_BG)
def warn(text): box("Atenție", text, WARN_BG)


def footer(canvas, doc):
    canvas.saveState()
    canvas.setFont("Arial", 8)
    canvas.setFillColor(MUTED)
    canvas.drawString(2 * cm, 1.2 * cm, "Fișa prezentatorului · demo-ul live SmartConcrete · agenți LLM (Zhao et al., 2025)")
    canvas.drawRightString(A4[0] - 2 * cm, 1.2 * cm, f"pagina {doc.page}")
    canvas.restoreState()


# =====================================================================================
story.append(Paragraph("Fișa prezentatorului: demo-ul live", S["title"]))
story.append(Paragraph("Colegii prezintă teoria și cifrele din PDF. Tu arăți că funcționează: ce arăți, în ce ordine, ce spui, "
                       "ce faci dacă nu merge, și ce arăți din cod.", S["subtitle"]))

h1("1. Rolul tău, în 60 de secunde")
table([
    ["Moment", "Ce faci", "Durată"],
    ["Preluare", "După slide-ul „Ce am construit” al colegilor: „Hai să vedem cum merge live.” Browserul e deja pe Mesaje clienți.", "10 s"],
    ["Scenariul principal (§3)", "Patru mesaje: amânare, două schimbări, restricție apoi confirmare, ambiguitate. După mesajul 2, aceeași cerere cu „Reguli (fără LLM)”.", "6–7 min"],
    ["„Cum a ieșit” (§4)", "Testele rulate live (16 trec în câteva secunde), evaluarea cu reguli rulată live (1 s, 39%), pagina /docs a serviciului.", "3 min"],
    ["Codul (§6)", "Cinci opriri, în ordinea în care au apărut lucrurile pe ecran. Fără să citești codul: spui ce face.", "3–4 min"],
    ["Predare", "„Cifrele complete și limitele le prezintă colegii.” Sau treci direct la întrebări.", "10 s"],
], [3.4, 11.6, 2.0])
note("Dacă timpul se scurtează, tai în ordinea asta: (1) opririle 4–5 din cod, (2) evaluarea live, (3) pasul 3b. Nu tăia niciodată "
     "pasul 4 (ambiguitatea) și comparația cu „Reguli” de la pasul 2: ele arată de ce e nevoie de om și de ce e nevoie de LLM.")

# =====================================================================================
h1("2. Cum pregătești ecranul (ca să iasă bine)")
table([
    ["Fereastră", "Ce conține", "Setări"],
    ["Browser (Chrome)", "Taburi în ordinea asta: 1 Mesaje clienți, 2 Comenzi (cu „DEMO” scris în caseta de căutare), "
                         "3 http://localhost:8000/docs, 4 http://localhost:22745/swagger (opțional)",
     "Zoom 110–125%. Fără bara de favorite. Fereastra maximizată"],
    ["Terminal A", "Serviciul Python (uvicorn). Rămâne vizibil: la fiecare „Analizează” apare linia POST /analyze",
     "Font mare. Îl poți pune în dreapta browserului (70/30) sau îl aduci cu Alt+Tab"],
    ["Terminal B", "Pentru teste și evaluare, deja în folderul python\\agents; un al doilea în MOPS.SmartConcrete pentru dotnet test",
     "Comenzile rulate o dată dimineața, ca să fie build-ul cald și istoricul în terminal"],
    ["VS Code", "Cele cinci fișiere din §6 deschise în taburi, în ordine. Nimic altceva deschis",
     "Font 16+, minimap oprit, Zen mode (Ctrl+K Z) când treci la cod"],
    ["Notepad", "docs/demo_mesaje.txt: mesajele gata de copiat", "Nu tasta mesajele live; lipește-le"],
], [2.6, 8.6, 5.8])
bullets([
    "<b>Spune ce urmează să faci înainte să dai click</b> („Lipesc mesajul clientului și apăs Analizează”). Publicul urmărește mai ușor.",
    "<b>Cele 10–20 de secunde de așteptare sunt ale tale</b>: povestești ce se întâmplă în spate (§3, coloana „Ce spui”). Nu sta în tăcere, nu te scuza pentru timp.",
    "<b>Resetare curată</b>: rulează docs/demo_comenzi.sql cu 5 minute înainte (șterge propunerile vechi DEMO-* și recreează comenzile la ziua de azi + 3…6).",
    "<b>Notificări oprite</b> (Focus assist), Teams/WhatsApp închise, laptop în priză, video-ul de rezervă deschis într-un tab sau pe desktop.",
    "<b>Video-ul de rezervă</b>: înregistrezi repetiția completă (Win + G). Dacă serverul LLM nu răspunde în ziua prezentării, rulezi video-ul și comentezi peste el. Tema acceptă demo live sau video.",
])
code("""
# cu 60 de minute înainte (ordinea contează)
cd python\\agents
$env:LLM_API_KEY = "<cheia de la facultate>"
.venv\\Scripts\\python -m uvicorn service:app --port 8000        # Terminal A
# apoi MOPS.SmartConcrete.HttpApi.Host (Visual Studio / dotnet run) și, din folderul angular: npm start

# cu 15 minute înainte: serverul LLM răspunde?
curl https://api.llm.acc.unibuc.ro/v1/models -H "Authorization: Bearer $env:LLM_API_KEY"
# apoi mesajul de probă [P] din demo_mesaje.txt în aplicație; dacă nu vin propuneri în 30 s -> video
# apoi rulezi din nou docs/demo_comenzi.sql, ca să pleci de la zero (SSMS sau, din folderul smartconcrete):
$sqlcmd = "C:\\Program Files\\Microsoft SQL Server\\Client SDK\\ODBC\\170\\Tools\\Binn\\sqlcmd.exe"
& $sqlcmd -S "localhost\\MSSQLSERVERDEV" -d SmartConcrete -E -f 65001 -i docs\\demo_comenzi.sql
""", "Terminalele rămân deschise toată prezentarea. Dacă închizi terminalul A, serviciul moare și aplicația arată „Serviciul de agenți nu răspunde”.")

# =====================================================================================
h1("3. Scenariul principal (6–7 minute)")
p("Firul: un mesaj liber devine o propunere, tu o aprobi, comanda se schimbă. Mesajele cresc în dificultate; ultimul e un caz în "
  "care modelul poate greși și aprobarea ta îl prinde. În Terminal A, la fiecare analiză apare o linie ca aceasta:")
code('INFO:     127.0.0.1:52331 - "POST /analyze?mode=multi_agent HTTP/1.1" 200 OK',
     "Poți arăta linia o dată, la pasul 1: „aici a ajuns cererea în serviciul Python”.")
table([
    ["Pas", "Ce faci", "Ce trebuie să apară", "Ce spui (în timpul așteptării și după)"],
    ["1 · Amânare simplă<br/>(1,5 min)",
     "Lipești [1], apeși <b>Analizează</b>. Când apare propunerea: <b>Aplică</b> → confirmi. Treci pe tabul <b>Comenzi</b>.",
     "O propunere <b>Amânare</b> pe DEMO-A: data = ziua comenzii + 1, ora 09:00, termen limită cu 24 h înainte, citatul din mesaj. "
     "Dreapta: răspunsul propus pentru client și „1 propuneri · 2 apeluri LLM · … tokeni · ~12 s”. În Comenzi, DEMO-A are data și ora noi.",
     "În așteptare: „Backend-ul a trimis serviciului Python mesajul și cele cinci comenzi deschise din următoarele trei săptămâni. Agentul 1 citește mesajul, agentul 2 verifică propunerea pe comenzile reale, agentul 3 calculează până când trebuie confirmat.” "
     "După: „Comanda se schimbă doar după ce aprob eu. Dreapta: răspunsul pe care l-aș trimite clientului, cu un click pe Copiază.”"],
    ["2 · Două schimbări, fără diacritice<br/>(1,5 min)",
     "Lipești [2], Analizează. Aplici ambele propuneri. Apoi <b>comparația</b>: alegi „Reguli (fără LLM)”, lipești din nou [2], Analizează. Revii pe „Multi-agent”.",
     "Două propuneri pe DEMO-B: <b>Amânare</b> (aceeași zi, 09:00) și <b>Modificare volum</b> (45 mc). Cu „Reguli”: răspuns instant și mesajul „Mesajul nu afectează nicio comandă”.",
     "„Un singur mesaj, două schimbări, fără diacritice. Varianta cu reguli, pe care am construit-o ca referință, nu înțelege nimic din el: nu are cuvintele-cheie. În evaluare, la mesajele cu mai multe schimbări regulile au avut 0%, LLM-ul 100%.”"],
    ["3a · Restricție<br/>(45 s)",
     "Lipești [3a], Analizează, <b>Aplică</b>. Filtrul <b>Active</b>. Tab Comenzi: coloana Restricții.",
     "O propunere <b>Restricție</b> pe DEMO-C. După Aplică starea e <b>Activa</b>; în Comenzi, textul apare la Restricții pentru DEMO-C.",
     "„O restricție nu are dată și nu modifică programarea: rămâne activă pe comandă până vine mesajul care o rezolvă. Exact ideea din articol: constrângerea stă în obiectul afectat.”"],
    ["3b · Confirmare<br/>(45 s)",
     "Lipești [3b], Analizează. Arăți „3 apeluri LLM”. <b>Aplică</b>. Filtrul <b>Rezolvate</b>; tab Comenzi.",
     "O propunere <b>Confirmare</b> pe DEMO-C. Dreapta: <b>3 apeluri LLM</b> (la pașii anteriori erau 2). După Aplică, restricția e <b>Rezolvata</b> și a dispărut din câmpul Restricții.",
     "„Acum sunt trei apeluri, nu două: agentul 2 a fost chemat pentru că DEMO-C avea o restricție activă și a decis că mesajul o rezolvă. Când nu există restricții active, nu îl chemăm: costă mai puțin.”"],
    ["4 · Ambiguitate<br/>(1 min)",
     "Lipești [4], Analizează. Dacă propunerea are o comandă aleasă: <b>Respinge</b>.",
     "Fie <b>Amânare</b> cu „Comandă neidentificată” și Aplică dezactivat (varianta corectă), fie modelul alege singur DEMO-D1 sau DEMO-D2 (așa a făcut în evaluare la mesajul M157).",
     "„Alfa Residence are două comenzi la aceeași adresă. Dacă modelul alege una, verificările automate nu au ce prinde: comanda există. Singura protecție e dispecerul. Asta e diferența principală față de articol, unde planul se modifică automat.”"],
    ["Final<br/>(30 s)",
     "Filtrul <b>Toate</b>.",
     "Toate propunerile, cu starea, mesajul sursă, citatul exact, varianta și termenul limită.",
     "„Pentru fiecare modificare a unei comenzi știm din ce mesaj vine, ce a citat modelul și cine a aprobat. Asta e transparența pe care articolul o promite, dar nu o măsoară.”"],
], [2.4, 3.8, 4.6, 6.2])
warn("Modelul e probabilistic: la pasul 4 (și rar la ceilalți) poate răspunde altfel decât aici. Nu te contrazice cu ecranul: descrii "
     "ce vezi („uite, de data asta a lăsat comanda neidentificată, cum cere instrucțiunea”) și treci mai departe. Ambele variante îți "
     "susțin ideea.")

# =====================================================================================
story.append(PageBreak())
h1("4. „Cum a ieșit”: dovezile live (3 minute)")
p("După scenariu, publicul a văzut că merge pe patru mesaje. Aici arăți că nu e noroc: teste automate, evaluare pe 177 de mesaje, "
  "contract clar între servicii. Totul rulează în câteva secunde, fără cheie LLM.")
h2("4.1 Testele (Terminal B)")
code("""
cd python\\agents
.venv\\Scripts\\python -m pytest tests
#  ......                                                    [100%]
#  6 passed in 0.7s

cd MOPS.SmartConcrete
dotnet test test\\MOPS.SmartConcrete.Domain.Tests --filter OrderConstraint --nologo
#  Test summary: total: 10, failed: 0, succeeded: 10, skipped: 0, duration: 0.7s
""", "Verificat pe 14.12.2026: ~7 secunde cu build-ul cald. Fără -v q: în PowerShell, cu quiet, nu se afișează nimic. Prima rulare a zilei poate dura 1–2 minute: rulează comenzile dimineața.")
say("„Șase teste Python cu LLM-ul simulat verifică graful și verificările deterministe; zece teste .NET verifică regulile care schimbă "
    "comanda. Rulează fără bază de date și fără LLM, deci le putem rula oricând, inclusiv acum.”")

h2("4.2 Evaluarea cu reguli, live (Terminal B)")
code("""
cd python\\agents
.venv\\Scripts\\python eval\\evaluate.py --modes regex
#  177 mesaje, model Qwen3.8-27B, effort low, 1 rulări
#  | Variantă | Macro-F1 tip | F1 constrângeri | Cap-coadă | Halucinații | ...
#  | regex    | 0.602        | 0.469           | 0.390     | 0.007       | ...
""", "Rulează într-o secundă și scrie un fișier nou în eval/results/ (nu deranjează). Cifrele LLM-ului nu se rulează live: 177 de mesaje "
     "ar dura 10 minute; sunt salvate în eval/results/single_agent_*.json și în tabelul colegilor.")
say("„Același script, pe aceleași 177 de mesaje etichetate, a dat 39% corect cap-coadă pentru reguli și 97,7% pentru LLM, cu zero "
    "halucinații. Rezultatele sunt salvate, fișier cu fișier, cu predicția pentru fiecare mesaj.”")
p("<b>Opțional, dacă serverul LLM e rapid în ziua aia</b> (testezi la repetiție): "
  "<font face='Consolas'>eval\\evaluate.py --modes single_agent --limit 5</font> rulează 5 mesaje în 20–40 de secunde și afișează "
  "aceeași linie de tabel pentru LLM. Nu-l porni dacă la pasul 1 analiza a durat peste 20 de secunde.")

h2("4.3 Contractul dintre servicii (tab 3)")
bullets([
    "<b>http://localhost:8000/docs</b>: pagina generată de FastAPI. Deschizi <b>POST /analyze</b> și arăți schema cererii (mesaj, moment, comenzi, "
    "constrângeri active) și a răspunsului (propuneri, răspuns propus, apeluri, tokeni, latență). Spui: „.NET trimite exact asta; Python întoarce exact asta.”",
    "<b>GET /health</b> (apasă Try it out → Execute): arată endpoint-ul și modelul folosit. Spui: „modelul e Qwen3.8-27B, open-source, pe serverul facultății.”",
    "Opțional, tab 4, <b>Swagger-ul .NET</b>: grupul order-constraints cu analyze, apply, reject, resolve. Spui: „API-ul e generat automat de ABP din serviciul de aplicație.”",
])

# =====================================================================================
h1("5. Scenarii de rezervă și opționale")
p("Le folosești dacă rămâne timp, dacă vine o întrebare la care răspund direct, sau dacă un pas din scenariul principal nu merge. "
  "Mesajele sunt în demo_mesaje.txt, secțiunea „De rezervă”.")
table([
    ["Scenariu", "Mesaj", "Ce apare", "Când îl folosești"],
    ["R1 · Mesaj irelevant", "Mulțumim pentru livrarea de ieri, totul a fost în regulă!",
     "Nicio propunere; „Mesajul nu afectează nicio comandă”; 1 apel LLM (graful s-a oprit după agentul 1).",
     "La întrebarea „ce faceți cu mesajele care nu cer nimic?” sau ca să arăți muchia condiționată din graf."],
    ["R2 · Anulare", "Anulăm DEMO-B, nu mai turnăm săptămâna asta.",
     "Propunere <b>Anulare</b>; după Aplică, în Comenzi statusul DEMO-B devine anulat.",
     "Dacă vrei un al cincilea tip pe ecran. Cere statusul cu codul AN: verifică la repetiție."],
    ["R3 · Termen depășit", "Betonul de mâine pentru DEMO-E îl mutăm la ora 7. (creezi înainte, manual, DEMO-E pentru mâine la 08:00)",
     "Propunere cu avertismentul „Momentul limită a trecut: confirmați imediat” și termenul limită <b>cu roșu</b>.",
     "La întrebarea despre Last Responsible Moment: livrarea minus 24 h e deja în trecut."],
    ["R4 · Un singur apel LLM", "Mesajul [1], cu varianta „Un singur apel LLM”",
     "Aceeași propunere, cu 1 apel LLM în loc de 2.",
     "La întrebarea „de ce trei agenți?”: „pe setul nostru nu am demonstrat un câștig de acuratețe; o spunem deschis”."],
    ["R5 · Reguli pe confirmare", "Mesajul [3b], cu varianta „Reguli”",
     "Regulile propun o <b>Restricție</b> nouă (văd cuvântul „armătură”), nu o confirmare.",
     "Ca să arăți de ce regulile nu ajung: cuvântul-cheie nu înțelege sensul."],
    ["Propunerea de la pasul 1 are „Comandă neidentificată” și răspunsul spune că nu găsește comanda", "—",
     "Comenzile DEMO din bază sunt din repetiția anterioară, deci în trecut: agenții au primit o listă goală (așa s-a întâmplat pe 14.12).",
     "Rulezi din nou demo_comenzi.sql (recreează comenzile la ziua de azi + 3…6 și șterge propunerile vechi), apoi reiei pasul 1. Mesajul de probă [P] cu 15 minute înainte prinde exact cazul ăsta."],
    ["Serverul LLM nu răspunde", "—",
     "„Serviciul de agenți a răspuns 503…” sau așteptare peste 30 s.",
     "Treci pe video. Alternativ: arăți pașii 1 și 3a cu „Reguli” (merg fără server) și spui că restul e în video."],
], [2.8, 4.2, 4.8, 5.2])

# =====================================================================================
h1("6. Codul: ce arăți și ce spui (3–4 minute)")
p("Arăți codul după demo, nu înainte: odată ce au văzut ecranul, fiecare fișier răspunde la „cum a făcut asta?”. Nu citești codul; "
  "pui cursorul pe funcție și spui ce face, în două propoziții. Găsești funcțiile cu Ctrl+F.")
table([
    ["#", "Fișier → Ctrl+F", "Ce arăți", "Ce spui"],
    ["1", "agents.py → <b>def build_graph</b>",
     "Cele trei add_node, muchia condiționată, GRAPH = build_graph().",
     "„Cei trei agenți din articol sunt trei noduri într-un graf LangGraph cu stare comună. Muchia condiționată oprește graful după agentul 1 când mesajul nu cere nimic: ați văzut asta la mesajul irelevant.”"],
    ["2", "schemas.py → <b>class ExtractedConstraint</b>",
     "Câmpurile și extra=forbid. Scroll scurt în sus la ConstraintType, cele șase tipuri.",
     "„Modelul nu răspunde în text liber. Serverul îl constrânge la această schemă JSON și Pydantic o validează. Câmpul evidence e citatul pe care l-ați văzut în tabel.”"],
    ["3", "agents.py → <b>def ground</b>, apoi <b>def plan</b>",
     "Lista de avertismente din ground; în plan, linia care scade PLAN_LEAD_HOURS (24 h) din ora livrării.",
     "„Partea pe care am adăugat-o față de articol: tot ce spune modelul se confruntă cu datele reale, fără LLM. Avertismentul «Comandă neidentificată» de la pasul 4 vine de aici. Termenul limită e livrarea minus 24 de ore, calculat în cod, nu de model.”"],
    ["4", "OrderConstraint.cs → <b>ApplyTo</b>",
     "Switch-ul pe tip; cazul Restriction care lasă starea Activa.",
     "„Comanda se schimbă doar aici, și aici se ajunge doar din butonul Aplică. Restricția nu se aplică pe dată, ci rămâne activă pe comandă până la confirmare, cum ați văzut la 3a și 3b.”"],
    ["5", "OrderConstraintsAppService.cs → <b>Analyze</b>",
     "Liniile cu AddDays(-1) și AddDays(21), filtrul AN/FZ, PostAsJsonAsync.",
     "„Backend-ul trimite agenților doar comenzile din fereastra de trei săptămâni și restricțiile lor active, apoi salvează fiecare propunere ca Propusă. LLM-ul nu atinge niciodată baza de date.”"],
], [0.6, 3.6, 5.2, 7.6])
h2("Ce ai văzut pe ecran → unde e în cod (pentru întrebări)")
table([
    ["Pe ecran", "În cod"],
    ["„2 apeluri LLM” / „3 apeluri LLM”", "agents.py: extract_node (mereu), review_node (doar cu constrângeri active), plan_node (răspunsul către client); contorul e în llm.py → _chat"],
    ["Avertismentul „Comandă neidentificată” și butonul Aplică dezactivat", "agents.py → ground (warnings) și order-constraint.component.ts → canApply"],
    ["Termenul limită (și roșu când a trecut)", "agents.py → plan; order-constraint.component.ts → isLate"],
    ["Citatul din mesaj", "schemas.py → evidence; verificat literal în ground (_norm scoate diacriticele)"],
    ["Comanda s-a schimbat după Aplică", "OrderConstraintsAppService.Apply → OrderConstraint.ApplyTo"],
    ["Ecranul Comenzi s-a actualizat singur", "Apply trimite „DatabaseUpdated” prin SignalR; order-signalr.service.ts ascultă"],
    ["Restricția a dispărut din câmpul Restricții", "OrderConstraint.Resolve, apelat din Apply când confirmarea are ResolvesConstraintId"],
    ["„Mesajul nu afectează nicio comandă”", "agents.py → _has_relevant întoarce „done”; componenta arată toast-ul când lista e goală"],
    ["Varianta „Reguli (fără LLM)”", "baselines.py → analyze_regex; alegerea se face în service.py → MODES"],
], [6.0, 11.0])
bullets([
    "<b>Nu arăta:</b> prompturile întregi (spui doar că EXTRACT_SYSTEM descrie tipurile și regulile), proxy-ul generat, migrarea, DTO-urile. Consumă timp și nu răspund la nicio întrebare.",
    "<b>Dacă ești întrebat de un fișier pe care nu l-ai deschis</b>, spune ce face din tabelul de mai sus și oferă să-l deschizi după prezentare.",
])

# =====================================================================================
h1("7. Întrebările care vin exact la demo")
QA = [
    ("De ce durează 10–20 de secunde?",
     "Sunt două sau trei apeluri la un model de 27 de miliarde de parametri, pe un server comun al facultății. Un dispecer citește și tastează oricum mai mult de atât; latența contează, dar nu e blocantă. Regulile răspund instant, dar greșesc 61% din mesaje."),
    ("Pot corecta propunerea înainte să o aplic?",
     "Nu în ecranul ăsta: o aplic sau o resping. Dacă e aproape bună, o resping și fac modificarea manual în Comenzi, ca până acum. Editarea propunerii înainte de aplicare e primul pas următor pe listă."),
    ("Ce vede modelul? Toată baza de date?",
     "Nu. Doar comenzile din fereastra de ieri până la 21 de zile, fără cele anulate sau finalizate, plus restricțiile lor active. Câteva mii de tokeni, nu toată baza."),
    ("Dacă modelul inventează o comandă?",
     "Codul comenzii trebuie să fie din lista trimisă; dacă nu e, apare avertismentul și Aplică e dezactivat. În evaluare: zero propuneri cu comenzi inexistente. Cazul care scapă e cel de la pasul 4: o comandă care există, dar nu e cea bună. De aceea aprob eu."),
    ("Unde se salvează? Cine a aprobat?",
     "În tabelul OrderConstraint, o linie pe propunere, cu mesajul sursă, citatul, varianta și termenul limită. Cine a creat-o și cine a modificat-o vin automat din câmpurile de audit ABP."),
    ("Merge fără server LLM?",
     "Varianta cu reguli merge fără server și prinde mesajele simple. E fallback-ul; nu înlocuiește LLM-ul."),
    ("De ce răspunsul către client e doar propus?",
     "Pentru că dispecerul confirmă programarea; textul spune explicit asta. Îl copiezi și îl trimiți din emailul sau telefonul tău, nu din aplicație."),
    ("Cheia API e în cod?",
     "Nu. E în variabila de mediu a terminalului în care rulează serviciul Python; nu e în git. Poți arăta terminalul A: nu apare nicăieri."),
]
for q, a in QA:
    story.append(KeepTogether([Paragraph(f"<b>{q}</b>", S["p"]), Paragraph(a, S["bullet"])]))

# =====================================================================================
h1("8. Lista de verificare")
table([
    ["Când", "Ce"],
    ["Cu o zi înainte", "Migrarea aplicată; statusul AN există; demo_comenzi.sql rulat; repetiție completă cronometrată; video înregistrat; "
                        "pytest, dotnet test și evaluate.py rulate o dată (build cald); demo_mesaje.txt la îndemână"],
    ["Cu 60 de minute înainte", "Terminal A: uvicorn pornit cu cheia; backend .NET pornit; Angular pornit; VS Code cu cele 5 fișiere; browser cu cele 4 taburi; Focus assist"],
    ["Cu 15 minute înainte", "curl la /v1/models; mesajul de probă [P] în aplicație; apoi demo_comenzi.sql din nou; în Comenzi scrie „DEMO” în căutare; filtrul pe „Propuse”"],
    ["Cu 1 minut înainte", "Tabul Mesaje clienți în față, caseta goală, varianta „Multi-agent”; Notepad cu mesajele pe al doilea monitor sau în spate"],
    ["După demo", "Nu închizi nimic până la finalul întrebărilor: poți fi rugat să mai rulezi un mesaj"],
], [3.6, 13.4])

doc = SimpleDocTemplate(OUT, pagesize=A4, leftMargin=2 * cm, rightMargin=2 * cm, topMargin=1.8 * cm, bottomMargin=1.8 * cm,
                        title="Fișa prezentatorului: demo-ul live SmartConcrete", author="Echipa SmartConcrete")
doc.build(story, onFirstPage=footer, onLaterPages=footer)
print("scris", OUT)
