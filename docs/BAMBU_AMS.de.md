# Bambu Lab: AMS, .gcode.3mf und das Bild am Drucker

[English](BAMBU_AMS.md) · **Deutsch**

Was LARGER.slicer für Bambu-Lab-Drucker schreibt, und warum.

**Quellen** (Dezember 2026):
- Bambu Studio und OrcaSlicer (Quellcode)
- die offenen Werkzeuge bambox, ha-bambulab, bambulabs_api und OpenBambuAPI
- Bambus Wiki

Bambus Firmware ist nicht dokumentiert. Was als *nicht bestätigt* markiert ist, wurde nicht an einem Drucker ausprobiert.

## Drei Wege, das Filament zu laden

| `AMS Slot` an Machine | Datei | Was passiert |
|---|---|---|
| leer | `.gcode` | keine AMS-Befehle; das Filament kommt vom externen Spulenhalter |
| 1–4 | `.gcode` | der Startcode lädt diesen Slot (`M620 S{slot}A` … `T{slot}` … `M621`); der Endcode zieht es zurück (`M620 S255` / `T255` / `M621 S255`) |
| 5 | `.gcode.3mf` | der G-code lädt „Filament 1“ mit Neuzuordnung (`M620 M`, `T0`); du wählst den Slot am Drucker-Bildschirm, oder `Send to Printer` schickt ihn als `ams_mapping` mit |

- **Slot-Auswahl am Drucker:** Eine reine `.gcode` von der SD-Karte bekommt nie die Slot-Auswahl, nur eine `.gcode.3mf`.
- **Maschinendateien:** Sie markieren die AMS-Zeilen mit `{ams}`, `{no ams}` und `{ams pick}` (docs/OWN_MACHINES.md).

## Material

`Machine` → `Material` (PLA, PETG, ABS, ASA, TPU, PC, PA) setzt bei Filamentdruckern diese Werte. Sie folgen den „Generic“-Profilen von Bambu Studio für die strukturierte PEI-Platte:

| Material | Düse °C | Bett °C | Bauteillüfter % | Dichte | AMS-Spülen °C | max. Fördermenge mm³/s |
|---|---|---|---|---|---|---|
| PLA | 220 | 55 | 100 | 1,24 | 240 | 21 |
| PETG | 255 | 70 | 60 | 1,27 | 260 | 12 |
| ABS | 260 | 90 | 30 | 1,04 | 270 | 16 |
| ASA | 260 | 90 | 30 | 1,07 | 270 | 18 |
| TPU | 230 | 35 | 100 | 1,21 | 240 | 3,6 |
| PC | 270 | 100 | 30 | 1,20 | 280 | 12 |
| PA | 280 | 100 | 30 | 1,14 | 280 | 8 |

Das Material steht auch im Datei-Kopf, im Konfigurationsblock und in der `.gcode.3mf`:
- Filamenttyp
- generische Kennung (`GFG99` für PETG)
- Dichte

- **Platzhalter:** In den Maschinendateien heißen die Werte `{nozzle}`, `{bed}`, `{fan}`, `{filament density}`, `{flush temp}` und `{flush speed}`.
- **Einzelne Werte:** `Nozzle Temperature`, `Bed Temperature` und `Fan` (%) an `Machine` überschreiben sie.
- **Fishnet-Beispiele:** Sie drucken PETG mit Fan 90 %, weil die freien Fäden in der Luft fest werden müssen.

**Am Drucker** wählst du nur den Slot, und das nur mit der `.gcode.3mf`. Die Temperaturen stehen fest im G-code, und Bambus Firmware passt sie nicht an das Filament im Slot an. Für ein anderes Material stellst du `Material` in Grasshopper um und schreibst die Datei neu.

## Die .gcode.3mf

Eine Zip-Datei, so wie Bambu Studio sie schreibt (BambuPackage.cs):

- `Metadata/plate_1.gcode` und `plate_1.gcode.md5` (MD5 in Großbuchstaben)
- `Metadata/slice_info.config`: Druckermodell, Düse, Zeit, Gewicht und das Filament (`tray_info_idx`, Typ, Farbe)
- `Metadata/model_settings.config`, `plate_1.json`, `filament_sequence.json`
- `Metadata/project_settings.config`:
  - Filamentlisten **auf 5 aufgefüllt** (4 AMS-Slots und die externe Spule, wie Bambu Studio es bei X1/P1 macht)
  - Düsendurchmesser und **Düsentyp**
  - Druckermodell und Variante
  - Version
- Bilder: `plate_1.png` (512 px), `plate_no_light_1.png`, `plate_1_small.png` (128 px), `top_1.png`; `pick_1.png` bleibt leer

**Druckermodelle:** X1C `BL-P001`, X1 `BL-P002`, X1E `C13`, P1P `C11`, P1S `C12`, A1 `N2S`, A1 mini `N1`, H2D `O1D`.

**Generische Filament-Kennungen** (`tray_info_idx`): PLA `GFL99`, PETG `GFG99`, ABS `GFB99`, ASA `GFB98`, PC `GFC99`, PA `GFN99`, TPU `GFU99`. Der Profilname ist „Generic PLA“ (ohne „@BBL X1C“).

## Das Bild am Drucker (auch für nicht-planare Bahnen)

Bambu Studio zeichnet sein Plattenbild aus dem Modell. Zu einer nicht-planaren Bahn gibt es kein Modell, das Bambu Studio zeigen könnte. LARGER.slicer zeichnet das Bild deshalb **aus dem G-code selbst** (GcodePreview.cs):
- Jede extrudierende Bewegung ab dem ersten `;LAYER:` wird ein schattierter Strang in der Filamentfarbe, schräg von vorn gesehen.
- Startcode und Ladelinie bleiben weg.

**Wo das Bild landet:**
- In der `.gcode.3mf` als `plate_1.png` und als die anderen Bilder.
- In der reinen G-code-Datei (alle Drucker außer dem Ginger) als Thumbnail-Block im Kopf (`; thumbnail begin 300x300 …`). Diesen Block lesen Bambu, Prusa, Klipper-Webseiten und OctoPrint-Plug-ins.

## AMS-Zuordnung beim Senden übers Netzwerk

`Send to Printer` (Bambu LAN) schickt den MQTT-Befehl `project_file` mit:
- `ams_mapping`: ein Wert pro Projekt-Filament, nämlich der Slot `ams_id × 4 + slot` (ab 0 gezählt). `-1` heißt nicht zugeordnet oder externe Spule. Die Liste wird auf 5 Werte aufgefüllt.
- `ams_mapping2`: dasselbe als Paare `{ams_id, slot_id}`; externe Spule = `{255, 0}`, unbenutzt = `{255, 255}`.
- `use_ams`: true, wenn ein Slot gesetzt ist.

## AMS 2 Pro, AMS HT, mehrere AMS

- **Mehrere AMS:** bis zu 4 an X1/P1 (`ams_id` 0–3, Slots 0–15).
- **AMS 2 Pro:** verhält sich bei der Zuordnung wie ein AMS (4 Slots).
- **AMS HT:** ein einzelner Slot mit eigenen Kennungen ab 128 (128–135).
- **Im G-code:**
  - `M620 S{tray}` zählt alle Slots durch: `S4` ist der erste Slot des zweiten AMS.
  - Der Eingang `AMS Slot` an `Machine` deckt nur das erste AMS ab (1–4).
  - Mit der `.gcode.3mf` und „am Drucker wählen“ geht jede Einheit.

## Was der Drucker prüft (wahrscheinliche Ursachen für „The current model does not support …“)

- **Düse:** Durchmesser und Typ in der Datei müssen zur Einstellung am Drucker passen. Für 0,8 mm muss am Bildschirm die 0,8er-Düse eingetragen sein. Beim X1 ist sie aus gehärtetem Stahl, beim P1 aus Edelstahl.
- **Druckermodell:** muss zum Drucker passen.
- **Filament:** Der Filamenttyp muss einer sein, den Drucker und gewählter Slot erlauben.

Welche Prüfung die Meldung auslöst, ist *nicht bestätigt*. LARGER.slicer schreibt jetzt alle diese Werte so, wie Bambu Studio es tut.

## Bambu Connect

Bambu Connect braucht ein volleres `project_settings`; Bambu Studio schreibt etwa 550 Einträge. Mit der kurzen Datei öffnet es sie womöglich nicht. Dann nimm die SD-Karte oder Bambu LAN mit Developer Mode.

## Erster Layer mit der 0,8-mm-Düse

Die Beispiele drucken den ersten Layer 0,2 mm hoch, mit 0,82 mm Linienbreite. So wird die dicke Bahn auf die Platte gedrückt und haftet. Ab dem zweiten Layer gilt die Layerhöhe (0,4 mm). Die Regel „erster Layer mindestens 1,8 mm“ gilt nur für den Ginger und Pellet-Drucker.
