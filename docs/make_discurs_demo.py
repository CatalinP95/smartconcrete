"""Generează foaia cu discursul pentru demo (PDF): ce fac și ce spun, pas cu pas.

Rulare:  python docs/make_discurs_demo.py docs/Discurs_demo.pdf
"""
import sys

from reportlab.lib import colors
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle
from reportlab.lib.units import cm
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import KeepTogether, Paragraph, SimpleDocTemplate, Spacer, Table, TableStyle

OUT = sys.argv[1] if len(sys.argv) > 1 else "docs/Discurs_demo.pdf"

F = "C:/Windows/Fonts/"
pdfmetrics.registerFont(TTFont("Arial", F + "arial.ttf"))
pdfmetrics.registerFont(TTFont("Arial-Bold", F + "arialbd.ttf"))
pdfmetrics.registerFont(TTFont("Arial-Italic", F + "ariali.ttf"))
pdfmetrics.registerFont(TTFont("Arial-BoldItalic", F + "arialbi.ttf"))
pdfmetrics.registerFontFamily("Arial", normal="Arial", bold="Arial-Bold", italic="Arial-Italic", boldItalic="Arial-BoldItalic")

INK = colors.HexColor("#1F2A33")
MUTED = colors.HexColor("#4A5560")
ACCENT = colors.HexColor("#1F5F8B")
DO_BG = colors.HexColor("#E8EEF3")
LINE = colors.HexColor("#D6D0C6")

base = ParagraphStyle("base", fontName="Arial", fontSize=11, leading=15.5, textColor=INK, spaceAfter=4)
S = {
    "title": ParagraphStyle("title", parent=base, fontName="Arial-Bold", fontSize=18, leading=23, spaceAfter=4),
    "sub": ParagraphStyle("sub", parent=base, fontSize=10, leading=14, textColor=MUTED, spaceAfter=10),
    "h": ParagraphStyle("h", parent=base, fontName="Arial-Bold", fontSize=12.5, leading=16, textColor=ACCENT, spaceBefore=10, spaceAfter=3, keepWithNext=1),
    "do": ParagraphStyle("do", parent=base, fontName="Arial-Bold", fontSize=9.5, leading=13, spaceAfter=0),
    "say": ParagraphStyle("say", parent=base, fontSize=11, leading=15.5, spaceAfter=0),
    "note": ParagraphStyle("note", parent=base, fontName="Arial-Italic", fontSize=9.5, leading=13, textColor=MUTED, spaceAfter=0),
}

story = []
W = 17.4
_pending = []  # titlul de secțiune așteaptă primul bloc, ca să nu rămână singur la finalul paginii


def h(t): _pending.append(Paragraph(t, S["h"]))


def _emit(items):
    story.append(KeepTogether(_pending + items))
    _pending.clear()


def step(do, say, note=None):
    """Un bloc: rândul „FAC” pe fundal, apoi textul de spus; nu se rupe între pagini."""
    rows = [[Paragraph("FAC", S["do"]), Paragraph(do, S["do"])],
            [Paragraph("SPUN", S["do"]), Paragraph(say, S["say"])]]
    if note:
        rows.append([Paragraph("", S["note"]), Paragraph(note, S["note"])])
    t = Table(rows, colWidths=[1.4 * cm, (W - 1.4) * cm])
    style = [
        ("VALIGN", (0, 0), (-1, -1), "TOP"),
        ("BACKGROUND", (0, 0), (-1, 0), DO_BG),
        ("LINEBELOW", (0, -1), (-1, -1), 0.4, LINE),
        ("LEFTPADDING", (0, 0), (-1, -1), 5), ("RIGHTPADDING", (0, 0), (-1, -1), 5),
        ("TOPPADDING", (0, 0), (-1, -1), 4), ("BOTTOMPADDING", (0, 0), (-1, -1), 4),
    ]
    t.setStyle(TableStyle(style))
    _emit([t, Spacer(1, 5)])


def footer(canvas, doc):
    canvas.saveState()
    canvas.setFont("Arial", 8)
    canvas.setFillColor(MUTED)
    canvas.drawString(1.8 * cm, 1.1 * cm, "Discursul pentru demo · SmartConcrete, Mesaje clienți")
    canvas.drawRightString(A4[0] - 1.8 * cm, 1.1 * cm, f"pagina {doc.page}")
    canvas.restoreState()


def legend(rows, widths):
    data = [[Paragraph(c, S["do"] if j == 0 else S["note"]) for j, c in enumerate(r)] for r in rows]
    t = Table(data, colWidths=[w * cm for w in widths])
    t.setStyle(TableStyle([
        ("VALIGN", (0, 0), (-1, -1), "TOP"), ("LINEBELOW", (0, 0), (-1, -1), 0.3, LINE),
        ("LEFTPADDING", (0, 0), (-1, -1), 5), ("RIGHTPADDING", (0, 0), (-1, -1), 5),
        ("TOPPADDING", (0, 0), (-1, -1), 3), ("BOTTOMPADDING", (0, 0), (-1, -1), 3),
    ]))
    _emit([t, Spacer(1, 6)])


story.append(Paragraph("Discursul pentru demo", S["title"]))
story.append(Paragraph("Mesajele sunt în demo_mesaje.txt (le lipesc, nu le tastez). Varianta rămâne „Multi-agent (3 agenți)”. "
                       "Spun ce urmează să fac înainte să dau click. În cele 10–20 de secunde de așteptare vorbesc, nu tac.", S["sub"]))

h("Harta ecranului: unde apăs")
legend([
    ["Mesaje clienți", "Meniul din stânga, intrarea „Mesaje clienți” (plicul). Sus: caseta mare de text. Sub ea: lista cu varianta și butonul "
                       "albastru „Analizează mesajul”. În dreapta: „Răspuns propus pentru client” și linia cu propuneri · apeluri LLM · tokeni · secunde."],
    ["Tabelul Constrângeri", "Jos, pe același ecran. Butoanele-filtru din antet: Toate / Propuse / Active / Aplicate / Respinse / Rezolvate. "
                             "Pe fiecare rând, coloana Acțiuni: verde „Aplică” (apoi confirm în fereastra care apare), roșu „Respinge”; la cele active, „Rezolvată”."],
    ["Comenzi", "Meniul din stânga, „Comenzi”. În caseta de căutare „Client, cod, produs, adresă…” e scris DEMO, ca să văd doar comenzile de demo. "
                "Coloanele de urmărit: Data, Ora, Volum, Restricții."],
    ["Terminal B", "Fereastra de PowerShell deschisă în python\\agents (și una în MOPS.SmartConcrete pentru dotnet test)."],
    ["VS Code", "Cele cinci fișiere deja deschise în taburi; caut funcția cu Ctrl+F."],
], [3.2, W - 3.2])

h("Cele trei variante din listă (ce aleg și ce înseamnă)")
legend([
    ["Multi-agent (3 agenți)", "Varianta din articol și cea pe care o folosesc în demo. Agentul 1 (un apel la model) extrage constrângerile din mesaj. "
                               "Agentul 2 verifică în cod propunerile pe comenzile reale și, doar dacă comanda are restricții active, face un apel la model "
                               "ca să decidă ce rezolvă mesajul. Agentul 3 calculează în cod termenul limită și face un apel la model pentru răspunsul "
                               "către client. De obicei 2 apeluri; 3 când există restricții active; 1 când mesajul e irelevant."],
    ["Un singur apel LLM", "Ablația: un singur prompt face extragerea și rezolvarea restricțiilor deodată, apoi aceleași verificări și același termen "
                           "limită, în cod. Un apel, fără răspuns propus către client. În evaluare, pe primele 20 de mesaje, a dat același rezultat "
                           "ca multi-agentul; o arăt doar dacă mă întreabă „de ce trei agenți?”."],
    ["Reguli (fără LLM)", "Fără model: cuvinte-cheie pentru tip, expresii regulate pentru dată, oră și volum, o singură constrângere pe mesaj. "
                          "Instant, merge fără server, zero apeluri. E referința din evaluare (39% față de 97,7%) și planul de rezervă dacă "
                          "serverul cade. O arăt la pasul 2, pe același mesaj, ca să se vadă diferența."],
], [3.2, W - 3.2])

h("Introducere (15 secunde)")
step("Browserul e pe tabul Mesaje clienți, caseta goală.",
     "Colegii v-au arătat articolul și ce am construit. Eu vă arăt cum merge. Ecranul se numește „Mesaje clienți”: dispecerul "
     "lipește aici un mesaj primit de la un client, iar sistemul propune modificări ale comenzilor. Important: nimic nu se "
     "schimbă fără aprobarea dispecerului.")

h("Pasul 1 · Amânare simplă (1,5 minute)")
step("Lipesc mesajul [1]. Apăs Analizează.",
     "Mesajul e de la Beta Construct: cer să mutăm comanda DEMO-A cu o zi mai târziu, la ora 9. În timp ce așteptăm: backend-ul "
     "a trimis serviciului Python mesajul și comenzile deschise din următoarele trei săptămâni. Primul agent citește mesajul și "
     "extrage ce se cere. Al doilea verifică pe comenzile reale: comanda există, citatul chiar apare în mesaj, data nu e în trecut. "
     "Al treilea calculează până când trebuie confirmată schimbarea: cu 24 de ore înainte de livrare, cât ne trebuie pentru "
     "producție, camioane și pompă.")
step("Când apare propunerea, arăt cu mouse-ul: data, ora, termenul limită, citatul, răspunsul din dreapta.",
     "A apărut o propunere de amânare pe DEMO-A: data nouă, ora 9, termenul limită și citatul exact din mesaj. În dreapta e un "
     "răspuns propus pentru client, pe care îl pot copia și trimite. Au fost două apeluri la model și a durat cam "
     "atâtea secunde cât ați văzut.")
step("Apăs Aplică, confirm. Trec pe tabul Comenzi și arăt DEMO-A.",
     "Comanda s-a schimbat abia acum, după ce am aprobat eu. Asta e diferența principală față de articol, unde planul se "
     "modifica automat.",
     "Dacă în Comenzi nu s-a actualizat singur: dau refresh la pagină.")

h("Pasul 2 · Două schimbări, fără diacritice (1,5 minute)")
step("Revin pe Mesaje clienți. Lipesc mesajul [2]. Apăs Analizează.",
     "Un mesaj scris în grabă, fără diacritice, cu două schimbări în aceeași propoziție: ora și cantitatea.")
step("Când apar cele două propuneri, le aplic pe amândouă.",
     "Două propuneri pe DEMO-B: amânare la ora 9 și volum nou, 45 de metri cubi. Le aplic pe amândouă.")
step("Schimb varianta pe „Reguli (fără LLM)”. Lipesc din nou mesajul [2]. Apăs Analizează.",
     "Înainte să folosim modelul de limbaj, am construit o variantă clasică, cu reguli și cuvinte-cheie, ca referință. Pe același "
     "mesaj răspunde instant, dar nu găsește nimic: nu are cuvintele-cheie. În evaluare, la mesajele cu mai multe schimbări, "
     "regulile au avut zero la sută, modelul o sută la sută.")
step("Pun varianta înapoi pe „Multi-agent (3 agenți)”.", "Revin la varianta cu agenți.")

h("Pasul 3a · Restricție (45 de secunde)")
step("Lipesc mesajul [3a]. Apăs Analizează.",
     "Delta Imobiliare ne spune să nu turnăm până nu se face recepția la armătură. Nu e o dată nouă, e o condiție.")
step("Apăs Aplică. Apăs filtrul „Active”. Trec pe Comenzi și arăt coloana Restricții la DEMO-C.",
     "O propunere de tip restricție. O aplic: nu modifică programarea, dar rămâne activă pe comandă. Uitați, textul a apărut "
     "la Restricții pe DEMO-C. Exact ideea din articol: constrângerea stă pe obiectul afectat până se rezolvă.")

h("Pasul 3b · Confirmare (45 de secunde)")
step("Revin pe Mesaje clienți. Lipesc mesajul [3b]. Apăs Analizează.",
     "Același client anunță că s-a făcut recepția armăturii.")
step("Arăt în dreapta „3 apeluri LLM”. Apăs Aplică. Apăs filtrul „Rezolvate”. Trec pe Comenzi.",
     "O propunere de confirmare, care rezolvă restricția activă. Observați: trei apeluri la model, nu două ca până acum. "
     "Al doilea agent a fost chemat pentru că pe această comandă exista o restricție activă și el decide dacă mesajul o "
     "rezolvă. Când nu există restricții active, nu îl chemăm, ca să coste mai puțin. După aplicare, restricția a dispărut "
     "de pe comandă.")

h("Pasul 4 · Ambiguitate (1 minut)")
step("Lipesc mesajul [4]. Apăs Analizează.",
     "Alfa Residence are două comenzi la aceeași adresă, în zile diferite, și nu spune la care se referă. Mesajul e ambiguu "
     "intenționat, ca să vedem ce face sistemul.")
step("Dacă scrie „Comandă neidentificată” și Aplică e dezactivat:",
     "Modelul a lăsat comanda neidentificată, cum îi cere instrucțiunea, iar butonul Aplică e dezactivat. Dispecerul trebuie "
     "să sune clientul. Sistemul nu ghicește.")
step("Dacă a ales singur o comandă: apăs Respinge.",
     "Modelul a ales singur una dintre cele două comenzi. Comanda există, deci verificările automate nu au ce prinde. Singura "
     "protecție e dispecerul: o resping. În evaluare a făcut exact asta la un mesaj din 177.")
step("Oricare variantă a ieșit:",
     "Asta justifică aprobarea umană. Modelul a avut 97,7% corect în evaluare; restul de 2,3% înseamnă patru mesaje din 177, "
     "iar o greșeală în producție e un camion de beton trimis degeaba.")

h("Final (30 de secunde)")
step("Apăs filtrul „Toate”.",
     "Aici e tot istoricul: pentru fiecare modificare știm din ce mesaj vine, ce a citat modelul, ce variantă a fost folosită, "
     "când a fost primit mesajul și cine a aprobat. Asta e transparența pe care articolul o promite, dar nu o măsoară.")

h("Dovezile (3 minute, dacă e timp)")
step("Trec în Terminal B. Rulez: .venv\\Scripts\\python -m pytest tests",
     "Șase teste Python, cu modelul simulat, verifică graful și verificările deterministe. Trec în mai puțin de o secundă.")
step("Rulez: dotnet test test\\MOPS.SmartConcrete.Domain.Tests --filter OrderConstraint --nologo",
     "Zece teste .NET verifică regulile care schimbă comanda: amânare, volum, anulare, restricție activă și rezolvată. Rulează "
     "fără bază de date și fără model.")
step("Rulez: .venv\\Scripts\\python eval\\evaluate.py --modes regex",
     "Același script de evaluare, pe 177 de mesaje etichetate: varianta cu reguli are 39% corect cap-coadă. Pentru model, "
     "rezultatele salvate în eval/results dau 97,7%, cu zero halucinații.")
step("Deschid tabul http://localhost:8000/docs, desfășor POST /analyze.",
     "Acesta e contractul dintre .NET și Python: .NET trimite mesajul, comenzile și restricțiile active; Python întoarce "
     "propunerile, răspunsul propus, numărul de apeluri și tokenii.")

h("Codul (3 minute)")
step("VS Code, agents.py, Ctrl+F: def build_graph",
     "Cei trei agenți din articol sunt trei noduri într-un graf LangGraph, cu o stare comună. Muchia condiționată oprește "
     "graful după primul agent când mesajul nu cere nimic.")
step("schemas.py, Ctrl+F: class ExtractedConstraint",
     "Modelul nu răspunde în text liber, ci pe această schemă: tip, comandă, dată, oră, volum, descriere și citat. Serverul "
     "îl constrânge să genereze exact aceste câmpuri. Câmpul evidence e citatul pe care l-ați văzut în tabel.")
step("agents.py, Ctrl+F: def ground, apoi def plan",
     "Partea pe care am adăugat-o față de articol: tot ce spune modelul se verifică pe datele reale, fără model. "
     "Avertismentul „comandă neidentificată” de la pasul 4 vine de aici. Termenul limită se calculează tot în cod: livrarea "
     "minus 24 de ore.")
step("OrderConstraint.cs, Ctrl+F: ApplyTo",
     "Comanda se schimbă doar aici, și aici se ajunge doar din butonul Aplică. Restricția nu se aplică pe dată, ci rămâne "
     "activă pe comandă până la confirmare.")
step("OrderConstraintsAppService.cs, Ctrl+F: Analyze",
     "Backend-ul trimite agenților doar comenzile din fereastra de trei săptămâni și restricțiile lor active, apoi salvează "
     "fiecare propunere ca „Propusă”. Modelul nu atinge niciodată baza de date.")

h("Încheiere")
step("Închid VS Code, las browserul pe filtrul „Toate”.",
     "Atât din partea mea. Rezultatele complete și limitele le prezintă colegii. Vă răspund cu plăcere la întrebări.")

h("Dacă ceva nu merge")
step("Serverul nu răspunde în 30 de secunde sau apare 503:",
     "Serverul de model al facultății nu răspunde acum; s-a mai întâmplat și în timpul evaluării. Vă arăt înregistrarea "
     "repetiției de ieri, pe exact aceiași pași.",
     "Pornesc video-ul și comentez peste el cu același text.")
step("Modelul răspunde altfel decât mă așteptam:",
     "Descriu ce văd pe ecran și merg mai departe. Nu mă contrazic cu ecranul, nu mă scuz.")

doc = SimpleDocTemplate(OUT, pagesize=A4, leftMargin=1.8 * cm, rightMargin=1.8 * cm, topMargin=1.6 * cm, bottomMargin=1.6 * cm,
                        title="Discursul pentru demo – SmartConcrete", author="Echipa SmartConcrete")
doc.build(story, onFirstPage=footer, onLaterPages=footer)
print("scris", OUT)
