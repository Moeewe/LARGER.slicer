# Send to Printer

[English](SEND_TO_PRINTER.md) · **Deutsch**

`Send to Printer` liegt im Slicer-Reiter neben `Machine G-code`. Die Komponente schreibt den G-code für die verbundene `Machine` und schickt ihn an einen Drucker im lokalen Netzwerk. Ist `Start` auf true, startet sie den Druck auch gleich. Du brauchst keine SD-Karte und keine Cloud. Klick auf **Send to printer**: Jeder Klick schickt die Datei einmal.

| Drucker (Eingang `Printer`) | Was der Drucker braucht | Address | Key | Serial |
|---|---|---|---|---|
| 0 Bambu Lab – LAN | LAN Only und **Developer Mode** an (Drucker-Bildschirm: Einstellungen > WLAN). Upload per FTPS auf die Karte (Port 990), Start über MQTT (Port 8883), Benutzer `bblp` | IP des Druckers | LAN-Zugangscode | Seriennummer (Einstellungen > Gerät) |
| 1 Bambu Lab – Bambu Connect | Bambu Connect auf diesem Rechner installiert; kein Developer Mode nötig | – | – | – |
| 2 Klipper / Moonraker | Moonraker auf Port 7125 (Elegoo Neptune 4, Sovol, Voron, Creality K1/K2 mit Moonraker, Anycubic mit Rinkhals) | IP, oder IP:Port (z. B. :4408 Fluidd auf einem K2) | API-Key nur, wenn eingerichtet | – |
| 3 Prusa – PrusaLink | PrusaLink an (MK4/MK4S, Core One, XL, MINI). Upload auf den USB-Stick mit Print-After-Upload; reiner ASCII-G-code geht | IP | PrusaLink-Passwort (Benutzer `maker`) | – |
| 4 OctoPrint | OctoPrint-API-Key | IP oder IP:Port | API-Key | – |
| 5 Creality – Original-Firmware | K1/K1C/K1 Max, K2, Ender-3 V3, Hi ohne Root: Upload per HTTP, Start über den Websocket auf Port 9999 | IP | – | – |
| 6 Elegoo – Centauri Carbon | SDCP 3: Upload in Stücken und Start auf Port 3030 | IP | – | – |

- **Bambu Lab:**
  - **Datei:** Es wird eine `.gcode.3mf`. Der G-code lädt Filament 1 (`T0`, Neuzuordnung an).
  - **AMS:** `AMS Slot` an Send to Printer (1 bis 4 von links, 0 = externe Spule) geht mit dem Startbefehl mit (`ams_mapping` und `ams_mapping2`).
  - **Nivellieren:** `Bed Levelling` lässt den Drucker vor dem Druck das Bett vermessen. Mit `Short Start` an Machine bleibt es aus.
  - **Ablage:** Die Dateien landen im obersten Ordner der Karte.
  - **Vorschau:** Der Drucker zeigt ein Bild des Drucks, aus der Bahn gezeichnet, auch bei nicht-planaren Bahnen.
  - Mehr zu AMS, Paket und Zuordnung: [BAMBU_AMS.de.md](BAMBU_AMS.de.md).
- **Fertiger G-code:** Verbinde Zeilen mit `G-code` statt Toolpath und Machine, zum Beispiel aus `Desktop G-code` für einen Prusa oder Creality.
- **Der Key wird in der Grasshopper-Datei gespeichert.** Gib die Datei damit nicht weiter.
- **Der Drucker startet sofort:** Sieh dir Platte und Filament an, bevor du klickst.

## Getestet

- **Moonraker, OctoPrint und PrusaLink** (mit HTTP-Digest-Anmeldung): gegen lokale Testserver, die jede Anfrage protokollieren.
- **Bambu LAN:** gegen einen lokalen Testserver mit implizitem FTPS und MQTT über TLS. Geprüft: Anmeldung, PBSZ/PROT P, passiver TLS-Datenkanal, STOR, CONNECT/SUBSCRIBE/PUBLISH, die Antwort des Druckers.
- **Noch nicht an echten Druckern ausprobiert.** Creality (Original-Firmware) und Elegoo Centauri (Websockets) sind nach OrcaSlicer und der SDCP-Spezifikation geschrieben, aber noch gar nicht getestet.

## Quellen

**Protokolle**, wie offene Software sie nutzt:
- OrcaSlicer `src/slic3r/Utils` (Moonraker, OctoPrint/PrusaLink, CrealityPrint, ElegooLink)
- ha-bambulab und bambulabs_api (Bambu FTPS und MQTT `project_file`)
- OpenBambuAPI
- die Dokumentation von Moonraker, PrusaLink (OpenAPI) und OctoPrint
- SDCP 3.0.0 (cbd-tech)

**Bambus „Authorization Control“ vom Januar 2025:** Fremde Software darf den Drucker im Modus LAN Only mit Developer Mode steuern, sonst nur über Bambu Connect.
