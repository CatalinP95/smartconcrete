"""Server SMTP mock pentru demo: emailurile sosesc singure în SmartConcrete, nimeni nu le lipește în aplicație.

Primește emailuri reale prin protocolul SMTP (de la Outlook, Thunderbird, un script sau `send_email.py`),
le salvează ca .eml în `mailbox/inbox` sau `mailbox/sent` și pe cele adresate dispeceratului le trimite
backend-ului .NET (POST /api/app/mailbox/receive), de unde workerul de fundal le dă agenților.

Pornire:  .venv\\Scripts\\python mailserver.py          (ascultă pe localhost:1025)

Variabile: MOCK_SMTP_PORT (1025), SMARTCONCRETE_API (http://localhost:22745),
           MAILBOX_API_KEY (demo-mailbox-key), PLANT_ADDRESS (dispecerat@smartconcrete.local), MAILBOX_DIR.
"""
import asyncio
import email
import json
import os
import sys
import re
import urllib.error
import urllib.request
from datetime import datetime
from email.policy import default
from email.utils import parseaddr
from pathlib import Path

from aiosmtpd.controller import Controller

# Consola Windows folosește cp1250 și pică la diacritice; scriem UTF-8 și golim buffer-ul la fiecare linie.
sys.stdout.reconfigure(encoding="utf-8", errors="replace", line_buffering=True)

PORT = int(os.environ.get("MOCK_SMTP_PORT", "1025"))
API_URL = os.environ.get("SMARTCONCRETE_API", "http://localhost:22745").rstrip("/")
API_KEY = os.environ.get("MAILBOX_API_KEY", "demo-mailbox-key")
PLANT_ADDRESS = os.environ.get("PLANT_ADDRESS", "dispecerat@smartconcrete.local").lower()
MAILBOX_DIR = Path(os.environ.get("MAILBOX_DIR", Path(__file__).resolve().parent / "mailbox"))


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
