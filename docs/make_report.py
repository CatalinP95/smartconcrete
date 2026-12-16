"""Generează raportul PDF: teoria și modul în care a fost rezolvată fiecare cerință.

Cifrele se citesc din eval/results, deci după o evaluare nouă raportul se regenerează.
Rulare (are nevoie de reportlab: pip install reportlab; fonturile Arial din Windows):
  python docs/make_report.py python/agents/eval/results docs/Raport_Zhao2025_SmartConcrete.pdf
"""
import glob
import json
import os
import sys

from reportlab.lib import colors
from reportlab.lib.enums import TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.units import cm
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import (KeepTogether, PageBreak, Paragraph, SimpleDocTemplate, Spacer, Table,
                                TableStyle)

RESULTS_DIR, OUT = sys.argv[1], sys.argv[2]

F = "C:/Windows/Fonts/"
pdfmetrics.registerFont(TTFont("Arial", F + "arial.ttf"))
pdfmetrics.registerFont(TTFont("Arial-Bold", F + "arialbd.ttf"))
pdfmetrics.registerFont(TTFont("Arial-Italic", F + "ariali.ttf"))
pdfmetrics.registerFont(TTFont("Consolas", F + "consola.ttf"))
pdfmetrics.registerFontFamily("Arial", normal="Arial", bold="Arial-Bold", italic="Arial-Italic", boldItalic="Arial-Bold")

INK = colors.HexColor("#1F2A33")
MUTED = colors.HexColor("#4A5560")
ACCENT = colors.HexColor("#A9491A")
LINE = colors.HexColor("#D6D0C6")
HEAD = colors.HexColor("#EFEBE4")

base = ParagraphStyle("base", fontName="Arial", fontSize=10.5, leading=15, textColor=INK, spaceAfter=6, alignment=TA_LEFT)
S = {
    "title": ParagraphStyle("title", parent=base, fontName="Arial-Bold", fontSize=22, leading=27, spaceAfter=10),
    "subtitle": ParagraphStyle("subtitle", parent=base, fontSize=12, leading=17, textColor=MUTED, spaceAfter=18),
    "h1": ParagraphStyle("h1", parent=base, fontName="Arial-Bold", fontSize=16, leading=21, spaceBefore=14, spaceAfter=8, textColor=INK),
    "h2": ParagraphStyle("h2", parent=base, fontName="Arial-Bold", fontSize=12.5, leading=17, spaceBefore=10, spaceAfter=5, textColor=ACCENT, keepWithNext=1),
    "h3": ParagraphStyle("h3", parent=base, fontName="Arial-Bold", fontSize=11, leading=15, spaceBefore=6, spaceAfter=3, keepWithNext=1),
    "p": base,
    "small": ParagraphStyle("small", parent=base, fontSize=9, leading=12.5, textColor=MUTED),
    "bullet": ParagraphStyle("bullet", parent=base, leftIndent=14, bulletIndent=3, spaceAfter=3),
    "code": ParagraphStyle("code", parent=base, fontName="Consolas", fontSize=9, leading=12.5, leftIndent=10,
                           backColor=colors.HexColor("#F4F2EE"), borderPadding=6, spaceBefore=4, spaceAfter=8),
    "cell": ParagraphStyle("cell", parent=base, fontSize=9.2, leading=12.5, spaceAfter=0),
    "cellb": ParagraphStyle("cellb", parent=base, fontName="Arial-Bold", fontSize=9.2, leading=12.5, spaceAfter=0),
}

story = []


def h1(t): story.append(Paragraph(t, S["h1"]))
def h2(t): story.append(Paragraph(t, S["h2"]))
def h3(t): story.append(Paragraph(t, S["h3"]))
def p(t): story.append(Paragraph(t, S["p"]))
def small(t): story.append(Paragraph(t, S["small"]))
def code(t): story.append(Paragraph(t.replace("\n", "<br/>"), S["code"]))


def bullets(items):
    for it in items:
        story.append(Paragraph(it, S["bullet"], bulletText="•"))


def table(rows, widths, head=True):
    data = [[Paragraph(str(c), S["cellb"] if (head and i == 0) else S["cell"]) for c in r] for i, r in enumerate(rows)]
    t = Table(data, colWidths=[w * cm for w in widths], repeatRows=1 if head else 0)
    style = [
        ("GRID", (0, 0), (-1, -1), 0.5, LINE),
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("LEFTPADDING", (0, 0), (-1, -1), 5), ("RIGHTPADDING", (0, 0), (-1, -1), 5),
        ("TOPPADDING", (0, 0), (-1, -1), 4), ("BOTTOMPADDING", (0, 0), (-1, -1), 4),
    ]
    if head:
        style.append(("BACKGROUND", (0, 0), (-1, 0), HEAD))
    t.setStyle(TableStyle(style))
    story.append(t)
    story.append(Spacer(1, 8))


# ---------- rezultatele evaluării ----------

def latest(mode: str, calendar: bool):
    best = None
    for f in glob.glob(os.path.join(RESULTS_DIR, f"{mode}_*.json")):
        d = json.load(open(f, encoding="utf-8"))
        if mode != "regex" and d.get("calendar", True) != calendar:
            continue
        if len(d["results"]) < 177:
            continue
        if best is None or os.path.getmtime(f) > best[0]:
            best = (os.path.getmtime(f), d)
    return best[1] if best else None


RUNS = {
    "Reguli + regex (fără LLM)": latest("regex", True),
    "Un singur apel LLM": latest("single_agent", True),
    "Multi-agent (3 agenți)": latest("multi_agent", True),
    "Un singur apel LLM, fără calendar": latest("single_agent", False),
    "Multi-agent, fără calendar": latest("multi_agent", False),
}


def pct(x): return "—" if x is None else f"{100 * x:.1f}%".replace(".", ",")
def num(x, d=3): return "—" if x is None else f"{x:.{d}f}".replace(".", ",")


# ================= CONȚINUT =================

story.append(Paragraph("Agenți LLM pentru coordonarea comenzilor de beton", S["title"]))
story.append(Paragraph("Raport tehnic: teoria, reproducerea articolului Zhao et al. (2025), integrarea în SmartConcrete "
                       "și evaluarea. Pentru fiecare cerință a temei: ce am făcut, cum și de ce.", S["subtitle"]))
small("Articol: Zhao, X., Kuang, W., Kim, Y.-W. (2025). <i>Leveraging Multi-agent System Powered by Large Language Model "
      "to Improve Transparency and Reliability in Automated Supply Chain Coordination</i>. Proceedings IGLC33, pp. 681–692. "
      "DOI 10.24928/2025/0102.<br/>Echipa: [nume membri]. Data: 30.11.2026.")
story.append(Spacer(1, 10))

h1("1. Rezumat")
p("Am ales un articol din 2025 care propune un sistem cu trei agenți LLM pentru coordonarea dintre furnizori și constructori. "
  "Articolul demonstrează fezabilitatea pe un singur scenariu, fără metrici. Am reprodus arhitectura în LangGraph, am integrat-o "
  "în SmartConcrete (aplicația noastră de comenzi de beton, .NET + Angular) cu aprobare umană și am construit evaluarea "
  "cantitativă care lipsește din articol: 177 de mesaje etichetate, un baseline fără LLM și o variantă cu un singur apel LLM. "
  "Rezultatul principal: un LLM open-source (Qwen3.8-27B) rezolvă corect 97,7% din mesaje, față de 39,0% cu reguli. "
  "Comparația cu multi-agentul s-a putut face doar pe 20 de mesaje, din cauza unei căderi a serverului LLM.")

rows = [["Cerința temei", "Ce am livrat", "Unde"]]
rows += [
    ["Articol mai recent de 2024", "Zhao et al., IGLC33, iunie 2025", "§3.1"],
    ["Înțelegere și critică", "Teorie, metodă, puncte forte și slabe argumentate", "§2, §3.2"],
    ["Reproducerea articolului", "Cei 3 agenți în LangGraph, cu model open-source", "§3.3"],
    ["Integrare într-un produs software", "Modul nou în SmartConcrete: backend, UI, bază de date", "§3.4"],
    ["Îmbunătățiri ale soluției", "5 îmbunătățiri: aprobare umană, verificări, schemă JSON, calendar, trasabilitate", "§3.5"],
    ["Evaluare și testare riguroasă", "177 de mesaje, 4 metrici, baseline, analiza erorilor, 16 teste automate", "§3.6"],
    ["Prezentare și demo", "~32 de slide-uri, scenariu de demo live", "§3.7"],
]
table(rows, [5.2, 8.3, 2.3])

# ---------------- TEORIE ----------------
story.append(PageBreak())
h1("2. Fundamente teoretice")

h2("2.1 Lean Construction și Last Planner System")
p("Lean Construction aplică în construcții principiile Toyota: eliminarea risipei, flux continuu, îmbunătățire continuă. "
  "Informația greșită sau întârziată este tot o formă de risipă. <b>Last Planner System (LPS)</b> este metoda de planificare "
  "Lean folosită în articol și planifică pe niveluri: graficul general, planul pe faze, <b>planul look-ahead</b> (4–6 săptămâni, "
  "unde se identifică și se elimină constrângerile) și planul săptămânal, în care intră doar activitățile fără constrângeri.")
bullets([
    "<b>Constrângere</b>: orice condiție care împiedică începerea unei activități (material nelivrat, vreme, aviz lipsă). "
    "În SmartConcrete: armătură nerecepționată, acces blocat, pompă nepotrivită, client care amână.",
    "<b>Activitate executabilă</b>: are toate constrângerile rezolvate.",
    "<b>Last Responsible Moment (LRM)</b>: cel mai târziu moment în care se poate lansa o comandă fără a întârzia lucrarea "
    "(data necesară minus timpul de livrare). La noi: livrarea minus 24 de ore pentru producție, camioane și pompă.",
    "<b>PPC (Percent Plan Complete)</b>: procentul activităților planificate care au fost realizate; metrica clasică de "
    "fiabilitate a planului.",
])

h2("2.2 Large Language Models")
p("Un LLM este o rețea neuronală de tip transformer antrenată să prezică următorul token; după antrenarea pe instrucțiuni "
  "poate urma cereri în limbaj natural. Concepte folosite în proiect:")
table([
    ["Concept", "Ce înseamnă", "Unde contează la noi"],
    ["Token, context window", "Unitatea de text și cât text vede modelul o dată",
     "Articolul are 8.000 de tokeni (GPT-4); Qwen3.8-27B are 262.144, deci încap toate comenzile deschise"],
    ["Prompt de sistem", "Instrucțiunile care definesc rolul modelului", "Fiecare agent are rolul lui"],
    ["Ieșire structurată", "Răspunsul e constrâns pe o schemă JSON", "Rezultatul se validează cu Pydantic și se salvează direct"],
    ["Reasoning effort", "Cât „gândește” modelul înainte să răspundă", "Folosim low: sarcina e de extragere, nu de raționament lung"],
    ["Temperatură", "Cât de aleatoriu e răspunsul", "0, pentru rezultate reproductibile"],
    ["Halucinație", "Răspuns plauzibil, dar fals", "Riscul principal; de aceea verificări deterministe și aprobare umană"],
], [3.6, 5.4, 6.8])
p("Sarcina din articol este <b>extragere de informații</b> (Information Extraction): din text liber se obțin entități "
  "(comandă, dată, volum) și relații (constrângerea X afectează comanda Y).")

h2("2.3 Sisteme multi-agent și LangGraph")
p("Un sistem multi-agent este format din agenți autonomi, fiecare cu un rol, care comunică între ei. Un <b>agent LLM</b> "
  "combină un model, un rol (prompt), unelte și o stare. <b>LangGraph</b> descrie fluxul ca un graf: nodurile sunt agenții, "
  "muchiile sunt tranzițiile, iar toți citesc și scriu o <b>stare partajată</b> (un TypedDict). Spre deosebire de un lanț simplu, "
  "graful permite muchii condiționale și cicluri. Împărțirea pe roluri face prompturile mai scurte și mai ușor de testat, dar "
  "crește numărul de apeluri, deci costul și latența. Articolul nu compară cele două variante.")

h2("2.4 Design Science Research")
p("Metodologia articolului (Hevner et al., 2004; Peffers et al., 2007): cercetare prin construirea unui artefact IT care "
  "rezolvă o problemă reală, urmată de evaluarea lui. Etapele și cum le-am acoperit:")
table([
    ["Etapa", "Zhao et al. (2025)", "Proiectul nostru"],
    ["1. Problema", "Comunicare fragmentată prin email", "Modificări de comenzi de beton notate manual"],
    ["2. Obiective", "Transparență, fiabilitate", "Aceleași, plus trasabilitate și aprobare umană"],
    ["3. Design", "3 agenți GPT-4, LangGraph", "Reproducere + integrare în SmartConcrete"],
    ["4. Demonstrație", "Un scenariu (stâlpi de oțel)", "Demo live pe comenzi de beton"],
    ["5. Evaluare", "Calitativă, o figură", "Cantitativă: set de date, metrici, comparații"],
    ["6. Comunicare", "Articol IGLC33", "Prezentare, raport, cod sursă"],
], [3.2, 5.6, 7.0])

h2("2.5 Teoria evaluării")
p("Comparăm ce extrage sistemul cu etichetele corecte (ground truth). Pentru fiecare clasă, TP = găsit corect, "
  "FP = raportat greșit, FN = ratat.")
code("Precision = TP / (TP + FP)      Recall = TP / (TP + FN)      F1 = 2·P·R / (P + R)")
bullets([
    "<b>Macro-F1 pe tip</b>: F1 calculat pe fiecare din cele 6 clase (5 tipuri + irelevant), apoi media; nu lasă clasele rare să fie ascunse.",
    "<b>F1 pe constrângeri</b>: o constrângere e corectă dacă perechea (comandă, tip) se potrivește cu eticheta.",
    "<b>Acuratețe cap-coadă</b>: procentul de mesaje la care toate constrângerile și toate câmpurile (dată, oră, volum, "
    "constrângerea rezolvată) sunt exact corecte. Este metrica cea mai strictă.",
    "<b>Rata de halucinații</b>: propuneri cu o comandă inexistentă sau cu o valoare care nu reiese din mesaj, raportate la totalul propunerilor.",
    "<b>Baseline</b>: o soluție simplă de referință (reguli). <b>Ablație</b>: scoatem o componentă și măsurăm cât se pierde.",
])

# ---------------- CERINȚE ----------------
story.append(PageBreak())
h1("3. Cum am rezolvat fiecare cerință")

h2("3.1 Alegerea articolului")
p("<b>Ce:</b> Zhao, Kuang și Kim (2025), IGLC33, iunie 2025, deci respectă condiția „mai recent de 2024”.")
p("<b>De ce:</b> SmartConcrete gestionează comenzi și livrări de beton, iar modificările vin des prin telefon și mesaje "
  "(„mutăm turnarea pe luni”). Articolul tratează exact această problemă (constrângeri ascunse în comunicarea "
  "furnizor–constructor), iar slăbiciunea lui principală, evaluarea, lasă loc pentru o contribuție măsurabilă. Am analizat și "
  "alte două articole (prognoza cererii de beton cu XGBoost + Random Forest; ML + politică de stoc (s, S)) și am ales "
  "articolul Zhao pentru că permite o contribuție software nouă în aplicație, pe lângă predicția de consum existentă. "
  "[Echipa poate completa aici motivele proprii.]")

h2("3.2 Înțelegerea și critica articolului")
p("<b>Cum:</b> am citit integral articolul (12 pagini), am reconstruit arhitectura (Figurile 1, 3–6) și am verificat referințele.")
h3("Puncte forte")
bullets([
    "Problema este reală și bine motivată din literatura Lean.",
    "Soluția se pune peste procesul existent (emailuri), fără o platformă nouă.",
    "Roluri clare pentru agenți și o stare ierarhică în care constrângerile stau în obiectele afectate.",
    "Urmează Design Science și își declară deschis limitele.",
])
h3("Puncte slabe")
bullets([
    "Evaluare pe un singur scenariu, fără nicio metrică (precizie, recall, cost, latență).",
    "Fără baseline și fără ablație: nu se arată că 3 agenți sunt mai buni decât un apel LLM sau decât niște reguli.",
    "Fără cod și fără date publicate, deci rezultatul nu poate fi reprodus.",
    "Planul se modifică automat, fără aprobare umană și fără tratarea halucinațiilor.",
    "Citări neglijente: He et al. (2024a) și (2024b) sunt aceeași lucrare; Lyu et al. (2023), citat pentru dependența de email, "
    "este despre comunicarea privind siguranța muncitorilor din minorități etnice.",
])

h2("3.3 Reproducerea articolului")
p("<b>Ce:</b> graful cu 3 agenți, în <font face='Consolas'>python/agents/agents.py</font>.")
table([
    ["Element", "Articol", "Reproducerea noastră", "De ce"],
    ["Orchestrare", "LangChain + LangGraph", "LangGraph StateGraph cu stare partajată", "Același model de stare; LangChain nu e necesar"],
    ["Model", "GPT-4 (închis)", "Qwen3.8-27B pe serverul vLLM al facultății", "Resursa pusă la dispoziție; API compatibil OpenAI"],
    ["Răspuns", "Text liber", "JSON constrâns pe schemă Pydantic", "Elimină erorile de parsare"],
    ["Agent 1", "Extrage constrângeri", "La fel, plus tipurile specifice betonului", "Domeniul nostru"],
    ["Agent 2", "LLM la fiecare mesaj", "Verificări deterministe + LLM doar dacă există constrângeri active", "Cost mai mic, verificări exacte"],
    ["Agent 3", "LLM", "LRM calculat în cod + LLM pentru răspunsul către client", "Datele se calculează exact în cod"],
], [2.4, 3.2, 5.2, 5.0])
p("<b>Cum funcționează graful:</b> Agentul 1 primește mesajul, momentul primirii, comenzile deschise și (îmbunătățire) un "
  "calendar pe 14 zile. Dacă tot ce a extras este „irelevant”, graful se oprește. Altfel, Agentul 2 decide ce constrângeri "
  "active sunt rezolvate și verifică fiecare propunere pe datele reale; Agentul 3 calculează termenul limită și scrie răspunsul.")

h2("3.4 Integrarea în SmartConcrete")
p("<b>Ce:</b> un modul nou, „Mesaje clienți”, în aplicația existentă (ABP Framework, .NET 9, Angular, SQL Server).")
table([
    ["Strat", "Ce am adăugat", "De ce așa"],
    ["Domain", "Entitatea OrderConstraint, cu regulile ApplyTo, Reject, Resolve", "Regulile care schimbă comenzi se testează fără bază de date"],
    ["EF Core", "DbSet și migrarea AddOrderConstraints", "Snapshot-ul era în urma modelului; am păstrat în migrare doar tabelul nou ca să nu ștergem coloanele Notice2/Qtty2"],
    ["Application", "OrderConstraintsAppService: GetAll, Analyze, Apply, Reject, Resolve", "Același tipar ca modulele existente; API generat automat de ABP"],
    ["Python", "Serviciu FastAPI POST /analyze", "Același tipar ca predicțiile de consum: Python separat, apelat prin HTTP"],
    ["Angular", "Ecranul Mesaje clienți, proxy, rută, meniu", "Dispecerul lucrează unde lucrează deja"],
    ["Config", "AgentService:Url și Mode în appsettings.json", "Serviciul poate rula pe altă mașină"],
], [2.4, 6.2, 7.2])
p("<b>Fluxul:</b> dispecerul lipește mesajul → backend-ul trimite agenților comenzile din fereastra relevantă (de ieri până la "
  "21 de zile, fără cele anulate sau finalizate) și restricțiile active → propunerile se salvează cu starea „Propusă” → "
  "dispecerul apasă Aplică sau Respinge → comanda se modifică, iar lista de comenzi se reîmprospătează prin SignalR.")
p("<b>De ce aprobare umană:</b> o greșeală înseamnă un camion de beton trimis degeaba sau o turnare ratată. Agenții doar propun.")
p("<b>Stările:</b> amânarea, modificarea de volum, anularea și confirmarea trec din Propusă în Aplicată. Restricția trece în "
  "Activă (se adaugă la câmpul Restricții al comenzii) și devine Rezolvată la o confirmare a clientului sau manual.")

h2("3.5 Îmbunătățiri față de soluția din articol")
table([
    ["Îmbunătățire", "Problema din articol", "Cum am implementat"],
    ["Om în buclă", "Planul se schimbă automat", "Stări Propusă / Aplicată / Respinsă; Aplică dezactivat dacă lipsesc date"],
    ["Verificări deterministe", "Halucinațiile nu sunt tratate", "Comandă inexistentă, citat care nu apare în mesaj, dată în trecut, volum negativ: avertisment"],
    ["Ieșire pe schemă JSON", "Text liber, greu de procesat", "response_format json_schema strict + validare Pydantic"],
    ["Calendar în prompt", "Calculul datelor relative e lăsat modelului", "Următoarele 14 zile cu numele zilei, comutabil; efect nedemonstrat (§3.6)"],
    ["Trasabilitate", "Transparența nu e măsurată", "Pentru fiecare modificare: mesajul, citatul exact, varianta, cine a aprobat"],
], [3.3, 4.6, 7.9])
p("Calendarul a apărut din analiza erorilor: la primul test pe 20 de mesaje, singurele 2 greșeli erau date relative calculate "
  "greșit („marți” pus pe 30 noiembrie sau 2 decembrie în loc de 1 decembrie). Rezultatele ulterioare nu confirmă că ajută: "
  "pe aceleași 20 de mesaje, acuratețea a rămas 90%, iar pe tot setul două date relative au fost tot greșite.")

# ---------- evaluare ----------
h2("3.6 Evaluare și testare")
h3("Setul de date")
p("177 de mesaje generate de <font face='Consolas'>eval/build_dataset.py</font> cu seed fix (oricine le regenerează identic), "
  "pe 12 comenzi fictive, toate primite joi, 26.11.2026: 155 sintetice din șabloane și 22 grele, scrise și etichetate manual. "
  "Constrângeri: 59 amânări, 38 modificări de volum, 37 restricții, 21 anulări, 18 confirmări; 23 de mesaje irelevante. "
  "Zgomot controlat: fără diacritice, greșeli de tastare, format email sau SMS, comenzi fără cod, date relative, mai multe "
  "schimbări într-un mesaj, constrângeri active de rezolvat.")
h3("Variante comparate")
bullets([
    "<b>Reguli + regex</b> (baseline, fără LLM): cuvinte-cheie și expresii pentru date și volume; o singură constrângere pe mesaj.",
    "<b>Un singur apel LLM</b> (ablație): extragerea și rezolvarea într-un singur prompt.",
    "<b>Multi-agent</b>: graful din articol (evaluat doar pe primele 20 de mesaje, vezi mai jos).",
    "Verificările deterministe și calculul LRM sunt comune tuturor variantelor, deci comparația izolează partea de LLM.",
    "Model Qwen3.8-27B, reasoning effort low, temperatură 0, 4 cereri în paralel.",
])
h3("Rezultate")
p("<b>Pe tot setul (177 de mesaje)</b>. Evaluarea multi-agent și ablația calendarului pe tot setul nu au putut fi "
  "finalizate: serverul LLM al facultății a încetat să genereze răspunsuri în timpul rulării (API-ul răspundea, modelul nu), "
  "așa că le-am oprit, ca să nu umplem rezultatele cu erori de timeout.")
rows = [["Variantă", "Macro-F1 tip", "F1<br/>constrângeri", "Cap-<br/>coadă", "Halucinații", "Apeluri LLM", "Latență medie"]]
for name, d in RUNS.items():
    if d is None:
        continue
    m = d["metrics"]
    rows.append([name, num(m["macro_f1_tip"]), num(m["f1_constrangeri"]), pct(m["acuratete_cap_coada"]),
                 pct(m["rata_halucinatii"]), num(m["apeluri_llm_medii"], 2),
                 "&lt; 1 ms" if m["apeluri_llm_medii"] == 0 else num(m["latenta_medie_ms"] / 1000, 1) + " s"])
table(rows, [3.6, 1.8, 2.4, 1.9, 2.3, 1.9, 2.1])
p("<b>Pe primele 20 de mesaje (M001–M020)</b>, singura comparație disponibilă între un apel și multi-agent. Rândurile fără "
  "calendar provin din testul inițial, rulat înainte de adăugarea calendarului; rândul cu calendar este subsetul din rularea completă.")
table([
    ["Variantă (20 de mesaje)", "Macro-F1 tip", "F1<br/>constrângeri", "Cap-<br/>coadă", "Halucinații", "Latență medie"],
    ["Un apel LLM, fără calendar", "1,000", "1,000", "90%", "0%", "13,6 s"],
    ["Multi-agent, fără calendar", "1,000", "1,000", "90%", "0%", "11,0 s"],
    ["Un apel LLM, cu calendar", "1,000", "1,000", "90%", "0%", "11,1 s"],
], [5.0, 1.9, 2.4, 1.9, 2.4, 2.2])
small("Latențele nu sunt direct comparabile între rulări: depind de încărcarea serverului comun.")

cats = [("comanda_implicita", "Comandă fără cod"), ("data_relativa", "Dată relativă"), ("mai_multe_schimbari", "Mai multe schimbări"),
        ("constrangere_activa", "Constrângere activă"), ("fara_diacritice", "Fără diacritice"), ("greseli", "Greșeli de tastare"),
        ("irelevant", "Mesaje irelevante"), ("scris_manual", "Scrise manual (grele)")]
cols = [("Reguli", RUNS["Reguli + regex (fără LLM)"]), ("Un apel LLM", RUNS["Un singur apel LLM"])]
rows = [["Categorie (acuratețe cap-coadă)"] + [c for c, _ in cols]]
for key, label in cats:
    rows.append([label] + [pct(d["metrics"]["acuratete_pe_categorie"].get(key)) for _, d in cols])
table(rows, [7.8, 4.0, 4.0])
small("Valorile sunt dintr-o singură rulare pe tot setul. Fișierele complete, cu predicția pentru fiecare mesaj, sunt în "
      "python/agents/eval/results/.")

h3("Analiza erorilor (un apel LLM, tot setul)")
table([
    ["Mesaj", "Textul clientului", "Ce s-a întâmplat"],
    ["M008", "„… reprogramăm săptămâna viitoare, marți”", "Corect 01.12; modelul a pus 08.12"],
    ["M013", "„mutați betonul Hidro de sâmbătă marți la 7:30”", "Corect 01.12; modelul a pus 30.11"],
    ["M157", "„Betonul pentru Bd. Muncii îl mutăm pe luni” (clientul are 2 comenzi la adresă)",
     "Modelul a ales singur C1042, deși trebuia să lase comanda neidentificată"],
    ["M025", "„la ora 11 în loc de 11:00”", "Bug în generatorul de date: ora nu se schimbă. Răspunsul „confirmare” e rezonabil"],
], [1.5, 7.3, 7.0])
p("Fără M025, a cărui etichetă e greșită, acuratețea cap-coadă ar fi 98,3% (173 din 176). Două din cele patru erori sunt "
  "date relative, deși calendarul era în prompt. M157 este cea mai importantă: comanda aleasă există, deci verificările "
  "deterministe nu o prind, iar singura protecție este aprobarea dispecerului.")

h3("Interpretare")
s, mm = RUNS["Un singur apel LLM"], RUNS["Multi-agent (3 agenți)"]
r = RUNS["Reguli + regex (fără LLM)"]
if s and r and not mm:
    rc, sc = r["metrics"]["acuratete_cap_coada"], s["metrics"]["acuratete_cap_coada"]
    rcat = r["metrics"]["acuratete_pe_categorie"]
    p(f"LLM-ul depășește clar baseline-ul: acuratețea cap-coadă crește de la {pct(rc)} (reguli) la {pct(sc)} (un apel LLM), "
      f"fără halucinații. Regulile cad cel mai mult la mesajele cu mai multe schimbări ({pct(rcat.get('mai_multe_schimbari'))}), "
      f"la constrângerile active ({pct(rcat.get('constrangere_activa'))}) și la comenzile fără cod "
      f"({pct(rcat.get('comanda_implicita'))}), unde nu au cum să generalizeze.")
    p("Pe primele 20 de mesaje, un apel și 3 agenți dau exact același rezultat (90%). Nu putem deci afirma că împărțirea pe "
      "agenți aduce un câștig de acuratețe; pe sarcina noastră, valoarea vine din LLM și din verificările deterministe. "
      "Nici calendarul nu a avut un efect măsurabil pe aceste 20 de mesaje. Ambele întrebări rămân deschise până la rularea "
      "completă.")
elif s and mm and r:
    rc, sc, mc = (x["metrics"]["acuratete_cap_coada"] for x in (r, s, mm))
    rcat = r["metrics"]["acuratete_pe_categorie"]
    p(f"LLM-ul depășește clar baseline-ul: acuratețea cap-coadă crește de la {pct(rc)} (reguli) la {pct(sc)} (un apel) "
      f"și {pct(mc)} (multi-agent). Regulile cad cel mai mult la mesajele cu mai multe schimbări "
      f"({pct(rcat.get('mai_multe_schimbari'))}) și la comenzile fără cod ({pct(rcat.get('comanda_implicita'))}), unde "
      f"nu au cum să generalizeze.")
    diff = mc - sc
    if abs(diff) < 0.02:
        verdict = (f"Între un apel și 3 agenți diferența este sub 2 puncte procentuale, deci în limita variației unei singure "
                   f"rulări, iar multi-agentul face în medie {mm['metrics']['apeluri_llm_medii']:.2f} apeluri pe mesaj. "
                   f"Pe acest set, câștigul vine din LLM și din verificările deterministe, nu din împărțirea pe agenți.")
    elif diff > 0:
        verdict = (f"Multi-agentul câștigă {100 * diff:.1f} puncte procentuale față de un singur apel, cu "
                   f"{mm['metrics']['apeluri_llm_medii']:.2f} apeluri pe mesaj în medie.")
    else:
        verdict = (f"Un singur apel LLM este cu {100 * -diff:.1f} puncte procentuale mai bun decât multi-agentul, cu mai "
                   f"puține apeluri. Împărțirea pe agenți nu se justifică prin acuratețe pe acest set.")
    p(verdict)
    nc_s, nc_m = RUNS["Un singur apel LLM, fără calendar"], RUNS["Multi-agent, fără calendar"]
    if nc_s and nc_m:
        p(f"Ablația calendarului: fără el, acuratețea cap-coadă este {pct(nc_s['metrics']['acuratete_cap_coada'])} "
          f"(un apel) și {pct(nc_m['metrics']['acuratete_cap_coada'])} (multi-agent); pe mesajele cu date relative: "
          f"{pct(nc_s['metrics']['acuratete_pe_categorie'].get('data_relativa'))} și "
          f"{pct(nc_m['metrics']['acuratete_pe_categorie'].get('data_relativa'))}, față de "
          f"{pct(s['metrics']['acuratete_pe_categorie'].get('data_relativa'))} și "
          f"{pct(mm['metrics']['acuratete_pe_categorie'].get('data_relativa'))} cu calendar.")
else:
    p("[Se completează după terminarea evaluării multi-agent.]")

h3("Testarea codului")
bullets([
    "<b>10 teste .NET (xUnit)</b> în OrderConstraint_Tests.cs: amânare cu și fără oră, schimbare de volum, volum lipsă, anulare cu "
    "și fără status, restricție activă și rezolvată (inclusiv curățarea textului din comandă), aplicare dublă, comandă greșită sau lipsă.",
    "<b>6 teste Python (pytest)</b> în tests/test_agents.py, cu LLM simulat: termen limită, oprirea grafului la mesaje irelevante, "
    "comandă inexistentă și citat inventat, termen depășit, Agentul 2 apelat doar cu constrângeri active, id inventat de model respins.",
    "Build complet al backend-ului și al aplicației Angular; test HTTP al serviciului de agenți (inclusiv mesaj clar când lipsește cheia).",
])

h2("3.7 Prezentarea și demo-ul")
p("Prezentarea are ~15 slide-uri despre articol (inclusiv puncte forte și slabe) și ~15 despre contribuție, cu rezultatele de mai sus. "
  "Demo-ul folosește patru mesaje, de la simplu la greu: o amânare simplă, două schimbări fără diacritice, o restricție urmată de "
  "confirmarea ei și un mesaj ambiguu (clientul are două comenzi la aceeași adresă). La acesta din urmă, în evaluare, modelul a "
  "ales singur o comandă; în demo, dispecerul o respinge, ceea ce arată de ce e nevoie de aprobare umană. Scenariul pas cu pas, "
  "pregătirea comenzilor și planul de rezervă (video înregistrat la repetiție) sunt în docs/Scenariu_demo.md.")

# ---------- limitări ----------
h1("4. Limitări și pași următori")
bullets([
    "Multi-agentul și ablația calendarului nu au fost evaluate pe tot setul, din cauza căderii serverului LLM. Comenzile pentru "
    "a le rula sunt în §5; după rulare, acest raport se regenerează automat din eval/results.",
    "O etichetă greșită în setul de date (M025), descoperită la analiza erorilor; generatorul trebuie corectat să nu aleagă ora existentă.",
    "Dependența de un singur server LLM comun: o versiune de producție are nevoie de un fallback (de exemplu regulile).",
    "Majoritatea mesajelor sunt sintetice, deci mai regulate decât cele reale; subsetul scris de mână e mic (22). Pas următor: mesaje reale, anonimizate.",
    "O singură rulare pe variantă; pentru intervale de încredere: <font face='Consolas'>--runs 3</font>.",
    "Un singur model disponibil (Qwen3.8-27B); nu am putut compara modele.",
    "Atașamentele (PDF, poze) nu sunt citite, ca și în articol.",
    "Fluxul complet cu baza de date se verifică în demo, nu printr-un test automat de integrare.",
])

h1("5. Cum se rulează")
code("cd python\\agents\n"
     "python -m venv .venv\n"
     ".venv\\Scripts\\python -m pip install -r requirements.txt\n"
     "$env:LLM_API_KEY = \"<cheia de la facultate>\"\n"
     ".venv\\Scripts\\python -m uvicorn service:app --port 8000\n"
     ".venv\\Scripts\\python -m pytest tests\n"
     ".venv\\Scripts\\python eval\\evaluate.py --modes regex,single_agent,multi_agent\n"
     ".venv\\Scripts\\python eval\\evaluate.py --modes single_agent,multi_agent --no-calendar")
p("Backend: se aplică migrarea AddOrderConstraints (DbMigrator sau <font face='Consolas'>dotnet ef database update</font>), "
  "se pornește HttpApi.Host, apoi aplicația Angular; ecranul este în meniul „Mesaje clienți”.")

h1("Anexa A. Fișierele proiectului")
table([
    ["Fișier", "Rol"],
    ["python/agents/agents.py", "Cei 3 agenți, graful LangGraph, varianta cu un singur apel"],
    ["python/agents/llm.py", "Apelurile către serverul LLM al facultății, ieșire pe schemă"],
    ["python/agents/schemas.py", "Modelele de date comune cu backend-ul"],
    ["python/agents/baselines.py", "Baseline-ul cu reguli"],
    ["python/agents/service.py", "Serviciul HTTP (FastAPI)"],
    ["python/agents/eval/", "Generatorul setului de date, evaluarea, rezultatele"],
    ["src/.../Domain/OrderConstraints/OrderConstraint.cs", "Entitatea și regulile de aplicare"],
    ["src/.../Application/OrderConstraints/OrderConstraintsAppService.cs", "Serviciul de aplicație"],
    ["src/.../EntityFrameworkCore/Migrations/*_AddOrderConstraints.cs", "Migrarea bazei de date"],
    ["angular/src/app/order-constraints/", "Ecranul Mesaje clienți"],
    ["test/.../OrderConstraints/OrderConstraint_Tests.cs", "Testele de domeniu"],
], [8.2, 7.6])


def on_page(canvas, doc):
    canvas.saveState()
    canvas.setFont("Arial", 8.5)
    canvas.setFillColor(MUTED)
    canvas.drawString(2 * cm, 1.2 * cm, "Zhao et al. (2025) · SmartConcrete · raport tehnic")
    canvas.drawRightString(A4[0] - 2 * cm, 1.2 * cm, str(doc.page))
    canvas.restoreState()


doc = SimpleDocTemplate(OUT, pagesize=A4, leftMargin=2 * cm, rightMargin=2 * cm, topMargin=2 * cm, bottomMargin=2 * cm,
                        title="Agenți LLM pentru coordonarea comenzilor de beton", author="[Echipa]")
doc.build(story, onFirstPage=on_page, onLaterPages=on_page)
print("OK", OUT)
