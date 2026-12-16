"""Generează ghidul de învățare și prezentare (PDF): teoria, modul de lucru, demo-ul și cum se prezintă.

Rulare (are nevoie de reportlab și de fonturile Arial/Consolas din Windows):
  python docs/make_ghid.py docs/Ghid_invatare_prezentare.pdf
"""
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
from reportlab.platypus.tableofcontents import TableOfContents

OUT = sys.argv[1] if len(sys.argv) > 1 else "docs/Ghid_invatare_prezentare.pdf"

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
ACCENT2 = colors.HexColor("#A9491A")
LINE = colors.HexColor("#D6D0C6")
HEAD = colors.HexColor("#E8EEF3")
SAY_BG = colors.HexColor("#FFF6E8")
NOTE_BG = colors.HexColor("#EEF4EA")
WARN_BG = colors.HexColor("#FBECEC")

base = ParagraphStyle("base", fontName="Arial", fontSize=10.5, leading=15, textColor=INK, spaceAfter=6, alignment=TA_LEFT)
S = {
    "title": ParagraphStyle("title", parent=base, fontName="Arial-Bold", fontSize=24, leading=30, spaceAfter=10),
    "subtitle": ParagraphStyle("subtitle", parent=base, fontSize=13, leading=18, textColor=MUTED, spaceAfter=20),
    "part": ParagraphStyle("part", parent=base, fontName="Arial-Bold", fontSize=20, leading=26, spaceBefore=6, spaceAfter=12, textColor=ACCENT),
    "h1": ParagraphStyle("h1", parent=base, fontName="Arial-Bold", fontSize=15, leading=20, spaceBefore=14, spaceAfter=8, textColor=INK),
    "h2": ParagraphStyle("h2", parent=base, fontName="Arial-Bold", fontSize=12.5, leading=17, spaceBefore=10, spaceAfter=5, textColor=ACCENT, keepWithNext=1),
    "h3": ParagraphStyle("h3", parent=base, fontName="Arial-Bold", fontSize=11, leading=15, spaceBefore=6, spaceAfter=3, keepWithNext=1),
    "p": base,
    "small": ParagraphStyle("small", parent=base, fontSize=9, leading=12.5, textColor=MUTED),
    "bullet": ParagraphStyle("bullet", parent=base, leftIndent=14, bulletIndent=3, spaceAfter=3),
    "num": ParagraphStyle("num", parent=base, leftIndent=18, bulletIndent=3, spaceAfter=3),
    "code": ParagraphStyle("code", parent=base, fontName="Consolas", fontSize=9, leading=12.5, leftIndent=10,
                           backColor=colors.HexColor("#F4F2EE"), borderPadding=6, spaceBefore=4, spaceAfter=8),
    "cell": ParagraphStyle("cell", parent=base, fontSize=9.2, leading=12.5, spaceAfter=0),
    "cellb": ParagraphStyle("cellb", parent=base, fontName="Arial-Bold", fontSize=9.2, leading=12.5, spaceAfter=0),
    "box": ParagraphStyle("box", parent=base, fontSize=10, leading=14, spaceAfter=5),
    "boxlabel": ParagraphStyle("boxlabel", parent=base, fontName="Arial-Bold", fontSize=9, leading=12, textColor=MUTED, spaceAfter=2),
    "toc1": ParagraphStyle("toc1", parent=base, fontName="Arial-Bold", fontSize=11, leading=16, spaceBefore=4),
    "toc2": ParagraphStyle("toc2", parent=base, fontSize=10, leading=14, leftIndent=16),
}

story = []
WIDTH = 16.6  # cm, lățimea utilă a paginii


def part(t): story.append(Paragraph(t, S["part"]))
def h1(t): story.append(Paragraph(t, S["h1"]))
def h2(t): story.append(Paragraph(t, S["h2"]))
def h3(t): story.append(Paragraph(t, S["h3"]))
def p(t): story.append(Paragraph(t, S["p"]))
def small(t): story.append(Paragraph(t, S["small"]))
def code(t):
    # Textul e afișat ca atare: < și > nu sunt etichete.
    t = t.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")
    story.append(Paragraph(t.replace("\n", "<br/>").replace(" ", "&nbsp;"), S["code"]))
def sp(h=6): story.append(Spacer(1, h))


def bullets(items):
    for it in items:
        story.append(Paragraph(it, S["bullet"], bulletText="•"))


def numbered(items):
    for i, it in enumerate(items, 1):
        story.append(Paragraph(it, S["num"], bulletText=f"{i}."))


def table(rows, widths, head=True, zebra=False):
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
    if zebra:
        for i in range(1, len(rows)):
            if i % 2 == 0:
                style.append(("BACKGROUND", (0, i), (-1, i), colors.HexColor("#F8F7F4")))
    t.setStyle(TableStyle(style))
    story.append(t)
    story.append(Spacer(1, 8))


def box(label, text, bg=SAY_BG):
    """Casetă colorată: ce spuneți, de reținut, atenție."""
    content = [Paragraph(label, S["boxlabel"])]
    if isinstance(text, str):
        text = [text]
    content += [Paragraph(t, S["box"]) for t in text]
    t = Table([[content]], colWidths=[WIDTH * cm])
    t.setStyle(TableStyle([
        ("BACKGROUND", (0, 0), (-1, -1), bg),
        ("BOX", (0, 0), (-1, -1), 0.5, LINE),
        ("LEFTPADDING", (0, 0), (-1, -1), 9), ("RIGHTPADDING", (0, 0), (-1, -1), 9),
        ("TOPPADDING", (0, 0), (-1, -1), 6), ("BOTTOMPADDING", (0, 0), (-1, -1), 7),
    ]))
    story.append(KeepTogether(t))
    story.append(Spacer(1, 8))


def say(text): box("CE SPUNEȚI", text, SAY_BG)
def note(text): box("DE REȚINUT", text, NOTE_BG)
def warn(text): box("ATENȚIE", text, WARN_BG)


def flow(steps, widths=None):
    """Diagramă simplă: casete legate prin săgeți, pe un rând."""
    n = len(steps)
    arrow_w = 0.7
    box_w = widths or [(WIDTH - arrow_w * (n - 1)) / n] * n
    cells, cw = [], []
    for i, (title, desc) in enumerate(steps):
        cells.append([Paragraph(f"<b>{title}</b>", S["cell"]), Paragraph(desc, S["small"])])
        cw.append(box_w[i] * cm)
        if i < n - 1:
            cells.append(Paragraph("→", ParagraphStyle("arrow", parent=S["cell"], fontSize=14, alignment=1)))
            cw.append(arrow_w * cm)
    t = Table([cells], colWidths=cw)
    style = [("VALIGN", (0, 0), (-1, -1), "MIDDLE"),
             ("LEFTPADDING", (0, 0), (-1, -1), 5), ("RIGHTPADDING", (0, 0), (-1, -1), 5),
             ("TOPPADDING", (0, 0), (-1, -1), 6), ("BOTTOMPADDING", (0, 0), (-1, -1), 6)]
    for i in range(0, 2 * n - 1, 2):
        style += [("BOX", (i, 0), (i, 0), 0.6, ACCENT), ("BACKGROUND", (i, 0), (i, 0), HEAD)]
    t.setStyle(TableStyle(style))
    story.append(t)
    story.append(Spacer(1, 8))


C = "<font face='Consolas'>{}</font>".format

# =====================================================================================
# COPERTA ȘI CUPRINS
# =====================================================================================
story.append(Spacer(1, 3 * cm))
story.append(Paragraph("Ghid de învățare și prezentare", S["title"]))
story.append(Paragraph("Agenți LLM pentru mesajele clienților în SmartConcrete, pornind de la Zhao, Kuang și Kim (2025)", S["subtitle"]))
p("Articolul: <i>Leveraging Multi-agent System Powered by Large Language Model to Improve Transparency and Reliability "
  "in Automated Supply Chain Coordination</i>, IGLC33, 2025, pp. 681–692, DOI 10.24928/2025/0102.")
sp(10)
p("<b>Pentru cine este ghidul:</b> cei trei membri ai echipei care învață materialul și prezintă. Se citește de la cap la "
  "coadă o dată, apoi se folosește pe bucăți: Partea I înainte de a vorbi despre articol, Partea a II-a înainte de a "
  "explica implementarea, Partea a III-a la repetiția demo-ului, Partea a IV-a în seara dinaintea prezentării.")
p("<b>Cum se leagă de celelalte materiale:</b> prezentarea (<i>Prezentare_Zhao2025_SmartConcrete.pptx</i>, 33 de slide-uri, "
  "cu note), raportul tehnic (<i>Raport_Zhao2025_SmartConcrete.pdf</i>, cu toate cifrele) și scenariul demo "
  "(<i>Scenariu_demo.md</i>). Ghidul nu le înlocuiește: explică ideile din spatele lor și spune ce se spune cu voce tare.")
sp(10)
note(["Dacă nu rețineți decât un lucru: <b>articolul a arătat că trei agenți LLM pot citi emailuri și pot ține un plan la zi, "
      "dar nu a măsurat nimic. Noi am construit același sistem pentru comenzile de beton, am pus un om în buclă și am măsurat: "
      "97,7% din 177 de mesaje rezolvate corect, față de 39% cu reguli, fără halucinații.</b>"])
story.append(PageBreak())

h1("Cuprins")
toc = TableOfContents()
toc.levelStyles = [S["toc1"], S["toc2"]]
toc.dotsMinLevel = 0
story.append(toc)
story.append(PageBreak())

# =====================================================================================
# PARTEA 0: POVESTEA
# =====================================================================================
part("Povestea în cinci minute")
p("Textul de mai jos este tot proiectul, spus cu voce tare. Învățați-l întâi pe acesta: orice slide și orice întrebare se "
  "leagă de el. Pronumele „noi” înseamnă echipa.")
say([
    "Pe un șantier, informația care schimbă planul nu vine din aplicații, vine prin email și telefon: „nu e gata armătura”, "
    "„mutăm turnarea pe luni”, „mai trimiteți 5 metri cubi”. Cineva trebuie să citească mesajul și să actualizeze manual planul. "
    "Când nu o face la timp, un camion de beton pleacă degeaba sau o turnare e ratată.",
    "Articolul lui Zhao, Kuang și Kim, publicat în 2025 la conferința IGLC, propune ca această citire să o facă trei agenți LLM: "
    "unul extrage constrângerile din emailuri, unul le ține active până vine mesajul care le rezolvă, iar al treilea ajustează "
    "planul și recalculează momentul limită pentru lansarea comenzii. Autorii au arătat pe un scenariu cu stâlpi de oțel că "
    "ideea funcționează tehnic. Dar nu au măsurat nimic: nicio metrică, nicio comparație, niciun cod publicat, și planul se "
    "modifica automat, fără aprobare umană.",
    "Noi am luat această arhitectură și am adus-o în SmartConcrete, aplicația noastră de comenzi de beton. Aici furnizorul "
    "e stația de betoane, iar mesajele vin de la clienți. Am reprodus cei trei agenți în LangGraph pe un model open-source de "
    "pe serverul facultății, am făcut ca agenții doar să propună, iar dispecerul să aprobe, și am adăugat verificări deterministe "
    "pentru tot ce spune modelul.",
    "Apoi am măsurat ce nu măsurase articolul: 177 de mesaje etichetate, comparate pe trei variante. Regulile fără LLM rezolvă "
    "39% din mesaje. Un singur apel LLM rezolvă 97,7%, fără nicio comandă inventată. Cei trei agenți dau, pe mesajele pe care am "
    "putut rula, exact același rezultat ca un singur apel. Concluzia noastră onestă: câștigul vine din LLM și din verificări, nu din "
    "numărul de agenți. Și aprobarea umană e necesară: într-un caz ambiguu modelul a ales singur o comandă, iar verificările "
    "automate nu aveau cum să prindă asta.",
    "În demo veți vedea exact acest flux: un mesaj lipit în aplicație, propunerea apărută în zece secunde, aprobarea și comanda "
    "schimbată.",
])

h2("Cifrele de ținut minte")
table([
    ["Cifra", "Ce înseamnă", "Unde apare"],
    ["2025, IGLC33", "Articolul: conferința International Group for Lean Construction, ediția 33", "Slide 1, 3"],
    ["3 agenți", "Limbaj natural, constrângeri, plan; aceeași stare partajată", "Slide 8, 17"],
    ["4 săptămâni", "Orizontul planului look-ahead din Last Planner System", "Slide 3"],
    ["8.000 vs 262.144", "Tokeni de context: GPT-4 în articol vs Qwen3.8-27B la noi", "Slide 17"],
    ["177 de mesaje", "155 sintetice din șabloane cu seed fix + 22 grele, scrise manual", "Slide 25"],
    ["39,0% → 97,7%", "Acuratețe cap-coadă: reguli vs un apel LLM", "Slide 27"],
    ["0 halucinații", "Nicio comandă inexistentă, nicio valoare inventată, pe 177 de mesaje", "Slide 27"],
    ["4 greșeli", "2 date relative, 1 ambiguitate (M157), 1 etichetă greșită (M025)", "Slide 29"],
    ["11,8 s, ~2.600 tokeni", "Latența medie și tokenii pe mesaj", "Slide 30"],
    ["2 sau 3 apeluri", "Agentul 2 apelează LLM-ul doar dacă există constrângeri active", "Slide 19, demo 3b"],
    ["24 de ore", "Last responsible moment la noi: livrarea minus 24 h", "Slide 18"],
    ["16 din 16", "Teste automate: 10 xUnit (.NET) + 6 pytest (Python)", "Slide 31"],
], [3.4, 9.6, 3.6], zebra=True)

# =====================================================================================
# PARTEA I: TEORIA
# =====================================================================================
story.append(PageBreak())
part("Partea I. Teoria: ce trebuie să înțelegeți")

h1("1. Contextul: construcții, Lean și constrângeri")
h2("1.1 Lanțul de aprovizionare în construcții")
p("O lucrare de construcții depinde de livrări externe: beton, armătură, prefabricate, stâlpi de oțel. Fiecare livrare are "
  "un furnizor, un termen și condiții. Când o condiție nu e îndeplinită (nu s-a făcut recepția armăturii, plouă, lipsește un "
  "aviz), activitatea nu poate începe, iar efectul se propagă: dacă fundația nu se toarnă marți, stâlpii nu se montează joi.")
p("Articolul observă că informația despre aceste condiții circulă prin email, telefon și mesaje, nu prin sisteme. Cineva "
  "trebuie să o citească și să actualizeze planul manual. De aici: planuri care nu reflectă realitatea, întârzieri, costuri.")

h2("1.2 Lean Construction și Last Planner System")
p("<b>Lean Construction</b> aplică în construcții principiile Toyota: eliminarea risipei, flux continuu, îmbunătățire "
  "continuă. Informația greșită sau întârziată este tot risipă. <b>Last Planner System (LPS)</b> este metoda Lean de "
  "planificare, pe niveluri:")
table([
    ["Nivel", "Orizont", "Ce conține"],
    ["Graficul general", "Tot proiectul", "Etapele mari"],
    ["Planul pe faze", "Luni", "Secvența lucrărilor dintr-o fază"],
    ["Planul look-ahead", "4–6 săptămâni", "Activitățile apropiate și constrângerile lor; aici se identifică și se elimină constrângerile"],
    ["Planul săptămânal", "O săptămână", "Doar activități executabile, adică fără constrângeri active"],
], [3.6, 3.0, 10.0])
bullets([
    "<b>Constrângere</b>: orice condiție care împiedică începerea unei activități. În articol: livrare întârziată, vreme, "
    "inspecție neaprobată. La noi: armătură nerecepționată, acces blocat, pompă nepotrivită, client care amână.",
    "<b>Activitate executabilă</b>: toate constrângerile ei sunt rezolvate. Doar acestea intră în planul săptămânal.",
    "<b>Last Responsible Moment (LRM)</b>: cel mai târziu moment în care se poate lua decizia (lansa comanda) fără să "
    "întârzii lucrarea. Formula din articol: data necesară minus timpul de livrare. La noi: ora livrării minus 24 de ore, "
    "timpul de care are nevoie stația pentru producție, camioane și pompă.",
    "<b>PPC (Percent Plan Complete)</b>: procentul activităților planificate care au fost realizate; metrica clasică de "
    "fiabilitate a planului în LPS.",
])
note("Legătura cu proiectul nostru: o comandă de beton este o activitate din planul look-ahead al stației. Mesajul "
     "clientului conține constrângerea. Sistemul nostru transformă mesajul în constrângere structurată și, după aprobare, "
     "în comandă actualizată.")

h1("2. Modelele de limbaj (LLM)")
p("Un <b>Large Language Model</b> este o rețea neuronală de tip transformer antrenată să prezică următorul token dintr-un "
  "text. După antrenarea suplimentară pe instrucțiuni, poate urma cereri în limbaj natural. Nu „înțelege” ca un om și nu "
  "verifică ce spune: de aici riscul de <b>halucinație</b>, un răspuns plauzibil, dar fals.")
table([
    ["Concept", "Ce înseamnă", "Unde contează la noi"],
    ["Token", "Unitatea de text (aproximativ 3–4 caractere în română)", "Raportăm ~2.600 tokeni pe mesaj: 2.132 de intrare, 493 de ieșire"],
    ["Fereastra de context", "Cât text vede modelul într-un apel", "GPT-4 în articol: 8.000; Qwen3.8-27B: 262.144, deci încap toate comenzile deschise"],
    ["Prompt de sistem", "Instrucțiunile care definesc rolul", "Fiecare agent are promptul lui (EXTRACT_SYSTEM, REVIEW_SYSTEM, REPLY_SYSTEM)"],
    ["Ieșire structurată", "Răspunsul e constrâns pe o schemă JSON; serverul nu lasă modelul să scrie altceva", "response_format json_schema strict + validare Pydantic; fără text liber de interpretat"],
    ["Temperatură", "Cât de aleatoriu alege modelul următorul token", "0: același mesaj dă același răspuns, deci evaluarea e reproductibilă"],
    ["Reasoning effort", "Cât „gândește” modelul înainte de răspuns", "low: sarcina e extragere, nu raționament lung; latență mai mică"],
    ["Model open-source", "Greutățile sunt publice și pot fi rulate pe un server propriu", "Qwen3.8-27B pe serverul vLLM al facultății, prin API compatibil OpenAI"],
    ["Halucinație", "Răspuns plauzibil, dar fals", "Riscul principal; răspunsul nostru: verificări deterministe și aprobare umană"],
], [3.3, 6.0, 7.3])
p("Sarcina din articol și din proiect este <b>extragere de informații</b>: din text liber se obțin entități (comandă, dată, "
  "volum) și relații (constrângerea X afectează comanda Y, mesajul Z rezolvă constrângerea W). E o sarcină la care LLM-urile "
  "sunt foarte bune, dar la care greșelile sunt scumpe dacă nimeni nu le verifică.")

h1("3. Agenți și sisteme multi-agent")
p("Un <b>agent LLM</b> este un model cu un rol (promptul de sistem), o stare și, uneori, unelte. Un <b>sistem multi-agent</b> "
  "împarte o sarcină între mai mulți agenți cu roluri diferite, care comunică printr-o stare comună sau prin mesaje.")
p("<b>LangGraph</b> este biblioteca folosită și în articol și de noi. Descrie fluxul ca un <b>graf</b>: nodurile sunt agenții "
  "(funcții care primesc și întorc starea), muchiile sunt tranzițiile, iar toți agenții citesc și scriu aceeași <b>stare "
  "partajată</b> (un TypedDict în Python). Față de un lanț simplu de apeluri, graful permite <b>muchii condiționale</b> "
  "(„dacă mesajul e irelevant, oprește-te”) și cicluri.")
table([
    ["Argumente pentru mai mulți agenți", "Argumente împotrivă"],
    ["Prompturi mai scurte, fiecare cu un singur rol", "Mai multe apeluri: cost și latență mai mari"],
    ["Fiecare agent se poate testa separat", "Erorile unui agent se propagă la următorul"],
    ["Un agent poate fi înlocuit cu cod determinist (am făcut asta cu agentul 2 și 3)", "Nu e garantat că acuratețea crește; articolul nu a comparat, noi am găsit rezultat identic pe 20 de mesaje"],
], [8.3, 8.3])

h1("4. Design Science Research")
p("Metodologia articolului (Hevner et al., 2004; Peffers et al., 2007): cercetare prin <b>construirea unui artefact</b> IT "
  "care rezolvă o problemă reală, urmată de <b>evaluarea</b> lui față de obiective. Nu e un experiment clasic cu ipoteză și "
  "grup de control, dar cere ca evaluarea să arate că artefactul atinge obiectivele.")
table([
    ["Etapa", "Zhao et al. (2025)", "Proiectul nostru"],
    ["1. Problema", "Comunicare fragmentată prin email", "Modificări de comenzi de beton notate manual"],
    ["2. Obiective", "Transparență, fiabilitate", "Aceleași, plus trasabilitate și aprobare umană"],
    ["3. Design", "3 agenți GPT-4, LangGraph", "Reproducere + integrare în SmartConcrete"],
    ["4. Demonstrație", "Un scenariu (stâlpi de oțel)", "Demo live pe comenzi de beton"],
    ["5. Evaluare", "Calitativă, o figură", "Cantitativă: set de date, metrici, comparații"],
    ["6. Comunicare", "Articol IGLC33", "Prezentare, raport, cod sursă"],
], [3.2, 5.8, 7.6])
note("Etapa 5 este punctul slab al articolului și punctul de plecare al contribuției noastre. Când prezentați "
     "metodologia, spuneți asta explicit: e firul roșu al întregii prezentări.")

h1("5. Cum se evaluează un sistem de extragere")
p("Comparăm ce extrage sistemul cu etichetele corecte (<b>ground truth</b>). Pentru fiecare clasă (tip de constrângere) "
  "numărăm: <b>TP</b> (true positive) găsit corect, <b>FP</b> (false positive) raportat greșit, <b>FN</b> (false negative) ratat.")
code("Precision = TP / (TP + FP)        Recall = TP / (TP + FN)        F1 = 2 · P · R / (P + R)")
p("<b>Exemplu de calcul:</b> din 10 amânări reale, sistemul găsește 8 (TP = 8), ratează 2 (FN = 2) și mai raportează 2 "
  "amânări care nu existau (FP = 2). Precision = 8/10 = 0,80. Recall = 8/10 = 0,80. F1 = 0,80. Dacă sistemul ar raporta "
  "„amânare” la orice mesaj, recall-ul ar fi 1,0, dar precision-ul ar fi mic; F1 pedepsește ambele extreme.")
bullets([
    "<b>Macro-F1 pe tip</b>: F1 calculat pentru fiecare din cele 6 clase (5 tipuri + irelevant), apoi media simplă. "
    "Clasele rare (confirmare, 18 cazuri) contează la fel ca cele frecvente.",
    "<b>F1 pe constrângeri</b>: o constrângere e corectă dacă perechea (comandă, tip) se potrivește cu eticheta. "
    "Măsoară dacă sistemul leagă constrângerea de comanda corectă, nu doar dacă recunoaște tipul.",
    "<b>Acuratețe cap-coadă</b>: procentul de mesaje la care <i>toate</i> constrângerile și <i>toate</i> câmpurile (dată, "
    "oră, volum, constrângerea rezolvată) sunt exact corecte. Metrica cea mai strictă și cea mai apropiată de utilizare: "
    "un dispecer vrea propunerea gata de aplicat, nu „aproape corectă”.",
    "<b>Rata de halucinații</b>: propuneri cu o comandă inexistentă sau cu o valoare care nu reiese din mesaj, raportate la "
    "totalul propunerilor.",
    "<b>Baseline</b>: o soluție simplă de referință (la noi, reguli și expresii regulate). Fără baseline nu știi dacă "
    "sistemul complicat merită.",
    "<b>Ablație</b>: scoți o componentă și măsori cât se pierde. La noi: un singur apel LLM în loc de 3 agenți; "
    "promptul fără calendar.",
])

h1("6. Articolul, pe scurt")
h2("6.1 Problema și lucrările conexe")
p("Autorii pornesc de la literatura Lean: coordonarea cu furnizorii externi rămâne fragmentată, iar soluțiile anterioare "
  "fie cer date structurate, fie cer schimbarea procesului:")
table([
    ["Direcție", "Ce aduce", "Limita"],
    ["Lean Construction, LPS", "Fiabilitatea planului, eliminarea constrângerilor", "Se oprește la furnizorii externi"],
    ["Coordonare prin stimulente (Kim și Rhee, 2024)", "Aliniază deciziile constructor–fabricant", "Model economic, nu flux de informații"],
    ["Blockchain (Kim et al., 2023)", "Partajare transparentă a informației", "Cere o platformă nouă"],
    ["AI clasic (Kazeem et al., 2023)", "Comunicare îmbunătățită între părți", "Date structurate, interfețe complexe"],
    ["LLM pentru constrângeri (He et al., 2024)", "Extrage constrângeri din text", "Fără relația furnizor–constructor"],
], [5.4, 5.6, 5.6])
p("<b>Gap-ul declarat:</b> nimeni nu testase un sistem multi-agent cu LLM pentru coordonarea furnizor–constructor în "
  "construcții. Întrebarea: poate un astfel de sistem să citească comunicarea existentă și să mențină un plan executabil, "
  "actualizat automat?")

h2("6.2 Arhitectura: trei straturi")
flow([
    ("Intrări", "Emailuri, telefoane, mesaje cu furnizorii; comenzi de achiziție; specificații. Toate transformate în text."),
    ("Sistem multi-agent", "GPT-4 orchestrat cu LangChain și LangGraph; identifică constrângeri și probleme în flux."),
    ("Ieșiri", "Plan look-ahead pe 4 săptămâni, doar cu activități fără constrângeri active; comunicare sintetizată cu furnizorii."),
])
p("Exemplu de intrare din articol: <i>„Pour concrete foundation for columns A1–A5 on May 15th, contingent on weather "
  "conditions and reinforcement inspection approval.”</i> Observați că constrângerile (vremea, inspecția) sunt în text liber.")

h2("6.3 Cei trei agenți")
table([
    ["Agent", "Rol în articol", "Cum l-am tradus noi"],
    ["1. Procesare limbaj natural", "Citește emailurile și documentele și extrage constrângerile, de exemplu o livrare întârziată", "Extrage din mesajul clientului amânări, volume, anulări, restricții, confirmări; răspunde pe schemă JSON"],
    ["2. Manager de constrângeri", "Ține constrângerile active până când furnizorul trimite explicit informația de rezolvare", "Verificări deterministe pe datele reale; LLM doar dacă există constrângeri active de rezolvat"],
    ["3. Manager de plan", "Ajustează planul și recalculează last responsible moment", "Calculează LRM în cod (livrare − 24 h); LLM scrie răspunsul către client"],
], [3.6, 6.3, 6.7])
p("Toți trei scriu în aceeași stare. Graful LangGraph permite reverificarea când vine un mesaj nou: o constrângere activă "
  "așteaptă mesajul care o rezolvă.")

h2("6.4 Starea partajată")
p("Starea este ierarhică. <b>ProjectState</b> (rădăcina) conține specificațiile și planul curent, progresul, echipele și "
  "<b>SupplyChainState</b>: comenzile de achiziție, materialele, furnizorii. Decizia de design importantă: <b>constrângerile "
  "stau în obiectele pe care le afectează</b>, nu într-o listă separată. O întârziere apare direct în comanda de achiziție "
  "afectată și se propagă în plan.")
p("În SupplyChainState, piesa centrală e <b>comanda de achiziție „de calitate”</b>: are aprobări, aliniere la graficul de "
  "montaj, termen de livrare, și e lansată doar fără constrângeri active. Noi am preluat ideea: OrderConstraint are cheie "
  "străină spre Order, iar o restricție activă apare în câmpul Restricții al comenzii.")

h2("6.5 Scenariul de validare și rezultatele")
p("Montajul unor stâlpi de oțel pe o fundație de beton. Ploaia oprește turnarea fundației; inginerul și furnizorul schimbă "
  "emailuri; apare o soluție tehnică și o nouă metodă de montaj. Intrări: emailurile, un plan pe 4 săptămâni, comanda de "
  "achiziție pentru stâlpi, toate în text. Sistemul a extras întârzierea ca constrângere și soluția ca rezolvare, a legat "
  "întârzierea turnării de montajul stâlpilor (o dependență între activități) și a produs un plan actualizat.")
warn("Nu există nicio cifră: nici precizie, nici recall, nici comparație cu o soluție mai simplă, nici cost sau latență, "
     "nici utilizatori reali. Concluzia autorilor este „fezabilitate tehnică”. Corect pentru un prototip, dar nu spune cât "
     "de des greșește.")

h2("6.6 Limitări declarate și direcții viitoare")
table([
    ["Limite recunoscute de autori", "Direcții propuse de autori"],
    ["Nu citește atașamentele (desene, tabele)", "Date specifice construcțiilor și RAG specializat"],
    ["Jurnalizarea tuturor mesajelor creează zgomot la mii de emailuri", "Validarea secvențelor și o bază de date structurată"],
    ["Stocurile furnizorilor se știu doar din ce declară ei", "Sisteme expert, de tip Mixture of Experts"],
    ["GPT-4 cu 8.000 de tokeni: aproximativ 20 de subactivități deodată", ""],
], [8.3, 8.3])
note("A doua direcție, validarea și baza de date structurată, este exact ce am făcut noi: agenții lucrează pe comenzile "
     "reale din baza de date SmartConcrete, iar fiecare propunere e verificată determinist.")

h1("7. Critica noastră")
h2("7.1 Puncte forte")
bullets([
    "<b>Se pune peste procesul existent.</b> Lucrează pe emailurile pe care oamenii le trimit oricum; nu cere o platformă nouă. "
    "Pentru noi e punctul forte principal: dispecerii primesc deja mesaje pe email și telefon.",
    "<b>Roluri clare pentru agenți.</b> Extragere, gestiunea constrângerilor, plan: fiecare se poate testa separat.",
    "<b>Stare bine proiectată.</b> Constrângerile stau în obiectele afectate, deci planul și comenzile rămân consistente.",
    "<b>Metodologie și sinceritate.</b> Urmează Design Science și își declară deschis limitele.",
])
h2("7.2 Puncte slabe")
table([
    ["Problema", "De ce contează", "Răspunsul nostru"],
    ["Un singur scenariu, fără metrici", "Nu știm cât de des greșește sistemul", "177 de mesaje, 4 metrici"],
    ["Fără baseline și fără ablație", "Nu se arată că 3 agenți bat un apel LLM sau niște reguli", "Reguli vs 1 apel vs 3 agenți"],
    ["Fără cod și fără date publicate", "Rezultatul nu poate fi reprodus", "Cod în python/agents, set de date regenerabil"],
    ["Fără tratarea halucinațiilor", "Planul se modifică automat, fără aprobare umană", "Verificări deterministe + om în buclă"],
    ["Fără cost și latență", "Nu știm dacă e viabil în producție", "Tokeni și latență raportate"],
    ["Citări neglijente", "He et al. (2024) apare de două ori ca lucrări diferite; Lyu et al. (2023), citat pentru dependența de email, e despre siguranța muncitorilor din minorități etnice", "Semnalat în prezentare"],
], [4.0, 7.0, 5.6])

# =====================================================================================
# PARTEA II: IMPLEMENTAREA
# =====================================================================================
story.append(PageBreak())
part("Partea a II-a. Modul de lucru: cum funcționează implementarea")

h1("8. Harta sistemului")
p("Patru componente, fiecare cu o singură responsabilitate. Același tipar ca predicțiile de consum deja existente în "
  "aplicație: un serviciu Python separat, apelat prin HTTP.")
flow([
    ("Angular", "Ecranul „Mesaje clienți”: dispecerul lipește mesajul, vede propunerile, apasă Aplică sau Respinge."),
    (".NET (ABP)", "OrderConstraintsAppService: trimite comenzile deschise ca context, salvează propunerile, le aplică pe comandă."),
    ("Python", "Serviciu FastAPI, POST /analyze: graful LangGraph cu 3 agenți, baseline-ul cu reguli."),
    ("LLM facultate", "Qwen3.8-27B pe vLLM, API compatibil OpenAI, cheia în variabila LLM_API_KEY."),
])
h2("8.1 Ce trimite backend-ul agenților")
p("Metoda <b>Analyze</b> din OrderConstraintsAppService construiește contextul și îl trimite serviciului Python:")
bullets([
    "<b>Mesajul</b> și <b>momentul primirii</b> (implicit acum). Momentul contează pentru datele relative („mâine”, „marți”).",
    "<b>Comenzile deschise</b> din fereastra relevantă: de ieri până la 21 de zile înainte, fără cele anulate (AN) sau finalizate (FZ). "
    "Pentru fiecare: cod, client, dată, oră, volum, produs, adresă.",
    "<b>Constrângerile active</b> ale acestor comenzi (restricțiile aplicate, încă nerezolvate), cu id, comandă, tip, descriere.",
    "<b>Varianta</b> de agenți aleasă în ecran: multi_agent, single_agent sau regex.",
])
p("Răspunsul conține propunerile, avertismentele, răspunsul propus pentru client, numărul de apeluri LLM, tokenii și latența. "
  "Backend-ul salvează fiecare propunere ca OrderConstraint în starea „Propusă” și întoarce lista în ecran.")

h1("9. Cei trei agenți, în detaliu")
h2("9.1 Agentul 1: extragerea (LLM, mereu)")
p("Promptul de sistem (EXTRACT_SYSTEM, agents.py:42) definește rolul: „ești agentul de procesare a limbajului natural al "
  "unei stații de betoane”. Primește mesajul și contextul: momentul primirii cu ziua săptămânii, un calendar pe 14 zile "
  "(îmbunătățirea noastră), comenzile deschise ca JSON și mesajul.")
table([
    ["Tip", "Când", "Câmpuri cerute"],
    ["amanare", "Livrarea se mută la altă dată sau oră", "new_date (data nouă; dacă se schimbă doar ora, data comenzii), new_time dacă e precizată"],
    ["modificare_volum", "Se schimbă cantitatea", "new_volume = volumul TOTAL nou („încă 5 mc” înseamnă volumul comenzii + 5)"],
    ["anulare", "Comanda nu mai are loc", ""],
    ["restrictie", "O condiție blochează sau condiționează livrarea, fără dată nouă", "description"],
    ["confirmare", "O problemă anunțată anterior s-a rezolvat sau livrarea e confirmată explicit", ""],
    ["irelevant", "Salut, factură, ofertă, mulțumiri", "exact o intrare, order_code null"],
], [3.2, 6.0, 7.4])
p("Regulile din prompt, pe care e bine să le știți pe de rost pentru întrebări: o intrare pentru fiecare comandă afectată și "
  "fiecare schimbare (un mesaj poate avea mai multe); order_code doar din listă, identificat după client, adresă, dată sau "
  "produs dacă lipsește codul, iar dacă rămân mai multe comenzi posibile, <b>null</b>; datele relative se calculează față de "
  "momentul primirii; nu se inventează valori; <b>evidence</b> e fragmentul copiat exact din mesaj.")
p("Răspunsul e constrâns pe schema <b>ExtractedConstraint</b> (schemas.py:48): type, order_code, new_date, new_time, "
  "new_volume, description, evidence. Serverul vLLM generează doar JSON valid pe această schemă, iar Pydantic îl validează.")

h2("9.2 Agentul 2: constrângerile (cod determinist + LLM la nevoie)")
p("Are două jumătăți. Prima e <b>review_node</b>: dacă printre comenzile extrase există constrângeri active, întreabă LLM-ul, "
  "cu promptul REVIEW_SYSTEM, care constrângere extrasă rezolvă care constrângere activă („o confirmare sau o amânare care "
  "înlocuiește o restricție o pot rezolva; o restricție nouă de alt fel nu”). Dacă nu există constrângeri active, nu face "
  "niciun apel LLM. De aceea în demo pasul 3b arată 3 apeluri, iar ceilalți pași 2.")
p("A doua jumătate e <b>ground()</b> (agents.py:167), fără LLM: fiecare propunere se confruntă cu datele reale.")
table([
    ["Verificare", "Avertisment generat"],
    ["Codul comenzii nu e în lista comenzilor deschise", "„Comanda X nu există în lista comenzilor deschise.”"],
    ["Codul lipsește (null)", "„Comanda nu a putut fi identificată; alegeți-o manual.” Aplică e dezactivat"],
    ["Fragmentul citat nu apare în mesaj (comparat fără diacritice)", "„Fragmentul citat nu apare exact în mesaj; verificați extragerea.”"],
    ["Data nouă e în trecut sau invalidă", "„Data nouă este în trecut.” / „Data … nu este validă.”"],
    ["Amânare fără dată nouă", "„Amânare fără dată nouă; stabiliți data cu clientul.”"],
    ["Volum nou ≤ 0", "„Volumul nou trebuie să fie pozitiv.”"],
    ["Id de constrângere rezolvată care nu e printre cele active", "Ignorat (devine null): modelul nu poate rezolva o constrângere inventată"],
], [7.6, 9.0])

h2("9.3 Agentul 3: planul (cod determinist + LLM pentru răspuns)")
p("<b>plan()</b> (agents.py:214) calculează pentru fiecare propunere de amânare, volum sau anulare <b>momentul limită</b>: "
  "data și ora livrării (noi, dacă e amânare) minus 24 de ore (parametrul PLAN_LEAD_HOURS). La anulare contează ora inițială, "
  "pentru că producția trebuie oprită înainte de ea. Dacă momentul limită a trecut deja, adaugă avertismentul „confirmați "
  "imediat cu stația și șoferii”. Restricțiile și confirmările nu au termen.")
p("Apoi, dacă există propuneri, un apel LLM cu promptul REPLY_SYSTEM scrie răspunsul către client: 2–4 propoziții, confirmă ce "
  "s-a înțeles comandă cu comandă, nu promite nimic ce nu e în propuneri. Dispecerul îl poate copia cu un buton.")

h2("9.4 Graful")
flow([
    ("START", ""),
    ("extract", "Agentul 1, LLM"),
    ("review", "Agentul 2: LLM doar dacă există constrângeri active; apoi ground()"),
    ("plan", "Agentul 3: plan() + LLM pentru răspuns"),
    ("END", ""),
], [1.6, 2.8, 5.2, 4.4, 1.6])
p("Muchia condiționată după <b>extract</b>: dacă tot ce a extras agentul 1 este „irelevant”, graful se oprește (un singur apel "
  "LLM). <b>build_graph()</b> e la agents.py:261. Starea comună (AgentState) are: request, usage, extracted, resolutions, "
  "proposals, reply.")
note(["Numărul de apeluri LLM pe mesaj: 1 (irelevant), 2 (extragere + răspuns), 3 (plus agentul 2, când există constrângeri active).",
      "Varianta <b>single_agent</b> (ablația) face extragerea și rezolvarea într-un singur apel, apoi aceleași ground() și plan(). "
      "Varianta <b>regex</b> nu apelează LLM-ul: cuvinte-cheie și expresii regulate, o singură constrângere pe mesaj."])

h1("10. Partea .NET: entitatea și fluxul de aprobare")
h2("10.1 OrderConstraint")
p("Un tabel nou, adăugat printr-o singură migrare EF Core (AddOrderConstraints). Păstrează trei lucruri:")
table([
    ["Ce propune agentul", "De unde vine", "Ce s-a decis"],
    ["Tip, comandă (cheie străină), dată și oră nouă, volum nou, descriere, momentul limită, constrângerea activă pe care o rezolvă",
     "Mesajul complet, momentul primirii, fragmentul exact citat (evidence), varianta de agenți folosită",
     "Starea, avertismentele, cine și când (audit ABP: creat de, modificat de)"],
], [5.6, 5.5, 5.5])
p("Regula de aplicare stă în entitate, în metoda <b>ApplyTo</b> (OrderConstraint.cs:48), deci se testează fără bază de date:")
table([
    ["Tip", "Ce face ApplyTo pe comandă", "Starea după"],
    ["amanare", "Setează Date și Time (cel puțin una trebuie propusă)", "Aplicată"],
    ["modificare_volum", "Setează RequestVolume (trebuie > 0)", "Aplicată"],
    ["anulare", "Setează statusul comenzii pe cel cu codul AN (trebuie să existe)", "Aplicată"],
    ["restrictie", "Adaugă descrierea la câmpul Restrictions al comenzii (separate cu „;”)", "Activă"],
    ["confirmare", "Nu schimbă comanda; serviciul închide constrângerea activă legată (Resolve)", "Aplicată, iar restricția devine Rezolvată"],
], [3.2, 10.0, 3.4])
p("<b>Reject</b> trece din Propusă în Respinsă. <b>Resolve</b> cere starea Activă, trece în Rezolvată și scoate descrierea din "
  "câmpul Restricții al comenzii. Ambele aruncă BusinessException dacă starea nu permite (de exemplu aplicare dublă).")

h2("10.2 Stările")
flow([("Propusă", "creată de agenți"), ("Aplicată", "amânare, volum, anulare, confirmare: comanda e modificată")], [7.9, 7.9])
flow([("Propusă", "restricție"), ("Activă", "textul e în câmpul Restricții al comenzii"), ("Rezolvată", "la o confirmare a clientului sau manual, cu butonul Rezolvată")], [4.6, 5.4, 5.2])
p("Orice propunere poate fi <b>Respinsă</b>. Butonul Aplică e dezactivat când lipsesc comanda, data (la amânare) sau volumul "
  "(la modificare de volum). După Aplică sau Rezolvată, backend-ul trimite prin SignalR semnalul „DatabaseUpdated”, iar "
  "ecranul de comenzi se reîmprospătează.")
note("Diferența principală față de articol: acolo planul se modifică automat. La noi agenții doar propun. Argumentul: o "
     "greșeală înseamnă un camion de beton trimis degeaba sau o turnare ratată, iar cazul M157 din evaluare arată că "
     "verificările automate nu prind orice.")

h1("11. Ecranul „Mesaje clienți”")
bullets([
    "<b>Caseta de mesaj</b> și lista cu <b>varianta</b>: Multi-agent (3 agenți), Un singur apel LLM, Reguli (fără LLM).",
    "<b>Analizează mesajul</b>: 10–20 de secunde cu LLM. Dacă serviciul Python sau serverul LLM nu răspunde, apare un mesaj de "
    "eroare după cel mult 60 de secunde.",
    "<b>Răspuns propus pentru client</b>, cu linia de statistici: numărul de propuneri, apeluri LLM, tokeni, secunde. Butonul "
    "Copiază răspunsul.",
    "<b>Tabelul de constrângeri</b>, filtrat pe stare (Propuse, Active, Aplicate, Respinse, Rezolvate, Toate). Pe fiecare rând: "
    "tipul (colorat), comanda, valorile propuse, termenul limită (roșu dacă a trecut), avertismentele, citatul, mesajul sursă; "
    "butoanele Aplică, Respinge, iar pe restricțiile active, Rezolvată.",
])

h1("12. Îmbunătățirile față de articol")
table([
    ["Îmbunătățire", "Problema din articol", "Cum am implementat"],
    ["Om în buclă", "Planul se schimbă automat", "Stări Propusă / Aplicată / Respinsă; Aplică dezactivat dacă lipsesc date"],
    ["Verificări deterministe", "Halucinațiile nu sunt tratate", "ground(): comandă inexistentă, citat lipsă, dată în trecut, volum negativ, id inventat"],
    ["Ieșire pe schemă JSON", "Text liber, greu de procesat", "response_format json_schema strict + validare Pydantic"],
    ["Calendar în prompt", "Calculul datelor relative e lăsat modelului", "Următoarele 14 zile cu numele zilei; comutabil (AGENTS_CALENDAR=0); efect nedemonstrat"],
    ["Trasabilitate", "Transparența nu e măsurată", "Pentru fiecare modificare: mesajul, citatul exact, varianta, cine a aprobat"],
    ["Evaluare cantitativă", "Lipsește complet", "Set de date publicat, 4 metrici, baseline, ablație, analiza erorilor"],
], [3.4, 5.0, 8.2])
warn("Despre calendar spuneți mereu „ipoteză, nu rezultat”. A apărut după primele 20 de mesaje de test, unde singurele 2 "
     "greșeli erau date relative. Pe aceleași 20 de mesaje, cu și fără calendar, rezultatul a fost identic (90%), iar pe tot "
     "setul două date relative au fost tot greșite.")

h1("13. Evaluarea: ce am măsurat și ce a ieșit")
h2("13.1 Setul de date")
p("177 de mesaje generate de eval/build_dataset.py cu seed fix (oricine le regenerează identic), pe 12 comenzi fictive "
  "(C1041–C1052), toate primite joi, 26.11.2026. 155 sintetice din șabloane și 22 grele, scrise și etichetate manual. "
  "Constrângeri: 59 amânări, 38 modificări de volum, 37 restricții, 21 anulări, 18 confirmări; 23 de mesaje irelevante.")
p("Zgomot controlat: fără diacritice, greșeli de tastare, format email sau SMS, comenzi fără cod, date relative, mai multe "
  "schimbări într-un mesaj, constrângeri active de rezolvat. Subsetul greu conține ambiguități (doi clienți la aceeași adresă), "
  "cereri de comandă nouă și „jumătate din cât am comandat”.")
warn("Limită asumată: majoritatea mesajelor sunt sintetice, deci mai regulate decât cele reale. Spuneți-o înainte să vă "
     "întrebe cineva. De aceea raportăm separat subsetul greu scris de mână.")

h2("13.2 Rezultatele")
table([
    ["Variantă", "Mesaje", "Macro-F1 tip", "F1 constrângeri", "Cap-coadă", "Halucinații"],
    ["Reguli + regex", "177", "0,602", "0,469", "39,0%", "0,7%"],
    ["Un apel LLM", "177", "0,994", "0,988", "97,7%", "0%"],
    ["Un apel LLM", "primele 20", "1,000", "1,000", "90%", "0%"],
    ["Multi-agent (preliminar)", "primele 20", "1,000", "1,000", "90%", "0%"],
], [4.2, 2.4, 2.5, 2.9, 2.3, 2.3], zebra=True)
p("Multi-agentul pe tot setul nu a putut rula: serverul LLM al facultății a încetat să răspundă în timpul evaluării. Pe primele "
  "20 de mesaje, un apel și 3 agenți dau exact același rezultat.")
table([
    ["Categorie de mesaje", "Reguli + regex", "Un apel LLM"],
    ["Mai multe schimbări într-un mesaj", "0%", "100%"],
    ["Constrângere activă de rezolvat", "15%", "100%"],
    ["Comandă fără cod", "28,9%", "97,4%"],
    ["Scrise manual (grele)", "27,3%", "95,5%"],
    ["Dată relativă", "50%", "90,9%"],
    ["Fără diacritice", "51%", "100%"],
    ["Greșeli de tastare", "43%", "100%"],
], [8.0, 4.3, 4.3], zebra=True)
h2("13.3 Cele 4 greșeli ale LLM-ului")
table([
    ["Mesaj", "Ce a scris clientul", "Ce s-a întâmplat"],
    ["M008", "„… reprogramăm săptămâna viitoare, marți”", "1 decembrie corect; modelul a pus 8 decembrie"],
    ["M013", "„mutați betonul Hidro de sâmbătă marți la 7:30”", "1 decembrie corect; modelul a pus 30 noiembrie"],
    ["M157", "„Betonul pentru Bd. Muncii îl mutăm pe luni”", "Clientul are 2 comenzi acolo; modelul a ales singur C1042, deși instrucțiunea cerea null"],
    ["M025", "„la ora 11 în loc de 11:00”", "Bug în generator: ora nu se schimbă. Răspunsul „confirmare” e rezonabil; fără M025, 98,3%"],
], [1.6, 6.2, 8.8])
note("M157 e cea mai importantă greșeală: C1042 există, deci verificările deterministe nu au ce prinde. Singura protecție e "
     "dispecerul. Acest caz justifică decizia de design cu aprobare umană și e pasul 4 din demo.")
h2("13.4 Latență, resurse, teste")
bullets([
    "Latență medie 11,8 s pe mesaj cu un apel LLM (include raționamentul modelului); 95% din mesaje sub 20,4 s. Regulile răspund "
    "sub o milisecundă, dar greșesc 61% din mesaje.",
    "~2.600 tokeni pe mesaj: 2.132 de intrare (instrucțiuni, comenzi, calendar), 493 de ieșire. Serverul facultății nu are cost "
    "per token, așa că raportăm tokenii.",
    "Riscul real observat: serverul LLM comun a încetat să răspundă în timpul evaluării. O versiune de producție are nevoie de "
    "un fallback, de exemplu regulile.",
    "16 teste automate, toate trec: 10 xUnit pe ApplyTo/Reject/Resolve (amânare cu și fără oră, volum, anulare, restricție "
    "activă și rezolvată, aplicare dublă, comandă greșită sau lipsă) și 6 pytest pe graf cu LLM simulat (rutare, avertismente, "
    "termen depășit, id-uri inventate). Rulează fără bază de date și fără LLM.",
])

h1("14. Turul codului (4–5 minute, după demo)")
p("Pregătiți cele 5 fișiere deschise în taburi, în ordinea de mai jos, cu fontul mărit (Ctrl și = de 2–3 ori). Arătați codul "
  "după demo: odată ce au văzut ecranul funcționând, codul răspunde la „cum merge?”.")
table([
    ["#", "Unde", "Ce arătați și ce spuneți"],
    ["1", "agents.py:261, build_graph()", "„Cei 3 agenți din articol, ca noduri într-un graf LangGraph cu stare comună. Muchia condiționată oprește graful la mesaje irelevante.”"],
    ["2", "schemas.py:48, ExtractedConstraint", "„Modelul nu răspunde în text liber, ci pe această schemă: tip, comandă, dată, oră, volum, descriere, citat. Serverul nu îl lasă să scrie altceva.”"],
    ["3", "agents.py:167 ground(), :214 plan()", "„Adăugat de noi: tot ce spune modelul se verifică pe datele reale, fără LLM. Aici se calculează și termenul limită, livrarea minus 24 de ore.”"],
    ["4", "OrderConstraintsAppService.cs:58 Analyze; OrderConstraint.cs:48 ApplyTo", "„Backend-ul trimite doar comenzile din fereastra de 21 de zile. Comanda se schimbă doar în ApplyTo, adică doar când dispecerul aprobă.”"],
    ["5", "eval/evaluate.py:89, score()", "„177 de mesaje etichetate; aici se calculează precizia, recall-ul, F1 și acuratețea cap-coadă, pe fiecare variantă.”"],
], [0.7, 5.0, 10.9])
p("La final rulați live testele: <b>pytest</b> în python/agents și <b>dotnet test</b> pe proiectul Domain.Tests. 16 din 16 trec "
  "fără bază de date și fără LLM.")
code("cd python\\agents\n.venv\\Scripts\\python -m pytest tests\n\ncd MOPS.SmartConcrete\ndotnet test test\\MOPS.SmartConcrete.Domain.Tests")

h1("15. Dicționar articol → SmartConcrete")
table([
    ["Concept din articol", "În SmartConcrete"],
    ["Furnizor și constructor", "Stația de betoane e furnizorul; clienții (constructorii) trimit mesajele. Sensul comunicării e invers față de articol"],
    ["Comandă de achiziție", "Order: dată, oră, volum, produs, pompă, status"],
    ["Livrare", "Delivery: cantitate, camion, șofer, stație"],
    ["Constrângere", "OrderConstraint, tabel nou cu cheie străină spre comandă"],
    ["Email de la furnizor", "Mesajul clientului: email, SMS, WhatsApp, notiță după telefon"],
    ["Last responsible moment", "Data livrării minus 24 de ore pentru producție, camioane și pompă"],
    ["Plan executabil", "Comenzile actualizate după aprobarea dispecerului"],
    ["Constrângerea stă în obiectul afectat", "Restricția activă apare în câmpul Restricții al comenzii"],
], [5.6, 11.0])

# =====================================================================================
# PARTEA III: DEMO
# =====================================================================================
story.append(PageBreak())
part("Partea a III-a. Demo-ul: scenariu și repetiție")
p("Durată: aproximativ 6 minute. Controlează aplicația cel care a construit-o; un coleg citește mesajele cu voce tare. Ce arată "
  "demo-ul: un mesaj liber devine o propunere, dispecerul o aprobă, comanda se schimbă. Patru mesaje, de la simplu la greu, "
  "ultimul fiind un caz în care modelul greșește și aprobarea umană îl prinde.")

h1("16. Pregătirea")
h2("16.1 Cu o zi înainte")
numbered([
    "Rulați în SSMS <b>docs/demo_comenzi.sql</b> (migrarea AddOrderConstraints trebuie să fie aplicată). Scriptul șterge comenzile "
    "DEMO-* și creează clienții, adresele și comenzile de mai jos, cu statusul PA. Puneți data prezentării în variabila @Ziua. "
    "La final afișează comenzile create și cele 5 mesaje de demo, deja completate.",
    "Verificați că există statusul de comandă cu codul AN (anulat); fără el, Aplică pe o anulare dă eroare.",
    "Porniți serviciul de agenți (vezi comanda de mai jos), apoi HttpApi.Host și aplicația Angular: npm start din folderul "
    "MOPS.SmartConcrete\\angular (din folderul soluției .NET dă eroarea „Could not read package.json”).",
    "Deschideți două taburi în browser: <b>Comenzi</b> și <b>Mesaje clienți</b>. Pregătiți cele 5 fișiere pentru turul codului.",
    "Rulați tot demo-ul o dată, cap-coadă, și <b>înregistrați-l</b> (Win + G sau OBS): e video-ul de rezervă.",
])
table([
    ["Comandă", "Client", "Adresă", "Zi", "Oră", "Volum"],
    ["DEMO-A", "Beta Construct", "Str. Morilor 7", "ziua prezentării + 3", "10:30", "36 mc"],
    ["DEMO-B", "Gama Instal", "Bd. Industriilor 45", "+ 5", "07:00", "42 mc"],
    ["DEMO-C", "Delta Imobiliare", "Str. Lalelelor 3", "+ 4", "09:00", "60 mc"],
    ["DEMO-D1, DEMO-D2", "Alfa Residence", "Str. Fabricii 12", "+ 3 și + 6", "08:30", "30 mc"],
], [3.2, 3.2, 3.4, 3.4, 1.4, 2.0])
code("cd python\\agents\n$env:LLM_API_KEY = \"<cheia de la facultate>\"\ncls\n.venv\\Scripts\\python -m uvicorn service:app --port 8000")
warn("Cheia API stă doar în variabila de mediu a terminalului: nu în cod, nu în git, nu în slide-uri. După ce o setați, "
     "dați <b>cls</b>, ca să nu apară în înregistrare sau pe proiector. Dacă vă întreabă cineva unde e cheia, răspunsul e "
     "exact acesta.")

h2("16.2 Cu 15 minute înainte")
p("Analizați un mesaj de probă în aplicație cu varianta „Un singur apel LLM”. Dacă răspunde în 5–10 secunde, serverul merge. "
  "Dacă apare eroarea după 60 de secunde, serverul facultății nu răspunde: treceți pe video. Tema acceptă „demo live sau demo movie”.")

h1("17. Pașii, cu ce se spune")
p("Analiza durează 10–20 de secunde. Nu stați în tăcere: e timpul în care explicați ce se întâmplă în spate (agentul 1 "
  "extrage, agentul 2 verifică, agentul 3 calculează termenul).")

h2("Pasul 1 · Amânare simplă (1 minut)")
p("<b>Mesaj:</b> <i>Bună ziua, vă rog să mutați comanda DEMO-A cu o zi mai târziu, la ora 9.</i>")
p("<b>Ce apare:</b> o propunere <b>Amânare</b> pe DEMO-A, data nouă = ziua comenzii + 1, ora 09:00, termen limită cu 24 de ore "
  "înainte, citatul din mesaj; în dreapta, răspunsul propus pentru client; 2 apeluri LLM.")
p("<b>Acțiune:</b> Aplică, confirmați. În tabul Comenzi, DEMO-A are data și ora noi.")
say("„Agentul 1 a extras constrângerea, agentul 2 a verificat că DEMO-A există și că citatul apare în mesaj, agentul 3 a "
    "calculat termenul limită. Comanda se schimbă doar după ce aprob eu.”")

h2("Pasul 2 · Două schimbări, fără diacritice (1 minut)")
p("<b>Mesaj:</b> <i>Va rog frumos DEMO-B la ora 9 nu la 7, si 45 mc.</i>")
p("<b>Ce apare:</b> două propuneri pe DEMO-B: <b>Amânare</b> (aceeași zi, 09:00) și <b>Modificare volum</b> (45 mc).")
p("<b>Acțiune:</b> aplicați-le pe amândouă. Momentul potrivit pentru captura de ecran de pe slide-ul 22.")
say("„Regulile din baseline prind o singură schimbare pe mesaj; la mesajele cu mai multe schimbări au avut 0% corect. "
    "LLM-ul le-a prins pe toate în evaluare.”")

h2("Pasul 3 · Restricție, apoi rezolvarea ei (1,5 minute)")
p("<b>Mesaj 3a:</b> <i>La DEMO-C nu turnați până nu se face recepția la armătură, vă sunăm noi.</i>")
p("<b>Ce apare:</b> o propunere <b>Restricție</b> pe DEMO-C. <b>Acțiune:</b> Aplică. Cu filtrul „Active” starea e Activă, iar în "
  "Comenzi textul apare la Restricții pentru DEMO-C.")
p("<b>Mesaj 3b:</b> <i>Pentru DEMO-C: s-a făcut recepția armăturii, puteți veni cum era stabilit.</i>")
p("<b>Ce apare:</b> o propunere <b>Confirmare</b> pe DEMO-C care rezolvă restricția activă. Abia aici agentul 2 apelează LLM-ul: "
  "în dreapta se văd <b>3 apeluri</b> în loc de 2. <b>Acțiune:</b> Aplică. Restricția trece în Rezolvată și dispare din câmpul "
  "Restricții al comenzii.")
say("„Exact ideea din articol: o constrângere rămâne activă până vine mesajul care o rezolvă. Agentul 2 a lucrat doar acum, "
    "pentru că doar acum exista o constrângere activă.”")

h2("Pasul 4 · Ambiguitate: modelul greșește (1 minut)")
p("<b>Mesaj:</b> <i>Alfa Residence aici. Betonul pentru Str. Fabricii 12 îl mutăm pe luni.</i>")
p("<b>Ce poate să apară:</b> varianta corectă, o amânare cu „Comandă neidentificată” și Aplică dezactivat; sau varianta din evaluare "
  "(M157), modelul alege singur una dintre cele două comenzi. <b>Acțiune:</b> dacă alege o comandă, Respinge.")
say("„Clientul are două comenzi la aceeași adresă. În evaluare, modelul a ales singur una. Verificările automate nu au ce "
    "prinde, pentru că acea comandă există. Singura protecție e dispecerul. Asta e diferența principală față de articol, "
    "unde planul se modifică automat.”")

h2("Final (30 de secunde)")
p("Filtrul <b>Toate</b>: toate propunerile, cu starea, mesajul sursă și citatul exact.")
say("„Pentru fiecare modificare a unei comenzi știm din ce mesaj vine, ce fragment a justificat-o și cine a aprobat-o. Asta "
    "e transparența din titlul articolului, făcută concret.”")

h1("18. Dacă ceva nu merge")
table([
    ["Problemă", "Ce faceți"],
    ["„Serviciul de agenți nu răspunde”", "Serviciul Python nu e pornit: porniți-l (16.1)"],
    ["Eroare „Analiza nu a primit răspuns” după ~60 s", "Serverul facultății nu răspunde: treceți pe video sau pe „Reguli (fără LLM)”"],
    ["„Lipsește cheia API”", "LLM_API_KEY nu e setată în terminalul serviciului Python"],
    ["Modelul nu găsește comanda", "Comanda nu e în fereastra de 21 de zile sau e anulată; folosiți alta"],
    ["Eroare la Aplică pe anulare", "Lipsește statusul cu codul AN"],
    ["Modelul răspunde altfel decât aici", "E un model probabilistic; descrieți ce vedeți și treceți mai departe"],
    ["Nu apare nimic după Analizează", "Așteptați mesajul de eroare (max 60 s); nu reapăsați butonul"],
], [6.2, 10.4])
h2("Ce se poate arăta cu „Reguli (fără LLM)”")
p("Varianta cu reguli merge fără server și e utilă ca să ilustrați de ce e nevoie de LLM, nu ca înlocuitor:")
bullets([
    "Pasul 1 cu reguli pune data greșit (aceeași zi, nu ziua următoare): regulile nu înțeleg „cu o zi mai târziu”.",
    "Pasul 2 cu reguli dă o singură propunere: regulile extrag o singură constrângere pe mesaj.",
    "Pasul 3a cu reguli merge (cuvântul „armătură”), iar textul mesajului ajunge în câmpul Restricții. Pasul 3b cu reguli e "
    "clasificat greșit ca restricție (apare tot „recepția”); respingeți-l și închideți restricția cu butonul <b>Rezolvată</b>.",
    "Pasul 4 cu reguli dă, din întâmplare, „Comandă neidentificată” (clientul are două comenzi), nu pentru că ar înțelege adresa.",
])
small("Stadiul repetiției la 1 decembrie 2026: pașii 1 și 2 au mers cap-coadă cu LLM (propunere, Aplică, comanda modificată); "
      "pasul 3a a mers cu reguli, restricția a fost închisă manual; pașii 3b cu LLM și 4 rămân de refăcut când serverul facultății răspunde.")

# =====================================================================================
# PARTEA IV: PREZENTAREA
# =====================================================================================
story.append(PageBreak())
part("Partea a IV-a. Cum prezentați")

h1("19. Planul de timp și împărțirea")
p("Prezentarea are 33 de slide-uri (slide-ul 32 e demo-ul) plus turul codului. Cu 50–60 de secunde pe slide, iese planul de "
  "mai jos. Adaptați la timpul alocat: dacă aveți 20 de minute, săriți slide-urile 4, 10 și 13, iar la turul codului arătați doar "
  "fișierele 1, 3 și 4.")
table([
    ["Bloc", "Slide-uri", "Minute", "Propunere de vorbitor"],
    ["Deschidere și agendă", "1–2", "1", "Vorbitorul 1"],
    ["Partea I: articolul și critica", "3–15", "10–11", "Vorbitorul 1"],
    ["Partea a II-a: reproducere, integrare, îmbunătățiri", "16–24", "8–9", "Vorbitorul 2"],
    ["Evaluare și rezultate", "25–31", "6–7", "Vorbitorul 3 (cel care a construit aplicația)"],
    ["Demo live", "32", "6", "Vorbitorul 3 la aplicație, vorbitorul 2 citește mesajele"],
    ["Turul codului și testele", "24 (revenire)", "4–5", "Vorbitorul 3"],
    ["Concluzii și întrebări", "33", "2 + întrebări", "Toți"],
], [5.6, 2.4, 1.8, 6.8])
p("Împărțirea e o propunere. Regula care contează: fiecare vorbitor știe <b>toată</b> povestea din capitolul „Povestea în cinci "
  "minute”, pentru că întrebările nu respectă împărțirea.")

h1("20. Ce spuneți la fiecare slide")
p("Un rând pe slide: ideea de transmis și fraza cu care începeți. Nu citiți slide-ul; publicul îl citește singur în 3 secunde. "
  "Spuneți ce nu e scris pe el.")
SLIDES = [
    ("1", "Copertă", "„Prezentăm un articol din 2025 despre agenți LLM în coordonarea lanțului de aprovizionare din construcții și integrarea lui în SmartConcrete, aplicația noastră de comenzi de beton.”"),
    ("2", "Agenda", "Două părți, după cerințele temei: articolul și critica lui, apoi ce am construit, cum am evaluat și demo."),
    ("3", "Problema", "Context Lean și LPS. „Constrângerile apar în emailuri și nu ajung automat în planul look-ahead de 4 săptămâni.”"),
    ("4", "Lucrări conexe", "„Soluțiile anterioare fie rămân la nivel de model economic, fie cer o platformă nouă sau date structurate. Autorii vor ceva care se adaugă peste emailurile existente.”"),
    ("5", "Gap-ul", "O singură frază: nimeni nu testase un sistem multi-agent LLM pentru coordonarea furnizor–constructor."),
    ("6", "Metodologia", "Explicați Design Science în două fraze. Apoi: „Etapa 5, evaluarea, e cea mai slabă în articol și e punctul de plecare al contribuției noastre.”"),
    ("7", "Arhitectura", "Trei straturi; totul devine text. Citiți exemplul cu fundația A1–A5: constrângerile sunt în text liber."),
    ("8", "Agenții", "Cele trei roluri. Explicați last responsible moment: „data necesară minus timpul de livrare”."),
    ("9", "Starea partajată", "Decizia de design: constrângerile stau în obiectele afectate. „Am preluat aceeași idee: constrângerea are cheie străină spre comandă.”"),
    ("10", "Supply chain state", "Comanda „de calitate” e lansată doar fără constrângeri active. Echivalentul la noi: entitatea Order."),
    ("11", "Scenariul de test", "Stâlpi de oțel, ploaie, soluție tehnică. Sistemul a legat întârzierea turnării de montajul stâlpilor."),
    ("12", "Rezultatele articolului", "„Prototipul a funcționat, dar nu există nicio cifră.” Enumerați ce lipsește."),
    ("13", "Limitări declarate", "Patru limite, trei direcții. „A doua direcție, validarea și baza de date structurată, e exact ce am făcut noi.”"),
    ("14", "Puncte forte", "Opinia echipei. Cel mai important: se pune peste procesul existent."),
    ("15", "Puncte slabe", "Evaluarea lipsește; rezultatul nu poate fi reprodus; planul se modifică automat. Menționați citările neglijente scurt, fără să insistați. Tranziție: „Răspunsul nostru la aceste puncte slabe e Partea a II-a.”"),
    ("16", "Contribuția noastră", "Trei lucruri: reproducere, integrare cu aprobare umană, evaluare cantitativă pe 177 de mesaje."),
    ("17", "Reproducerea", "Același graf, alt model, răspuns pe schemă JSON. „Unde un calcul se poate face exact în cod, nu îl mai lăsăm modelului.”"),
    ("18", "De la articol la SmartConcrete", "„În articol constructorul primește mesaje de la furnizor. La noi e invers: stația primește mesaje de la clienți.” Cele 5 tipuri de constrângeri."),
    ("19", "Arhitectura soluției", "Patru componente. Fereastra de comenzi: de ieri până la 21 de zile, fără anulate sau finalizate."),
    ("20", "Modelul de date", "Propunerea, dovada, decizia. „Trasabilitatea e răspunsul nostru la transparența din titlul articolului.”"),
    ("21", "Fluxul de aprobare", "Stările. „Diferența principală față de articol: acolo planul se modifică automat. Noi am pus un om în buclă.”"),
    ("22", "Interfața", "Captura de ecran. Explicați ce se vede: mesaj, propuneri, avertismente, apeluri LLM, răspuns propus."),
    ("23", "Îmbunătățiri", "Cinci schimbări. La calendar: „ipoteză, nu rezultat”."),
    ("24", "Turul codului", "Doar anunțați: „După demo arătăm cinci fișiere și rulăm testele live.”"),
    ("25", "Setul de date", "177 de mesaje, cum au fost generate, ce zgomot au. Spuneți limita: sunt sintetice, mai regulate decât cele reale."),
    ("26", "Metodologia evaluării", "Trei variante, aceleași mesaje, patru metrici. Explicați precision, recall, F1 într-o frază fiecare."),
    ("27", "Rezultate", "Cifra principală: 39% → 97,7%, zero halucinații. Apoi onest: multi-agentul pe tot setul nu a putut rula, pe 20 de mesaje e identic cu un apel."),
    ("28", "Rezultate pe categorii", "„Regulile cad exact unde mesajele sunt naturale: mai multe schimbări, fără cod, scrise manual.” Datele relative rămân punctul slab și pentru LLM."),
    ("29", "Analiza erorilor", "Cele 4 greșeli. Insistați pe M157: modelul a ales o comandă dintre două, verificările nu pot prinde asta, omul da."),
    ("30", "Latență și resurse", "12 secunde sunt acceptabile pentru un dispecer. Căderea serverului e o observație utilă: producția are nevoie de fallback."),
    ("31", "Testarea codului", "Evaluarea măsoară modelul; testele verifică că o propunere aprobată schimbă exact câmpurile corecte. 16 din 16."),
    ("32", "Demo live", "Treceți la aplicație. Dacă serverul nu răspunde, porniți video-ul fără scuze lungi: „serverul comun al facultății nu răspunde acum, am înregistrat demo-ul la repetiție”."),
    ("33", "Concluzii", "Ce am arătat, ce nu am arătat, ce am învățat. Închideți cu: „Câștigul vine din LLM și din verificări; împărțirea pe agenți încă trebuie dovedită.” Apoi întrebări."),
]
table([["#", "Slide", "Ideea și fraza de început"]] + [list(r) for r in SLIDES], [0.8, 3.4, 12.4], zebra=True)

h1("21. Întrebări probabile și răspunsuri")
p("Răspunsurile sunt scurte, în ordinea în care le-ați spune. Dacă nu știți un răspuns, spuneți „nu am măsurat asta” și "
  "ce ar fi de făcut; e mai bine decât o presupunere.")
QA = [
    ("De ce nu ați folosit GPT-4, ca în articol?",
     "Am folosit resursa pusă la dispoziție de facultate: un server vLLM cu Qwen3.8-27B, open-source, prin API compatibil OpenAI. "
     "Are o fereastră de context de 262.144 de tokeni față de 8.000, deci încap toate comenzile deschise, și nu are cost per token. "
     "Rezultatele arată că un model open-source e suficient pentru extragere."),
    ("Dacă LLM-ul are 97,7%, de ce mai e nevoie de om?",
     "2,3% din 177 înseamnă 4 mesaje; în producție, la sute de mesaje pe săptămână, ar fi câteva comenzi greșite, adică camioane "
     "trimise degeaba. Cazul M157 arată o greșeală pe care verificările automate nu o pot prinde. Aprobarea durează două secunde."),
    ("Cum ați etichetat setul de date? E realist?",
     "155 de mesaje sunt generate din șabloane cu etichetele cunoscute din construcție, cu seed fix; 22 sunt scrise și etichetate manual. "
     "Limita: cele sintetice sunt mai regulate decât mesajele reale. De aceea raportăm separat subsetul greu (95,5%). Pasul următor sunt mesaje reale, anonimizate."),
    ("Dacă 3 agenți dau același rezultat ca un apel, de ce îi mai păstrați?",
     "Pentru testare separată, pentru gestiunea constrângerilor active și pentru cost: agentul 2 e apelat doar când există constrângeri active. "
     "Nu am demonstrat un câștig de acuratețe, și spunem asta deschis; articolul nu a comparat deloc."),
    ("Ce înseamnă „0 halucinații”?",
     "Nicio propunere cu o comandă inexistentă sau cu o valoare care nu reiese din mesaj, din toate propunerile pe 177 de mesaje. "
     "Regulile au avut 0,7%. Ajută schema JSON strictă și faptul că codurile comenzilor sunt în context."),
    ("De ce 24 de ore pentru momentul limită?",
     "E timpul de care are nevoie stația pentru producție, camioane și pompă. E un parametru (PLAN_LEAD_HOURS), configurabil pe stație."),
    ("Cât costă?",
     "Serverul facultății nu are cost per token, așa că raportăm tokenii: aproximativ 2.600 pe mesaj, din care 2.132 de intrare. "
     "La un furnizor comercial costul se calculează din acești tokeni; ordinul de mărime e mic față de costul unui camion trimis degeaba."),
    ("Ce se întâmplă când serverul LLM cade?",
     "Am trăit-o în timpul evaluării. Aplicația arată o eroare după cel mult 60 de secunde, iar dispecerul poate trece pe varianta cu reguli, "
     "care prinde mesajele simple. Pentru producție propunem exact acest fallback, plus un al doilea endpoint."),
    ("De ce temperatură 0 și effort low?",
     "Temperatura 0 face evaluarea reproductibilă: același mesaj dă același răspuns. Effort low pentru că sarcina e extragere, nu raționament "
     "lung, și latența contează pentru dispecer."),
    ("Ce înseamnă răspuns pe schemă JSON strictă?",
     "Serverul constrânge generarea token cu token la schema dată: răspunsul e mereu JSON valid, cu exact câmpurile cerute. Apoi Pydantic îl validează. "
     "Nu mai interpretăm text liber, cum făcea articolul."),
    ("Cum tratați datele relative, „marți”, „săptămâna viitoare”?",
     "Modelul primește momentul primirii cu ziua săptămânii și un calendar pe 14 zile. Efectul nu e demonstrat: 2 din cele 4 erori sunt tot date relative. "
     "Rămâne punctul slab."),
    ("Ce ați reprodus exact din articol, dacă nu există cod?",
     "Arhitectura: cei trei agenți cu rolurile lor, starea partajată, graful LangGraph, ideea constrângerii active până la rezolvare și momentul limită. "
     "Scenariul lor nu e reproductibil fără date, așa că am construit un set nou, în domeniul nostru."),
    ("Cu ce diferă de un chatbot?",
     "Nu conversează. Produce înregistrări structurate legate de comenzi reale, verificate pe baza de date și aprobate de un om. Răspunsul către client e doar un text propus."),
    ("Mesajele cu atașamente, poze, PDF?",
     "Nu le citim, la fel ca articolul. E o limită declarată."),
    ("Unde e cheia API? E în cod?",
     "Nu. Stă într-o variabilă de mediu a terminalului în care rulează serviciul Python și nu e în git."),
    ("Cum ați testa pe mesaje reale?",
     "Export anonimizat din dispecerat, etichetare manuală de două persoane, apoi aceeași evaluare. Scriptul de evaluare e gata."),
]
for q, a in QA:
    story.append(KeepTogether([Paragraph(f"<b>{q}</b>", S["h3"]), Paragraph(a, S["p"])]))

h1("22. Sfaturi pentru ziua prezentării")
bullets([
    "<b>Spuneți limitele înainte să fie întrebate.</b> Multi-agentul pe 20 de mesaje, setul sintetic, calendarul nedemonstrat: "
    "spuse de voi sunt rigoare; descoperite de evaluator sunt puncte slabe.",
    "<b>Nu citiți slide-urile.</b> Fiecare slide are o frază-titlu care spune mesajul; voi adăugați de ce și cum.",
    "<b>Faceți legătura cu articolul la fiecare pas al demo-ului</b>: „ca în articol”, „spre deosebire de articol”. Asta arată că "
    "ați înțeles, nu doar că ați programat.",
    "<b>La demo, vorbiți în timpul așteptării.</b> 10–20 de secunde de tăcere par mult; explicați ce face fiecare agent.",
    "<b>Dacă modelul răspunde altfel</b> decât la repetiție, descrieți ce vedeți și treceți mai departe. E un model probabilistic; "
    "pasul 4 e construit exact pentru asta.",
    "<b>Font mărit</b> în browser și în editor (Ctrl și =). Închideți notificările. Ascundeți cheia API cu cls.",
    "<b>Repetiția e obligatorie</b>, cu o zi înainte, cu înregistrare. Serverul facultății a căzut de două ori în timpul lucrului nostru.",
    "<b>Întrebările</b>: cel care știe răspunde, ceilalți nu intervin peste. Dacă nu știți, spuneți ce ați măsura.",
])
h2("Lista de verificare din dimineața prezentării")
table([
    ["", "Ce verificați"],
    ["□", "Scriptul demo_comenzi.sql rulat din nou, cu data prezentării în @Ziua; comenzile DEMO-* vizibile în Comenzi"],
    ["□", "Serviciul Python pornit, cheia setată, cls dat; HttpApi.Host și Angular pornite; login făcut"],
    ["□", "Mesaj de probă analizat cu „Un singur apel LLM”: răspuns în sub 20 de secunde"],
    ["□", "Video-ul de rezervă deschis într-un player, pus pe pauză la început"],
    ["□", "Cele 5 fișiere din turul codului deschise în taburi, în ordine, font mărit"],
    ["□", "Terminalele pentru pytest și dotnet test deschise în folderele corecte"],
    ["□", "Prezentarea deschisă; numele echipei pe copertă; captura de ecran pe slide-ul 22"],
    ["□", "Mesajele de demo la îndemână (ieșirea scriptului SQL sau acest ghid), pentru cel care le citește"],
], [0.8, 15.8])

# =====================================================================================
# GLOSAR
# =====================================================================================
story.append(PageBreak())
part("Glosar")
GLOSSARY = [
    ("ABP Framework", "Cadrul .NET pe care e construit SmartConcrete: module, permisiuni, audit, API generat automat."),
    ("Ablație", "Experiment în care scoți o componentă și măsori cât se pierde (un apel LLM în loc de 3 agenți; fără calendar)."),
    ("Agent LLM", "Un model de limbaj cu un rol (prompt de sistem), o stare și, uneori, unelte."),
    ("Baseline", "Soluția simplă de referință față de care se compară sistemul: la noi, reguli și expresii regulate."),
    ("Cap-coadă (end-to-end)", "Mesaj la care toate constrângerile și toate câmpurile sunt exact corecte."),
    ("Constrângere", "Condiție care împiedică începerea unei activități; la noi, orice schimbare sau condiție cerută de client pe o comandă."),
    ("Design Science Research", "Metodologie: construiești un artefact IT care rezolvă o problemă reală și îl evaluezi față de obiective."),
    ("EF Core, migrare", "Entity Framework Core gestionează baza de date; o migrare e un pas versionat de schimbare a schemei."),
    ("F1, precision, recall", "Precision: cât din ce raportezi e corect. Recall: cât din ce trebuia găsit ai găsit. F1: media lor armonică."),
    ("FastAPI, uvicorn", "Biblioteca Python pentru serviciul HTTP și serverul care îl rulează."),
    ("Fereastra de context", "Cât text (în tokeni) poate vedea modelul într-un singur apel."),
    ("Ground truth", "Etichetele corecte cu care se compară răspunsul sistemului."),
    ("Halucinație", "Răspuns plauzibil, dar fals: o comandă inexistentă, o valoare care nu e în mesaj."),
    ("IGLC", "International Group for Lean Construction; conferința anuală la care a apărut articolul (ediția 33, 2025)."),
    ("json_schema strict", "Mod de răspuns în care serverul LLM constrânge generarea la o schemă JSON dată."),
    ("LangGraph", "Bibliotecă Python care descrie fluxul de agenți ca un graf cu stare partajată."),
    ("Last Planner System (LPS)", "Metoda Lean de planificare pe niveluri; planul look-ahead de 4–6 săptămâni elimină constrângerile."),
    ("Last Responsible Moment (LRM)", "Cel mai târziu moment în care se poate lua decizia fără a întârzia lucrarea; la noi, livrarea minus 24 de ore."),
    ("LLM", "Large Language Model: rețea neuronală transformer antrenată să prezică următorul token."),
    ("Macro-F1", "Media F1 pe clase, fiecare clasă contând la fel, indiferent cât de frecventă e."),
    ("Om în buclă (human-in-the-loop)", "Sistemul propune, omul decide; nicio comandă nu se schimbă fără aprobare."),
    ("Pydantic", "Bibliotecă Python de validare a datelor pe scheme; schemele noastre devin și schema JSON pentru LLM."),
    ("Qwen3.8-27B", "Modelul open-source folosit, cu 27 de miliarde de parametri, rulat pe serverul vLLM al facultății."),
    ("Reasoning effort", "Cât raționează modelul înainte de răspuns (low, medium, high)."),
    ("SignalR", "Mecanism .NET de notificare în timp real; reîmprospătează ecranul de comenzi după Aplică."),
    ("Stare partajată", "Structura de date citită și scrisă de toți agenții (TypedDict în LangGraph)."),
    ("Temperatură", "Parametru al generării: 0 înseamnă răspuns determinist."),
    ("Token", "Unitatea de text a modelului, aproximativ 3–4 caractere."),
    ("vLLM", "Server open-source de inferență pentru LLM-uri, cu API compatibil OpenAI."),
]
table([["Termen", "Explicație"]] + [list(g) for g in GLOSSARY], [4.6, 12.0], zebra=True)

small("Generat din docs/make_ghid.py. Cifrele provin din eval/results și din prezentare; după o evaluare nouă, actualizați "
      "ambele. Materiale conexe: Prezentare_Zhao2025_SmartConcrete.pptx, Raport_Zhao2025_SmartConcrete.pdf, Scenariu_demo.md, demo_comenzi.sql.")


# =====================================================================================
# DOCUMENT
# =====================================================================================
class GuideDoc(SimpleDocTemplate):
    def afterFlowable(self, flowable):
        if isinstance(flowable, Paragraph):
            name = flowable.style.name
            if name == "part":
                self.notify("TOCEntry", (0, flowable.getPlainText(), self.page))
            elif name == "h1":
                text = flowable.getPlainText()
                if text != "Cuprins":
                    self.notify("TOCEntry", (1, text, self.page))


def on_page(canvas, doc):
    canvas.saveState()
    canvas.setFont("Arial", 8.5)
    canvas.setFillColor(MUTED)
    canvas.drawString(2.2 * cm, 1.2 * cm, "Ghid de învățare și prezentare · Zhao et al. (2025) · SmartConcrete")
    canvas.drawRightString(A4[0] - 2.2 * cm, 1.2 * cm, str(doc.page))
    canvas.restoreState()


doc = GuideDoc(OUT, pagesize=A4, leftMargin=2.2 * cm, rightMargin=2.2 * cm, topMargin=2.0 * cm, bottomMargin=2.0 * cm,
               title="Ghid de învățare și prezentare: agenți LLM în SmartConcrete", author="Echipa SmartConcrete")
doc.multiBuild(story, onFirstPage=on_page, onLaterPages=on_page)
print("Scris:", OUT)
