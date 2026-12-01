# Send to Printer

**English** · [Deutsch](SEND_TO_PRINTER.de.md)

`Send to Printer` (Slicer tab, next to `Machine G-code`) writes the G-code for the connected `Machine` and sends it to a printer in the local network, and starts it if `Start` is true. No SD card, no cloud. Click **Send to printer**; one click sends once.

| Printer (input `Printer`) | What the printer needs | Address | Key | Serial |
|---|---|---|---|---|
| 0 Bambu Lab – LAN | LAN Only and **Developer Mode** on (printer screen: Settings > WLAN). FTPS upload to the card (port 990), start over MQTT (port 8883), user `bblp` | IP of the printer | LAN access code | serial number (Settings > Device) |
| 1 Bambu Lab – Bambu Connect | Bambu Connect installed on this computer; no Developer Mode needed | – | – | – |
| 2 Klipper / Moonraker | Moonraker on port 7125 (Elegoo Neptune 4, Sovol, Voron, Creality K1/K2 with Moonraker, Anycubic with Rinkhals) | IP, or IP:port (e.g. :4408 Fluidd on a K2) | API key only if set up | – |
| 3 Prusa – PrusaLink | PrusaLink on (MK4/MK4S, Core One, XL, MINI). Upload to the USB stick with Print-After-Upload; plain ASCII G-code is fine | IP | PrusaLink password (user `maker`) | – |
| 4 OctoPrint | OctoPrint API key | IP or IP:port | API key | – |
| 5 Creality – stock firmware | K1/K1C/K1 Max, K2, Ender-3 V3, Hi without root: HTTP upload, start over the websocket on port 9999 | IP | – | – |
| 6 Elegoo – Centauri Carbon | SDCP 3: chunked upload and start on port 3030 | IP | – | – |

- **Bambu Lab:** the file is a `.gcode.3mf`. The G-code loads filament 1 (`T0`, remap on), and `AMS Slot` on Send to Printer (1 to 4 from the left, 0 = external spool) goes with the start command (`ams_mapping` and `ams_mapping2`). `Bed Levelling` lets the printer level before the print; leave it off with `Short Start` on Machine. Files go to the root of the card. The printer shows a picture of the print drawn from the path (also for non-planar paths). More on the AMS, the package and the mapping: [BAMBU_AMS.md](BAMBU_AMS.md).
- **Ready G-code:** connect lines to `G-code` (e.g. from `Desktop G-code` for a Prusa or Creality) instead of Toolpath and Machine.
- **The Key is saved in the Grasshopper file.** Do not pass the file on with it.
- The printer starts at once: look at the plate and the filament before you click.

## Tested

- Moonraker, OctoPrint and PrusaLink (with HTTP digest login): against local test servers that log every request.
- Bambu LAN: against a local test server with implicit FTPS and MQTT over TLS (login, PBSZ/PROT P, passive TLS data channel, STOR, CONNECT/SUBSCRIBE/PUBLISH, the printer's answer).
- Not yet tried on real printers. Creality stock and Elegoo Centauri (websockets) are written after OrcaSlicer and the SDCP specification but not tested at all yet.

## Sources

Protocols as used by open software: OrcaSlicer `src/slic3r/Utils` (Moonraker, OctoPrint/PrusaLink, CrealityPrint, ElegooLink), ha-bambulab and bambulabs_api (Bambu FTPS and MQTT `project_file`), OpenBambuAPI, the Moonraker, PrusaLink (OpenAPI) and OctoPrint documentation, SDCP 3.0.0 (cbd-tech). Bambu's January 2025 "authorization control": third-party control works in LAN Only mode with Developer Mode, otherwise through Bambu Connect.
