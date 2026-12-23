"""Server SMTP mock (localhost:1025): salvează emailurile în mailbox/ și pe cele către dispecerat le trimite
în API (POST /api/app/mailbox/receive). Emailurile către *-furnizor.local primesc răspuns automat.

Variabile: MOCK_SMTP_PORT, SMARTCONCRETE_API, MAILBOX_API_KEY, PLANT_ADDRESS, MAILBOX_DIR,
SUPPLIER_DOMAIN_SUFFIX, SUPPLIER_AUTOREPLY (confirma|intarzie|partial|off), SUPPLIER_REPLY_DELAY.
"""
import asyncio
import email
import json
import os
import sys
import re
import urllib.error
import urllib.request
from datetime import datetime, timedelta
from email.policy import default
from email.utils import parseaddr
from pathlib import Path

from aiosmtpd.controller import Controller

# consola Windows e cp1250; scriem UTF-8
sys.stdout.reconfigure(encoding="utf-8", errors="replace", line_buffering=True)

PORT = int(os.environ.get("MOCK_SMTP_PORT", "1025"))
API_URL = os.environ.get("SMARTCONCRETE_API", "http://localhost:22745").rstrip("/")
API_KEY = os.environ.get("MAILBOX_API_KEY", "demo-mailbox-key")
PLANT_ADDRESS = os.environ.get("PLANT_ADDRESS", "dispecerat@smartconcrete.local").lower()
MAILBOX_DIR = Path(os.environ.get("MAILBOX_DIR", Path(__file__).resolve().parent / "mailbox"))
SUPPLIER_DOMAIN_SUFFIX = os.environ.get("SUPPLIER_DOMAIN_SUFFIX", "-furnizor.local").lower()
SUPPLIER_AUTOREPLY = os.environ.get("SUPPLIER_AUTOREPLY", "confirma").lower()
SUPPLIER_REPLY_DELAY = float(os.environ.get("SUPPLIER_REPLY_DELAY", "5"))


def body_text(message) -> str:
    """Textul mesajului: partea text/plain, altfel HTML-ul fără taguri."""
    part = message.get_body(preferencelist=("plain", "html"))
    if part is None:
        return message.get_payload(decode=True).decode("utf-8", "replace") if message.get_payload() else ""
    text = part.get_content()
    if part.get_content_type() == "text/html":
        text = re.sub(r"<br\s*/?>|</p>", "\n", text, flags=re.I)
        text = re.sub(r"<[^>]+>", "", text)
    return text.strip()


def save_eml(folder: str, raw: bytes, subject: str) -> Path:
    target = MAILBOX_DIR / folder
    target.mkdir(parents=True, exist_ok=True)
    safe = re.sub(r"[^A-Za-z0-9._-]+", "_", subject)[:40] or "mesaj"
    path = target / f"{datetime.now():%Y%m%d-%H%M%S}_{safe}.eml"
    path.write_bytes(raw)
    return path


def forward(payload: dict) -> str:
    data = json.dumps(payload, ensure_ascii=False).encode("utf-8")
    request = urllib.request.Request(f"{API_URL}/api/app/mailbox/receive", data=data,
                                     headers={"Content-Type": "application/json"}, method="POST")
    with urllib.request.urlopen(request, timeout=15) as response:
        return response.read().decode("utf-8", "replace")


def supplier_reply(to_name: str, to_address: str, subject: str, body: str) -> dict | None:
    """Răspunsul furnizorului mock la o comandă de materiale: confirmă, întârzie sau livrează parțial."""
    if SUPPLIER_AUTOREPLY == "off":
        return None
    reference = re.search(r"Referin[țt][ăa] comand[ăa]:\s*([0-9a-fA-F]{32})", body)
    qty = re.search(r"(\d[\d.,]*)\s*(kg|t|l|tone|litri|kilograme)\b", body, flags=re.I)
    date = re.search(r"(\d{1,2}\.\d{1,2}\.\d{4})", body)
    needed = None
    if date:
        try:
            needed = datetime.strptime(date.group(1), "%d.%m.%Y")
        except ValueError:
            needed = None
    name = to_name or to_address.split("@")[0].replace(".", " ").title()
    what = f"{qty.group(1)} {qty.group(2)}" if qty else "cantitatea cerută"
    when = f"{needed:%d.%m.%Y}" if needed else "data cerută"
    if SUPPLIER_AUTOREPLY == "intarzie":
        later = f"{needed + timedelta(days=2):%d.%m.%Y}" if needed else "peste două zile"
        text = (f"Bună ziua,\n\nDin păcate nu putem livra {what} până pe {when}; cea mai apropiată dată de livrare "
                f"este {later}. Vă rugăm să ne spuneți dacă rămâne valabilă comanda.")
    elif SUPPLIER_AUTOREPLY == "partial":
        half = f"{float(qty.group(1).replace('.', '').replace(',', '.')) / 2:.0f} {qty.group(2)}" if qty else "jumătate din cantitate"
        text = f"Bună ziua,\n\nPutem livra pe {when} doar {half}; restul în următorul transport."
    else:
        text = f"Bună ziua,\n\nConfirmăm comanda de {what}, livrare pe {when} dimineața."
    if reference:
        text += f"\n\nReferință comandă: {reference.group(1)}"
    text += f"\n\nCu stimă,\n{name}"
    return {
        "apiKey": API_KEY,
        "channel": "email",
        "fromAddress": to_address,
        "fromName": name,
        "toAddress": PLANT_ADDRESS,
        "subject": subject if subject.lower().startswith("re:") else f"Re: {subject}",
        "body": text,
        "receivedAt": None,
        "externalId": None,
    }


async def deliver_supplier_reply(payload: dict) -> None:
    await asyncio.sleep(SUPPLIER_REPLY_DELAY)
    payload["receivedAt"] = datetime.now().isoformat(timespec="seconds")
    payload["externalId"] = f"<auto-{datetime.now():%Y%m%d%H%M%S%f}@{payload['fromAddress'].split('@')[-1]}>"
    raw = (f"From: {payload['fromName']} <{payload['fromAddress']}>\r\nTo: {PLANT_ADDRESS}\r\n"
           f"Subject: {payload['subject']}\r\nMessage-ID: {payload['externalId']}\r\n\r\n{payload['body']}").encode("utf-8")
    path = save_eml("inbox", raw, payload["subject"])
    print(f"[{datetime.now():%H:%M:%S}] FURNIZOR {payload['fromAddress']} -> {PLANT_ADDRESS} | {payload['subject']} | {path.name} (răspuns automat: {SUPPLIER_AUTOREPLY})")
    try:
        result = json.loads(forward(payload))
        print(f"           -> SmartConcrete: mesaj {result.get('id', '?')} în stare {result.get('state', '?')}")
    except Exception as error:  # noqa: BLE001
        print(f"           !! răspunsul furnizorului nu a ajuns la backend: {error}")


class Handler:
    async def handle_DATA(self, server, session, envelope):
        message = email.message_from_bytes(envelope.content, policy=default)
        from_name, from_address = parseaddr(message.get("From", envelope.mail_from or ""))
        subject = str(message.get("Subject", "")).strip()
        recipients = [r.lower() for r in envelope.rcpt_tos]
        inbound = PLANT_ADDRESS in recipients
        path = save_eml("inbox" if inbound else "sent", envelope.content, subject)
        print(f"[{datetime.now():%H:%M:%S}] {'INTRARE' if inbound else 'IESIRE '} {from_address} -> {', '.join(recipients)} | {subject} | {path.name}")
        if inbound:
            payload = {
                "apiKey": API_KEY,
                "channel": "email",
                "fromAddress": from_address or envelope.mail_from,
                "fromName": from_name or None,
                "toAddress": PLANT_ADDRESS,
                "subject": subject or None,
                "body": body_text(message),
                "receivedAt": datetime.now().isoformat(timespec="seconds"),
                "externalId": str(message.get("Message-ID", "")).strip() or None,
            }
            try:
                result = json.loads(forward(payload))
                print(f"           -> SmartConcrete: mesaj {result.get('id', '?')} în stare {result.get('state', '?')}")
            except urllib.error.URLError as error:
                print(f"           !! backend-ul nu răspunde ({error}); emailul rămâne în {path}")
            except Exception as error:  # noqa: BLE001
                print(f"           !! eroare la trimitere: {error}")
        else:
            # răspuns automat de la furnizorii mock
            to_name, to_address = parseaddr(str(message.get("To", "")))
            for recipient in recipients:
                if recipient.endswith(SUPPLIER_DOMAIN_SUFFIX):
                    payload = supplier_reply(to_name if to_address.lower() == recipient else "", recipient, subject, body_text(message))
                    if payload:
                        asyncio.get_running_loop().create_task(deliver_supplier_reply(payload))
        return "250 Message accepted for delivery"


async def main() -> None:
    controller = Controller(Handler(), hostname="127.0.0.1", port=PORT)
    controller.start()
    print(f"Server SMTP mock pe 127.0.0.1:{PORT}; emailurile către {PLANT_ADDRESS} ajung la {API_URL}.")
    print(f"Arhiva .eml: {MAILBOX_DIR}. Oprire: Ctrl+C.")
    try:
        while True:
            await asyncio.sleep(3600)
    finally:
        controller.stop()


if __name__ == "__main__":
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        pass
