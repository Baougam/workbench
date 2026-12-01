# Workbench in den Chrome Web Store bringen

Alles liegt fertig in diesem Ordner (`C:\Projects\workbench\store`):

| Datei | Wofür |
|---|---|
| `workbench-erweiterung-<version>.zip` | das Paket zum Hochladen |
| `icon128.png` | Store-Symbol (128 × 128) |
| `store-screenshot.png` | Bildschirmfoto (1280 × 800) |
| `store-kachel.png` | kleine Werbekachel (440 × 280) |

## 1. Entwicklerkonto (einmalig, 5 $)

1. https://chrome.google.com/webstore/devconsole öffnen und mit deinem Google-Konto anmelden.
2. Nutzungsbedingungen bestätigen, **5 $ Registrierungsgebühr** bezahlen.
3. Bei „Konto“ einen Anzeigenamen eintragen (z. B. „Workbench“) und die E-Mail bestätigen.

## 2. Neues Element anlegen

1. **„Neues Element“** → die ZIP-Datei hochladen.
2. Danach steht oben in der Adresse eine lange ID aus 32 Buchstaben (a–p), z. B. `.../devconsole/.../abcdefghijklmnopabcdefghijklmnop/edit`.
   **Diese ID bitte an Claude schicken** – Workbench muss sie kennen, damit die Store-Erweiterung mit der App sprechen darf.

## 3. Store-Eintrag (zum Kopieren)

**Beschreibung (kurz, schon im Paket):**
Right-click a link › Download with Workbench, and pick how long to keep it.

**Ausführliche Beschreibung:**

```
Download now, decide how long to keep it.

Right-click any link, image, video or audio file and choose
Download with Workbench › For an hour, a day, a week, a month – or keep it forever.

The file downloads as usual. Workbench, a free desktop app for Windows, remembers the time you picked and quietly cleans the file up when it expires. No more Downloads folder full of old invoices, tickets and installers.

• One right-click, no extra dialogs
• Works with Workbench on your computer – nothing is uploaded anywhere
• No tracking, no ads, no account

Requires the Workbench app: https://github.com/Baougam/workbench
```

- **Kategorie:** Produktivität (Tools / Workflow & Planung)
- **Sprache:** Englisch
- **Store-Symbol:** `icon128.png`
- **Screenshots:** `store-screenshot.png`
- **Kleine Werbekachel:** `store-kachel.png`
- **Website:** https://github.com/Baougam/workbench
- **Support:** https://github.com/Baougam/workbench/issues

## 4. Datenschutz (Reiter „Datenschutz“)

**Einziger Zweck:**
```
Adds "Download with Workbench" to the right-click menu so the user can download a file and choose how long the Workbench desktop app keeps it.
```

**Begründung der Berechtigungen:**

| Berechtigung | Text zum Einfügen |
|---|---|
| contextMenus | Adds the "Download with Workbench" entry and its time options to the right-click menu. |
| downloads | Starts the download the user chose and reads the local path where the browser saved the file. |
| nativeMessaging | Sends that local file path and the chosen time to the Workbench desktop app on the same computer. |
| storage | Remembers, for the current browser session only, which running download belongs to which chosen time. |

- **Remote-Code verwenden?** Nein.
- **Datennutzung:** bei allen Datenarten **nichts** ankreuzen; die drei Bestätigungen (kein Verkauf, keine fremde Nutzung, keine Kreditwürdigkeit) anhaken.
- **Datenschutzerklärung (URL):** https://github.com/Baougam/workbench/blob/main/PRIVACY.md

## 5. Vertrieb und Absenden

- **Sichtbarkeit:** Öffentlich
- **Regionen:** alle
- **„Zur Überprüfung einreichen“** klicken. Die Prüfung dauert meist 1–3 Tage.

## Danach (macht Claude)

Sobald du die ID schickst:
- Workbench erlaubt der Store-Erweiterung, mit der App zu sprechen.
- Der Knopf „Add to Brave/Chrome“ in Workbench öffnet direkt die Store-Seite – ein Klick auf „Hinzufügen“, fertig. Kein Entwicklermodus mehr.

Für **Edge** (kostenlos): https://partner.microsoft.com/dashboard/microsoftedge – dieselbe ZIP-Datei und dieselben Texte. Die Edge-ID ebenfalls an Claude schicken.
