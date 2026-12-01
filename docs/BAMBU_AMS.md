# Bambu Lab: AMS, .gcode.3mf and the picture on the printer

**English** · [Deutsch](BAMBU_AMS.de.md)

What LARGER.slicer writes for Bambu Lab printers, and why. Collected from Bambu Studio and OrcaSlicer (source), the open tools bambox, ha-bambulab, bambulabs_api and OpenBambuAPI, and Bambu's wiki (December 2026). Bambu's firmware is not documented; the parts marked *not confirmed* were not tried on a printer.

## Three ways to load the filament

| `AMS Slot` on Machine | File | What happens |
|---|---|---|
| empty | `.gcode` | no AMS commands; the filament comes from the external spool holder |
| 1–4 | `.gcode` | the start code loads that slot (`M620 S{slot}A` … `T{slot}` … `M621`); the end code pulls it back (`M620 S255` / `T255` / `M621 S255`) |
| 5 | `.gcode.3mf` | the G-code loads "filament 1" with remap on (`M620 M`, `T0`); you pick the slot on the printer screen, or `Send to Printer` sends it as `ams_mapping` |

A plain `.gcode` started from the SD card never gets the slot dialog: only a `.gcode.3mf` does. Machine files mark the AMS lines with `{ams}`, `{no ams}` and `{ams pick}` (docs/OWN_MACHINES.md).

## Material

`Machine` → `Material` (PLA, PETG, ABS, ASA, TPU, PC, PA) sets for filament printers, after Bambu Studio's "Generic" profiles (textured PEI plate):

| Material | Nozzle °C | Bed °C | Part fan % | Density | AMS flush °C | Max volume rate mm³/s |
|---|---|---|---|---|---|---|
| PLA | 220 | 55 | 100 | 1.24 | 240 | 21 |
| PETG | 255 | 70 | 60 | 1.27 | 260 | 12 |
| ABS | 260 | 90 | 30 | 1.04 | 270 | 16 |
| ASA | 260 | 90 | 30 | 1.07 | 270 | 18 |
| TPU | 230 | 35 | 100 | 1.21 | 240 | 3.6 |
| PC | 270 | 100 | 30 | 1.20 | 280 | 12 |
| PA | 280 | 100 | 30 | 1.14 | 280 | 8 |

The material also goes into the file head, the config block and the `.gcode.3mf`:
- filament type
- generic id (`GFG99` for PETG)
- density

In the machine files the values are `{nozzle}`, `{bed}`, `{fan}`, `{filament density}`, `{flush temp}` and `{flush speed}`. `Nozzle Temperature`, `Bed Temperature` and `Fan` (%) on `Machine` override single values. The fishnet examples print PETG with Fan 90 %, because the free strands must set in the air.

**On the printer** you pick only the slot (with the `.gcode.3mf`): the temperatures are fixed in the G-code, and Bambu's firmware does not change them for the filament in the slot. To print another material, change `Material` in Grasshopper and write the file again.

## The .gcode.3mf

A zip, as Bambu Studio writes it (BambuPackage.cs):

- `Metadata/plate_1.gcode` and `plate_1.gcode.md5` (MD5 in capitals)
- `Metadata/slice_info.config`: printer model id, nozzle, time, weight, and the filament (`tray_info_idx`, type, colour)
- `Metadata/model_settings.config`, `plate_1.json`, `filament_sequence.json`
- `Metadata/project_settings.config`: filament lists **padded to 5** (4 AMS slots and the external spool, as Bambu Studio does for X1/P1); nozzle diameter and **nozzle type**; printer model and variant; version
- pictures: `plate_1.png` (512 px), `plate_no_light_1.png`, `plate_1_small.png` (128 px), `top_1.png`; `pick_1.png` stays empty

Printer model ids: X1C `BL-P001`, X1 `BL-P002`, X1E `C13`, P1P `C11`, P1S `C12`, A1 `N2S`, A1 mini `N1`, H2D `O1D`.
Generic filament ids (`tray_info_idx`): PLA `GFL99`, PETG `GFG99`, ABS `GFB99`, ASA `GFB98`, PC `GFC99`, PA `GFN99`, TPU `GFU99`. The profile name is "Generic PLA" (without "@BBL X1C").

## The picture on the printer (also for non-planar paths)

Bambu Studio renders its plate picture from the model. A non-planar path has no model Bambu Studio could show. LARGER.slicer draws the picture **from the G-code itself** (GcodePreview.cs):
- every extruding move from the first `;LAYER:` on becomes a shaded tube in the filament colour, seen from the front at an angle;
- the start code and the purge line are left out.

It goes into the `.gcode.3mf` as `plate_1.png` and the other pictures. Plain G-code (all printers except the Ginger) gets the same picture as a thumbnail block in its head (`; thumbnail begin 300x300 …`), which Bambu, Prusa, Klipper web pages and OctoPrint plug-ins read.

## AMS mapping when sending over the network

`Send to Printer` (Bambu LAN) sends the MQTT `project_file` command with:
- `ams_mapping`: one value per project filament = the tray, `ams_id × 4 + slot` (0-based); `-1` = not mapped or the external spool; padded to 5 values.
- `ams_mapping2`: the same as `{ams_id, slot_id}` pairs; external spool = `{255, 0}`, unused = `{255, 255}`.
- `use_ams`: true when a slot is set.

## AMS 2 Pro, AMS HT, several AMS

- **Several AMS units:** up to 4 on X1/P1 (`ams_id` 0–3, trays 0–15).
- **AMS 2 Pro:** behaves like an AMS (4 slots) in the mapping.
- **AMS HT:** a single slot with its own ids from 128 (128–135).
- **In the G-code:** `M620 S{tray}` counts all trays together (`S4` = first slot of the second AMS). The slot input of `Machine` covers only the first AMS (1–4). With the `.gcode.3mf` and "pick on the printer" any unit works.

## What the printer checks (likely causes of "The current model does not support …")

- **Nozzle:** the nozzle diameter and type in the file must match the printer's setting. 0.8 mm needs the 0.8 nozzle set on the screen; on X1 it is hardened steel, on P1 stainless steel.
- **Printer model:** must match the printer.
- **Filament:** the filament type must be one the printer and the chosen slot allow.

*Not confirmed* which check gives the message. LARGER.slicer now writes all of these values the way Bambu Studio does.

## Bambu Connect

Bambu Connect needs a fuller `project_settings` (Bambu Studio writes about 550 keys). With the short file it may refuse to open; then use the SD card or Bambu LAN with Developer Mode.

## First layer with the 0.8 mm nozzle

The examples print the first layer 0.2 mm high with the 0.82 mm line, so the thick bead is pressed onto the plate and sticks. From the second layer on the layer height applies (0.4 mm). The rule of at least 1.8 mm for the first layer is for the Ginger and pellet printers only.
