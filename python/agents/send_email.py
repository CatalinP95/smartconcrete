"""Trimite un email real, prin SMTP, către serverul mock (mailserver.py), ca un client al stației.

Exemple:
  .venv\\Scripts\\python send_email.py --from "Beta Construct <office@beta-construct.ro>" ^
      --subject "Comanda DEMO-A" --body "Buna ziua, mutati comanda DEMO-A cu o zi mai tarziu, la ora 9."
  .venv\\Scripts\\python send_email.py --scenario amanare --code DEMO-A --client "Beta Construct"
"""
import argparse
import os
import sys
import smtplib
from email.message import EmailMessage
from email.utils import formatdate, make_msgid

# Consola Windows folosește cp1250 și pică la diacritice; scriem UTF-8 și golim buffer-ul la fiecare linie.
sys.stdout.reconfigure(encoding="utf-8", errors="replace", line_buffering=True)

SCENARIOS = {
    "amanare": ("Modificare programare {code}",
                "Bună ziua,\n\nVă rog să mutați comanda {code} cu o zi mai târziu, la ora 9.\n\nMulțumesc,\n{client}"),
    "doua_schimbari": ("{code}",
                       "Va rog frumos {code} la ora 9 nu la 7, si 45 mc.\n\n{client}"),
    "restrictie": ("Turnare {code}",
                   "La {code} nu turnați până nu se face recepția la armătură, vă sunăm noi.\n\n{client}"),
    "confirmare": ("Re: Turnare {code}",
                   "Pentru {code}: s-a făcut recepția armăturii, puteți veni cum era stabilit.\n\n{client}"),
    "anulare": ("Anulare {code}",
                "Anulăm {code}, nu mai turnăm săptămâna asta.\n\n{client}"),
    "irelevant": ("Mulțumiri",
                  "Mulțumim pentru livrarea de ieri, totul a fost în regulă!\n\n{client}"),
}


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--from", dest="sender", default="Beta Construct <office@beta-construct.ro>")
    parser.add_argument("--to", default=os.environ.get("PLANT_ADDRESS", "dispecerat@smartconcrete.local"))
    parser.add_argument("--subject")
    parser.add_argument("--body")
    parser.add_argument("--scenario", choices=sorted(SCENARIOS))
    parser.add_argument("--code", default="DEMO-A", help="codul comenzii pentru șabloanele de scenariu")
    parser.add_argument("--client", default="Beta Construct", help="numele clientului, pentru semnătură")
    parser.add_argument("--host", default="127.0.0.1")
    parser.add_argument("--port", type=int, default=int(os.environ.get("MOCK_SMTP_PORT", "1025")))
    args = parser.parse_args()

    if args.scenario:
        subject, body = SCENARIOS[args.scenario]
        args.subject = args.subject or subject.format(code=args.code, client=args.client)
        args.body = args.body or body.format(code=args.code, client=args.client)
    if not args.body:
        parser.error("dați --body sau --scenario")

    message = EmailMessage()
    message["From"] = args.sender
    message["To"] = args.to
    message["Subject"] = args.subject or "(fără subiect)"
    message["Date"] = formatdate(localtime=True)
    message["Message-ID"] = make_msgid(domain="client.local")
    message.set_content(args.body)

    with smtplib.SMTP(args.host, args.port, timeout=10) as smtp:
        smtp.send_message(message)
    print(f"Trimis către {args.to} prin {args.host}:{args.port}: {message['Subject']}")


if __name__ == "__main__":
    main()
