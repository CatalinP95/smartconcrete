"""Generează setul de evaluare: eval/orders.json și eval/dataset.jsonl.

Determinist (seed fix), deci oricine regenerează exact aceleași mesaje.
- ~150 de mesaje sintetice din șabloane, cu zgomot controlat (fără diacritice, greșeli, email/SMS)
- ~20 de mesaje grele scrise de mână (ambiguități, date relative, mai multe schimbări)
Fiecare mesaj are eticheta corectă ("gold") și etichete de categorie ("tags").
"""
import json
import random
import unicodedata
from pathlib import Path

HERE = Path(__file__).parent
RECEIVED_DAY = "2026-11-26"  # joi

ORDERS = [
    {"order_code": "C1041", "client": "Constructim SRL", "date": "2026-11-27", "time": "08:00", "volume": 24, "product": "C25/30", "address": "Str. Fabricii 12, Cluj-Napoca"},
    {"order_code": "C1042", "client": "Alfa Residence", "date": "2026-11-27", "time": "10:30", "volume": 36, "product": "C30/37", "address": "Bd. Muncii 50, Cluj-Napoca"},
    {"order_code": "C1043", "client": "Popescu Ion", "date": "2026-11-28", "time": "07:30", "volume": 8, "product": "C16/20", "address": "Sat Florești nr. 210"},
    {"order_code": "C1044", "client": "BetaBuild SA", "date": "2026-11-30", "time": "09:00", "volume": 60, "product": "C35/45", "address": "Zona Industrială Vest, hala 3"},
    {"order_code": "C1045", "client": "Constructim SRL", "date": "2026-12-01", "time": "08:00", "volume": 18, "product": "C20/25", "address": "Str. Observatorului 5, Cluj-Napoca"},
    {"order_code": "C1046", "client": "Grand Mall Dev", "date": "2026-12-01", "time": "13:00", "volume": 90, "product": "C30/37", "address": "Calea Turzii 200, Cluj-Napoca"},
    {"order_code": "C1047", "client": "Moldovan Vasile", "date": "2026-11-27", "time": "14:00", "volume": 5, "product": "C12/15", "address": "Str. Viilor 3, Baciu"},
    {"order_code": "C1048", "client": "Agro Silo SRL", "date": "2026-12-02", "time": "07:00", "volume": 42, "product": "C25/30", "address": "DN1 km 482"},
    {"order_code": "C1049", "client": "Alfa Residence", "date": "2026-12-03", "time": "08:30", "volume": 30, "product": "C30/37", "address": "Bd. Muncii 50, Cluj-Napoca"},
    {"order_code": "C1050", "client": "Spitalul Județean", "date": "2026-12-04", "time": "06:30", "volume": 15, "product": "C25/30 XC2", "address": "Str. Clinicilor 3, Cluj-Napoca"},
    {"order_code": "C1051", "client": "Hidro Construct", "date": "2026-11-28", "time": "11:00", "volume": 20, "product": "C20/25", "address": "Baraj Tarnița"},
    {"order_code": "C1052", "client": "Pop Maria", "date": "2026-12-02", "time": "15:00", "volume": 6, "product": "C16/20", "address": "Str. Lalelelor 8, Florești"},
]
BY_CODE = {o["order_code"]: o for o in ORDERS}

# Cum se referă clientul la ziua comenzii (relativ la joi, 26.11.2026).
DAY_REF = {
    "2026-11-27": "de mâine", "2026-11-28": "de sâmbătă", "2026-11-30": "de luni",
    "2026-12-01": "de marți", "2026-12-02": "de miercuri", "2026-12-03": "de joia viitoare",
    "2026-12-04": "de vineri 4 decembrie",
}
NEW_DATES = [
    ("mâine", "2026-11-27"), ("poimâine", "2026-11-28"), ("sâmbătă", "2026-11-28"),
    ("luni", "2026-11-30"), ("marți", "2026-12-01"), ("miercuri", "2026-12-02"),
    ("pe 3 decembrie", "2026-12-03"), ("pe 04.12", "2026-12-04"), ("pe 2 dec.", "2026-12-02"),
    ("pe 7 decembrie", "2026-12-07"), ("săptămâna viitoare, marți", "2026-12-01"),
]
NEW_TIMES = [("", None), ("", None), (" la ora 10", "10:00"), (" la 7:30", "07:30"), (" pe la 13", "13:00"), (", dimineața la 8", "08:00")]

RESTRICTIONS = [
    ("armatura", "nu turnați până nu se face recepția la armătură, vă sunăm noi", "Armătura nu e recepționată"),
    ("acces", "accesul în șantier e doar prin poarta din spate, camioanele de peste 8 m nu încap", "Acces limitat pentru camioane mari"),
    ("pompa", "pompa nu poate intra, vă rugăm autopompă cu braț de minimum 36 m", "Necesită autopompă cu braț de 36 m"),
    ("ploaie", "turnăm doar dacă nu plouă, vă anunțăm până la 6 dimineața", "Turnare condiționată de vreme"),
    ("isu", "nu avem încă avizul ISU pentru turnare, livrarea rămâne în așteptare", "Lipsă aviz ISU"),
]
CONFIRMATIONS = {
    "armatura": "s-a făcut recepția armăturii, puteți veni cum era stabilit",
    "acces": "am rezolvat problema cu accesul, intră și camioanele mari",
    "isu": "am primit avizul ISU, totul e în regulă pentru turnare",
    "pompa": "am lărgit poarta, intră și pompa voastră obișnuită",
}
IRRELEVANT = [
    "Bună ziua, vă rog să ne trimiteți factura pentru luna octombrie.",
    "Mulțumim pentru livrarea de ieri, totul a fost în regulă!",
    "Ce preț aveți pentru C25/30 livrat cu pompă în Florești?",
    "Vă rog să ne trimiteți certificatele de calitate pentru betonul livrat săptămâna trecută.",
    "Bună, avem un nou contabil, datele lui de contact sunt în semnătură.",
    "Puteți să ne faceți o ofertă pentru 200 mc în ianuarie?",
    "La mulți ani echipei voastre de la toți colegii de la Constructim!",
    "Am făcut plata pentru facturile restante, vă trimit ordinul de plată.",
    "Unde găsesc fișa tehnică pentru aditivul folosit?",
    "Bună ziua, cu cine pot vorbi despre un contract-cadru pe 2027?",
]
PEOPLE = ["Andrei", "Ioana", "Mihai", "Elena", "Radu", "ing. Pop", "Cristina"]


def strip_diacritics(s: str) -> str:
    return "".join(ch for ch in unicodedata.normalize("NFKD", s) if not unicodedata.combining(ch))


def add_typo(s: str, rng: random.Random) -> str:
    words = s.split(" ")
    candidates = [i for i, w in enumerate(words) if len(w) > 5 and w.isalpha()]
    if not candidates:
        return s
    i = rng.choice(candidates)
    w = words[i]
    j = rng.randrange(1, len(w) - 2)
    words[i] = w[:j] + w[j + 1] + w[j] + w[j + 2:]
    return " ".join(words)


def ref(order: dict, rng: random.Random, tags: set) -> str:
    """Referința la comandă: cu cod sau implicit (client + zi)."""
    if rng.random() < 0.45:
        tags.add("comanda_implicita")
        return f"betonul {order['client'].split()[0]} {DAY_REF[order['date']]}"
    return rng.choice(["comanda {c}", "cmd {c}", "comanda nr. {c}", "{c}"]).format(c=order["order_code"])


def gold(type_, code, new_date=None, new_time=None, new_volume=None, resolves=None) -> dict:
    return {"type": type_, "order_code": code, "new_date": new_date, "new_time": new_time,
            "new_volume": new_volume, "resolves_constraint_id": resolves}


def postpone(order, rng, tags):
    r = ref(order, rng, tags)
    if rng.random() < 0.2:
        hh = rng.choice(["09:30", "11:00", "12:00", "15:00"])
        hour = str(int(hh[:2])) + ("" if hh.endswith("00") else ":" + hh[3:])
        return (f"Pentru {r} vă rog să veniți la ora {hour} în loc de {order['time']}.",
                [gold("amanare", order["order_code"], order["date"], hh)])
    phrase, iso = rng.choice([d for d in NEW_DATES if d[1] != order["date"]])
    if phrase in ("mâine", "poimâine", "sâmbătă", "luni", "marți", "miercuri") or "viitoare" in phrase:
        tags.add("data_relativa")
    tphrase, t = rng.choice(NEW_TIMES)
    text = rng.choice([
        "Vă rog să mutați {r} {d}{t}. Mulțumesc!",
        "Nu putem primi {r}, amânăm {d}{t}.",
        "{R}: reprogramăm {d}{t}, șantierul nu e pregătit.",
        "{R} se mută {d}{t}. Mersi",
    ]).format(r=r, R=r[0].upper() + r[1:], d=phrase, t=tphrase)
    return text, [gold("amanare", order["order_code"], iso, t)]


def volume(order, rng, tags):
    r = ref(order, rng, tags)
    k = rng.choice([2, 3, 4, 5, 6])
    v0 = order["volume"]
    kind = rng.randrange(4) if v0 > k else rng.choice([0, 1])
    if kind == 0:
        return f"Pentru {r} mai avem nevoie de încă {k} mc.", [gold("modificare_volum", order["order_code"], new_volume=v0 + k)]
    if kind == 1:
        v = v0 + rng.choice([4, 6, 10])
        return f"La {r} vă rog să trimiteți {v} mc în loc de {v0:g}.", [gold("modificare_volum", order["order_code"], new_volume=v)]
    if kind == 2:
        return f"Am refăcut calculele: la {r} trimiteți cu {k} mc mai puțin.", [gold("modificare_volum", order["order_code"], new_volume=v0 - k)]
    v = v0 - k
    return f"Pentru {r} cantitatea totală devine {v} mc.", [gold("modificare_volum", order["order_code"], new_volume=v)]


def cancel(order, rng, tags):
    r = ref(order, rng, tags)
    text = rng.choice([
        "Vă rog să anulați {r}, beneficiarul a oprit lucrarea.",
        "Renunțăm la {r}. Revenim cu o comandă nouă.",
        "{R} nu mai e necesară, ne-am aprovizionat din altă parte.",
    ]).format(r=r, R=r[0].upper() + r[1:])
    return text, [gold("anulare", order["order_code"])]


def restrict(order, rng, tags):
    r = ref(order, rng, tags)
    _, phrase, _ = rng.choice(RESTRICTIONS)
    return f"Atenție la {r}: {phrase}.", [gold("restrictie", order["order_code"])]


def build_synthetic(rng: random.Random) -> list[dict]:
    items = []

    def add(text, expected, tags, active=None):
        if rng.random() < 0.3:
            text = f"Bună ziua,\n\n{text}\n\nCu stimă,\n{rng.choice(PEOPLE)}"
            tags.add("email")
        if rng.random() < 0.35:
            text = strip_diacritics(text)
            tags.add("fara_diacritice")
        if rng.random() < 0.2:
            text = add_typo(text, rng)
            tags.add("greseli")
        hour = rng.choice(["08:05", "09:40", "11:15", "13:20", "16:45"])
        items.append({"message": text, "received_at": f"{RECEIVED_DAY}T{hour}", "active_constraints": active or [],
                      "expected": expected, "tags": sorted(tags | {"sintetic"})})

    for maker, n in ((postpone, 40), (volume, 25), (cancel, 15), (restrict, 20)):
        for _ in range(n):
            tags = set()
            text, expected = maker(rng.choice(ORDERS), rng, tags)
            add(text, expected, tags)

    # Confirmări care rezolvă o constrângere activă (+ o constrângere activă pe altă comandă, ca distractor).
    for n in range(15):
        tags = {"constrangere_activa"}
        order = rng.choice(ORDERS)
        key = rng.choice(list(CONFIRMATIONS))
        desc = next(d for k, _, d in RESTRICTIONS if k == key)
        other = rng.choice([o for o in ORDERS if o is not order])
        active = [
            {"id": f"K{100 + n}", "order_code": order["order_code"], "type": "restrictie", "description": desc},
            {"id": f"K{200 + n}", "order_code": other["order_code"], "type": "restrictie", "description": rng.choice(RESTRICTIONS)[2]},
        ]
        r = ref(order, rng, tags)
        add(f"Pentru {r}: {CONFIRMATIONS[key]}.", [gold("confirmare", order["order_code"], resolves=f"K{100 + n}")], tags, active)

    # Restricție nouă pe o comandă care are deja altă constrângere activă: nu rezolvă nimic.
    for n in range(5):
        tags = {"constrangere_activa"}
        order = rng.choice(ORDERS)
        first, second = rng.sample(RESTRICTIONS, 2)
        active = [{"id": f"K{300 + n}", "order_code": order["order_code"], "type": "restrictie", "description": first[2]}]
        r = ref(order, rng, tags)
        add(f"Încă ceva la {r}: {second[1]}.", [gold("restrictie", order["order_code"])], tags, active)

    for text in IRRELEVANT * 2:
        add(text, [], {"irelevant"})

    # Mai multe schimbări într-un singur mesaj.
    for _ in range(15):
        tags = {"mai_multe_schimbari"}
        a, b = rng.sample(ORDERS, 2)
        t1, g1 = rng.choice([postpone, volume, cancel])(a, rng, tags)
        t2, g2 = rng.choice([postpone, volume, restrict])(b, rng, tags)
        add(f"{t1} De asemenea, {t2[0].lower()}{t2[1:]}", g1 + g2, tags)
    return items


def handwritten() -> list[dict]:
    """Mesaje grele, scrise de mână, cu eticheta verificată manual."""
    K = "2026-11-26T"
    h = [
        ("Buna, sunt Ion Popescu din Florești. Pentru sâmbătă la mine puteți veni mai devreme, pe la 6 jumate?", "10:12", [],
         [gold("amanare", "C1043", "2026-11-28", "06:30")]),
        ("Alfa Residence aici. Betonul pentru Bd. Muncii îl mutăm pe luni.", "09:00", [],
         [gold("amanare", None, "2026-11-30")]),
        ("Mai trimiteți 3 cuburi la Moldovan, că nu ne ajunge.", "08:30", [],
         [gold("modificare_volum", "C1047", new_volume=8)]),
        ("Va rog frumos C1048 la ora 9 nu la 7, si 45 mc.", "14:00", [],
         [gold("amanare", "C1048", "2026-12-02", "09:00"), gold("modificare_volum", "C1048", new_volume=45)]),
        ("Mulțumim pentru oferta trimisă ieri, o analizăm și revenim.", "11:00", [], []),
        ("Factura pentru C1041 are TVA greșit, vă rog s-o refaceți.", "12:00", [], []),
        ("BetaBuild: s-a recepționat armătura la hala 3. Totuși pompa voastră nu încape pe poartă, trimiteți autopompă de 42 m.", "15:30",
         [{"id": "K900", "order_code": "C1044", "type": "restrictie", "description": "Armătura nu e recepționată"}],
         [gold("confirmare", "C1044", resolves="K900"), gold("restrictie", "C1044")]),
        ("Hidro Construct - la baraj drumul e închis din cauza zăpezii până marți. Mutați livrarea pe miercuri dimineață la 8.", "07:45", [],
         [gold("amanare", "C1051", "2026-12-02", "08:00")]),
        ("pt maine la alfa la bd muncii nu mai turnam, renuntam definitiv", "18:20", [],
         [gold("anulare", "C1042")]),
        ("Spitalul: livrarea de vineri 4 decembrie rămâne, dar începeți la 7 nu la 6:30.", "10:00", [],
         [gold("amanare", "C1050", "2026-12-04", "07:00")]),
        ("Pop Maria: am nevoie doar de jumătate din cât am comandat.", "09:15", [],
         [gold("modificare_volum", "C1052", new_volume=3)]),
        ("Agro Silo: dacă plouă miercuri, nu turnăm, vă anunțăm dimineața.", "16:00", [],
         [gold("restrictie", "C1048")]),
        ("Salut! Comanda de 60 de cuburi de luni de la zona industrială se amână cu o zi.", "13:00", [],
         [gold("amanare", "C1044", "2026-12-01")]),
        ("Constructim: la Observatorului mai puneți 2 mc, iar la Fabricii scădeți 4.", "11:30", [],
         [gold("modificare_volum", "C1045", new_volume=20), gold("modificare_volum", "C1041", new_volume=20)]),
        ("nu mai am nevoie de beton, am turnat cu betoniera mea. Vasile", "19:00", [],
         [gold("anulare", "C1047")]),
        ("Bună ziua, dorim să comandăm 12 mc C25/30 pentru 10 decembrie.", "08:00", [], []),
        ("C1049 confirm, venim cu pompa noastră de la 8:30.", "17:00", [],
         [gold("confirmare", "C1049")]),
        ("ref. C1050: ISU a dat avizul", "12:40", [
            {"id": "K901", "order_code": "C1050", "type": "restrictie", "description": "Lipsă aviz ISU"},
            {"id": "K902", "order_code": "C1046", "type": "restrictie", "description": "Necesită autopompă cu braț de 36 m"}],
         [gold("confirmare", "C1050", resolves="K901")]),
        ("Mutati C1046 de pe 1 pe 2 decembrie, aceeasi ora.", "10:50", [],
         [gold("amanare", "C1046", "2026-12-02")]),
        ("Bună ziua, la C1043 plouă tare la noi, nu cred că putem turna sâmbătă. Vă sun mâine să confirm.", "18:00", [],
         [gold("restrictie", "C1043")]),
        ("Grand Mall: mutăm turnarea de marți pe miercuri la aceeași oră și avem nevoie de 100 mc în loc de 90.", "09:30", [],
         [gold("amanare", "C1046", "2026-12-02"), gold("modificare_volum", "C1046", new_volume=100)]),
        ("Pentru Constructim, comanda de marți: accesul se face doar după ora 9, înainte e strada închisă.", "08:10", [],
         [gold("restrictie", "C1045")]),
    ]
    return [{"message": m, "received_at": K + t, "active_constraints": a, "expected": e, "tags": ["greu", "scris_manual"]}
            for m, t, a, e in h]


def main() -> None:
    rng = random.Random(42)
    items = build_synthetic(rng) + handwritten()
    for i, item in enumerate(items, 1):
        item["id"] = f"M{i:03d}"
    (HERE / "orders.json").write_text(json.dumps(ORDERS, ensure_ascii=False, indent=1), encoding="utf-8")
    with open(HERE / "dataset.jsonl", "w", encoding="utf-8") as f:
        for item in items:
            f.write(json.dumps({"id": item.pop("id"), **item}, ensure_ascii=False) + "\n")
    counts: dict[str, int] = {}
    for item in items:
        for g in item["expected"] or [{"type": "irelevant"}]:
            counts[g["type"]] = counts.get(g["type"], 0) + 1
    print(f"{len(items)} mesaje -> eval/dataset.jsonl; constrângeri pe tip: {counts}")


if __name__ == "__main__":
    main()
