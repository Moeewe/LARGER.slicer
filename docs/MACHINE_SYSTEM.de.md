# Konzept: Maschinen, Werkzeuge und Abläufe einbinden

Stand 07.12.2026 · **Vorschlag, nicht entschieden** (`G-01`). Baut auf dem auf, was es in 2.0.18 schon gibt
([OWN_MACHINES.md](OWN_MACHINES.md), [ARCHITECTURE.md](ARCHITECTURE.md)), und ändert nichts daran, bis die
offenen Punkte am Ende abgenickt sind. Englische Fassung folgt nach dem Abnicken (Projektausnahme `T-05`).

**Ziel:** Fast jeden 3D-Drucker, jede Fräse und jeden Roboter ohne Programmieren einbinden – mit so viel
Geometrie, wie gerade da ist (anfangs nur die Druckplatte, später die ganze Zelle) –, eigene Slicing-Logik
aus Grasshopper-Skripten übernehmen, und Abläufe mit Werkzeugwechsel fahren (erst drucken, Extruder gegen
Spindel tauschen, dann fräsen).

---

## 1. Was es heute schon gibt – und wo es klemmt

| Baustein | Heute | Lücke |
|---|---|---|
| G-code-Maschine | `.machine`-Textdatei (kind, bed, Start/Layer/End-Code, Extrusion, Grenzen, `head`, `keep free`) | – |
| 3D-Modell Portal/Bettschubser | `.3dm` mit Layern `Frame`, `Bed`, `Z`, `Y`, `X`, `TCP` → bewegt sich, Kollision | Nur kartesische Achsen; keine „nur Druckplatte“-Stufe ausdrücklich |
| Roboterarm | Robots-Bibliothek (`.xml` + `.3dm`), eigene Kinematik (6 Achsen, Kugelgelenk-Handgelenk) + UR eigen | Roboter ist **nicht** in einer Datei beschrieben: Arm, Werkzeug, Basis, Bett, Achsen, Zelle werden in 5–6 Komponenten zusammengesteckt |
| Werkzeug am Roboter | `Robot Tool`: ein TCP, ein Mesh, Gewicht, Ein/Aus-Code (UR) | Nur **ein** Werkzeug je Programm; kein Werkzeug als Datei, kein Wechsel |
| Externe Achsen | Schiene, Drehtisch (`ExternalAxis`) | Nur als Komponenten-Eingänge, nicht in der Maschinendatei |
| Zelle | `Cell Geometry`, `Documents/LARGER/Cells/*.3dm` | getrennt von der Maschine |
| Werkzeugwechsel | Zünd: `CNC - Tool Magazine`, `XX351` | nur Zünd, nur Fräser |
| Fremde Pfade | `Import G-code` (Cura, PrusaSlicer, GH-Skripte, .dxr), `Curves to Layers`, `Curve Continuous Path` | Kein Eingang für **Ebenen/Punkte + Breite/Höhe/Fluss** direkt aus einem Skript |
| Ausgabeformate | G-code (Marlin/Klipper/Bambu), KRL, URScript, Weber DXR, Zünd PLT | Fest im Code verdrahtet; Nicht-KUKA-Arme bekommen nur eine Warnung |

Der Grundsatz bleibt: **Maschinen sind Daten, nicht Code** (`G-04`, DECISIONS „Extrusion factors as
numbers, not code“). Das Konzept erweitert die Daten, es führt keine Plug-in-Programmierung ein.

---

## 2. Das Modell in einem Bild

```
 Maschinen-Paket (Ordner)                      Werkzeug-Paket (Ordner)          Ablauf (Job)
 ┌──────────────────────────────┐              ┌───────────────────────┐        ┌─────────────────────────────┐
 │ Meine Zelle.machine          │  nutzt  ───▶ │ AE20.tool + AE20.3dm   │        │ 1 Drucken   Werkzeug AE20   │
 │  · Kinematik (gantry/robot)  │              │ Spindel.tool + .3dm    │ ◀───── │   Pfad: Toolpath            │
 │  · Arm (Bibliothek/DH-Tabelle)│             │  · TCP, Gewicht, Art   │        │ 2 Wechsel   AE20 → Spindel  │
 │  · Achsen (Schiene, Tisch)   │              │  · Ein/Aus/Wechsel-Code│        │ 3 Fräsen    Werkzeug Spindel│
 │  · Ausgabe (KRL, G-code, …)  │              └───────────────────────┘        │   Pfad: Fräsbahn            │
 │  · Werkzeugplätze (Magazin)  │                                               └──────────────┬──────────────┘
 │  · Geometrie-Stufe 0…3       │                                                              │
 │ Meine Zelle.3dm (Layer)      │                                                              ▼
 └──────────────────────────────┘                            ein Programm / mehrere Dateien + eine Simulation
```

Drei Dinge, sauber getrennt:

1. **Maschine** – was sich bewegt und welche Datei sie versteht.
2. **Werkzeug** – was vorne dran ist (Extruder, Spindel, Stift, Kamera …), wiederverwendbar über Maschinen.
3. **Ablauf (Job)** – welche Operation mit welchem Werkzeug in welcher Reihenfolge.

Der **Pfad** bleibt das eine gemeinsame Stück dazwischen (`Toolpath` für Drucken, Fräsbahn für Fräsen):
egal ob ihn LARGER.slicer slict oder ein eigenes Grasshopper-Skript liefert.

---

## 3. Maschine als Paket

### 3.1 Ein Ordner, eine Hauptdatei

`Documents/LARGER/Machines/Meine Zelle/` enthält `Meine Zelle.machine` und daneben, was sie braucht
(`.3dm`, Arm-`.xml`, eigene Werkzeuge). Eine einzelne `.machine`-Datei direkt in `Machines/` gilt weiter –
**jede heutige Datei bleibt gültig**, alle neuen Schlüssel sind optional.

Neu ist eine feste `id` (`D-01`): Programme, `.gh`-Dateien und Jobs merken sich die `id`, nicht den Namen.
Fehlt sie, wird sie aus dem Dateinamen abgeleitet und beim nächsten „Save machine“ geschrieben.

### 3.2 Neue Schlüssel und Blöcke (Vorschlag)

```text
id = fhm-kuka-kr120
name = FH Münster MSA
manufacturer = KUKA
kind = robot
status = tested            # draft | tested | verified (siehe 7)
output = krl               # gcode | krl | urscript | dxr | plt   (später rapid, …)

# ---- Arm: aus der Robots-Bibliothek ODER als eigene Tabelle
arm = FH Muenster MSA.xml : KR120_R2700_2     (oder eingebaut: KR120_R2700_2, KR6-R900, KR10-R1100, KR150-2)
# arm dh = a d alpha min max speed  (6 Zeilen, falls kein .xml)

base = 0 0 0  0 0 0        # Fuß des Arms in Weltkoordinaten (x y z a b c)
work base = 1500 0 800  0 0 0  # $BASE: Ecke des Druckbetts
bed = 1000 x 1000 x 1000

# ---- externe Achsen (heute nur als Komponenten)
axis E1 = rail  dir 1 0 0  range 0 6000  speed 1000
axis E2 = turntable  at 2000 0 700  range -360 360  speed 90  coupled

# ---- Werkzeuge: welche, und wo sie im Magazin liegen
tool = AE20                 # sucht AE20.tool hier, dann in Documents/LARGER/Tools
tool = Spindel HSD 3kW
place 1 = AE20       at 2600 -800 900  0 180 0
place 2 = Spindel HSD 3kW  at 2600 -1100 900  0 180 0
tool change time = 90       # s, für die Zeitschätzung

model = FH Muenster MSA.3dm
```

```text
[tool change]               # geschrieben bei jedem Wechsel; {from} {to} {place from} {place to}
; Wechsel {from} -> {to}
...KRL / G-code des Herstellers für den Wechsler...
```

Für G-code-Maschinen mit Werkzeugwechsler (E3D ToolChanger, Prusa XL, Bambu H2-Reihe, Snapmaker) heißt
der Block genauso und enthält `T{to}` bzw. das Makro; Bambus Mehrdüsen-Logik passt hier später hinein.

### 3.3 Geometrie in Stufen – jede Stufe funktioniert

| Stufe | Was man liefert | Was man bekommt |
|---|---|---|
| **0 Platte** | nur `bed = …` | graue Platte, Arbeitsraum-Prüfung (Punkte außerhalb), Kopf als Ersatzkörper |
| **1 Hülle** | `bed` + `envelope = x y z` oder ein Quader/Mesh auf Layer `Frame` | dazu: Kollision Kopf ↔ Rahmen grob |
| **2 Bewegte Teile** | `.3dm` mit Layern je Achse (heute: `Frame Bed Z Y X TCP`; Roboter: Arm aus Bibliothek) | Maschine bewegt sich in der Simulation, echte Kollision |
| **3 Zelle** | zusätzlich Layer `Cell::Floor`, `Cell::Fence`, `Cell::Table`, `Cell::Magazine` … | Kollision mit Umgebung, Werkzeugablage sichtbar, Sicherheitszonen |

Regel: **Was fehlt, wird ersetzt und gesagt, nie still** (`G-08`). Jeder Bericht nennt die Stufe:
„Geprüft mit Stufe 0 (nur Platte): Rahmen und Zelle nicht geprüft.“

Die Layer-Konvention bleibt die heutige (`Frame`, `Bed`, `Z`, `Y`, `X`, `TCP`) und wird nur ergänzt:
`Cell::…` für Stufe 3, `Place 1`, `Place 2` … für Magazinplätze (je ein Punkt/Ebene). Ein Roboterarm bleibt im
Bibliotheksformat (`.xml` + `.3dm` mit `RobotArm.HERSTELLER.MODELL`), damit vorhandene Robots-Bibliotheken
weiter passen.

### 3.4 Eigener Roboter

1. Arm aus der Robots-Bibliothek nehmen, falls er dort ist (KUKA, ABB, UR, Stäubli, Fanuc …).
2. Sonst `arm dh` mit sechs Zeilen (a, d, alpha, Bereich, Geschwindigkeit) und sieben Meshes (Fuß + 6 Glieder)
   in der Grundstellung auf Layern `0` … `6` – das Format, das der Kern heute schon liest.
3. Die Ausgabe entscheidet `output`. **Heute echt:** KRL, URScript, Weber DXR. Ein ABB-/Fanuc-Arm rechnet
   richtig, bekommt aber KUKA-Achsvorzeichen und KRL – das bleibt ein **Fehler mit Satz**, bis es einen
   Postprozessor für ihn gibt (siehe 8, Schritt 6). Kein stilles „wird schon passen“.

---

## 4. Werkzeug als Paket

`Documents/LARGER/Tools/AE20.tool` + `AE20.3dm`:

```text
id = ae20
name = AE20 Extruder
kind = extruder          # extruder | spindle | pen | knife | camera | other
weight = 18
centroid = 0 0 180
mount = iso-flange-125   # optional: passt nur an Flansche/Wechsler dieser Art
nozzles = 3 5 8          # extruder: mögliche Düsen; spindle: max rpm = 24000
[on]   ; Extruder an (je Ausgabeformat: [on krl], [on gcode], [on urscript])
[off]
[pick] ; was beim Aufnehmen passiert (Kupplung zu, Strom an …)
[drop]
```

Im `.3dm`: Layer `Tool` (Körper, so gezeichnet, dass der Flansch Welt-XY im Ursprung ist – wie heute bei
`Robot Tool`) und Layer `TCP` mit **einer Ebene** (Ursprung = Düsenspitze bzw. Fräserspitze, Z ins Werkzeug).
Damit sind TCP und Modell an einer Stelle (`G-05`) und können nicht auseinanderlaufen – der Fehler beim
AE20 (2.0.18) wäre so nicht möglich gewesen.

Die heutige `Robot Tool`-Komponente bekommt einen `File`-Eingang; ihre bisherigen Eingänge überschreiben
einzelne Werte (wie `Machine` heute mit `File`).

---

## 5. Eigene Slicing-Logik aus Grasshopper-Skripten

Grundidee: **LARGER.slicer muss die Logik nicht kennen – nur ihr Ergebnis in einer festen Form.** Sobald ein
Skript einen `Toolpath` abgibt, laufen alle Prüfungen, Simulation, Werkzeugwechsel und jede Ausgabe wie bei
eigenen Pfaden.

Vier Türen, nach Reichtum geordnet:

| Tür | Skript liefert | Komponente | Status |
|---|---|---|---|
| A | Kurven je Layer | `Curves to Layers` → Walls/Infill/Continuous Path | gibt es |
| B | eine fertige Linie (Kurven in Reihenfolge) | `Curve Continuous Path` | gibt es |
| C | **Ebenen oder Punkte in Reihenfolge**, optional je Punkt Breite, Höhe, Fluss, Rolle, Layer, Speed | **neu: `Path from Planes`** | Vorschlag |
| D | fertiger Maschinentext (G-code, .dxr, KRL) | `Import G-code` (KRL neu) | gibt es (ohne KRL) |

Tür C ist der wichtige Schritt: die meisten Hochschul-Skripte (FH-Münster-Definition, Robots-Workflows)
erzeugen Zielebenen. `Path from Planes` nimmt sie, ergänzt Fehlendes mit Regeln (Breite aus Print Settings,
Höhe aus dem Abstand zur Lage darunter, Rolle `Wall`) und sagt im Bericht, was ergänzt wurde.
Gegenstück: **neu `Deconstruct Toolpath`** (gibt es noch nicht) als offizieller Weg zurück
ins Skript – so kann ein Skript auch nur einen Teil ändern (z. B. Fluss je Punkt).

**Rezepte (später):** Ein Skript, das sich bewährt, wird als `.ghuser`-Cluster mit festen Ein-/Ausgängen
(`Geometry`, `Print Settings` → `Toolpath`) in `Documents/LARGER/Recipes/` abgelegt und erscheint wie eine
Komponente. Kein eigenes Plug-in-API, kein Code im Plug-in – nur die Ein-/Ausgangsnamen sind vereinbart.

---

## 6. Abläufe mit Werkzeugwechsel (Drucken → Fräsen)

### 6.1 Operation und Job

- **Operation** = Werkzeug (`id`) + Pfad + Einstellungen + Name. Ein Pfad ist entweder ein `Toolpath`
  (Drucken, Stift, Schneiden) oder eine Fräsbahn (`ReliefMill`/`Own Path`).
- **Job** = Maschine + Liste von Operationen in Reihenfolge. Zwischen zwei Operationen mit verschiedenem
  Werkzeug setzt der Job einen Wechsel ein (Platz aus der Maschine, Block `[tool change]`, Werkzeug-`[drop]`
  und `[pick]`).

Neue Komponenten (GH1 + GH2, Kern in `Toolpaths/`, `C-01`): `Operation` und `Job`. `Machine G-code`,
`Robot Program` und `Robot Simulation` nehmen statt eines Pfads auch einen Job.

### 6.2 Was der Job prüft und zeigt

- **Simulation über alle Operationen:** das Werkzeug wird am Platz abgelegt und das neue aufgenommen,
  mit dem richtigen Mesh in der Kollision.
- **Rohteil fürs Fräsen = gedrucktes Teil.** Der Druck-Pfad ergibt einen Körper (Raupen als Volumen, wie
  der „Printed“-Layer der Simulation). Die Fräs-Operation nimmt ihn als Rohteil statt eines Blocks; so
  zeigt die Abtragssimulation, wo wirklich Material ist, und warnt, wo der Fräser ins Leere oder zu tief
  geht. Aufmaß kommt aus Linienbreite und Toleranz.
- **Abkühlen/Warten:** eine Operation „Wait“ (Zeit oder Bedingung) zwischen Drucken und Fräsen,
  weil PETG/rPETG vor dem Fräsen fest sein muss.
- **Bezug:** alle Operationen in **einem** `work base`; wird das Teil umgespannt, ist das eine eigene
  Operation „Neu einmessen“ mit Hinweis im Bericht.
- **Eine oder mehrere Dateien:** je nach Steuerung. KRL: ein Programm mit Unterprogrammen je Operation.
  Zünd: getrennte PLT. G-code mit Wechsler: eine Datei. Weber: eine .dxr je Druck-Operation.

### 6.3 Was nicht automatisch geht (und gesagt wird)

Wechsler-Mechanik, Kupplung, Medien (Druckluft, Kühlung, Absaugung) kennt LARGER.slicer nur als Code-Text
aus der Werkzeug-/Maschinendatei. Ob ein Wechsel sicher ist, prüft die Simulation nur geometrisch.
Der Bericht nennt das ausdrücklich.

---

## 7. Der Einführungsprozess für eine neue Maschine

Sieben Schritte, jeder endet mit einem prüfbaren Ergebnis. Ein `status` in der Datei hält fest, wie weit
die Maschine ist; die Komponenten zeigen ihn an (draft = gelb).

| # | Schritt | Ergebnis | prüfbar durch |
|---|---|---|---|
| 1 | **Anlegen**: Name, Art (`kind`), Ausgabe (`output`), Arbeitsraum | `.machine` mit `status = draft` | `Machine` zeigt Platte (Stufe 0) |
| 2 | **Code**: Start/Layer/End bzw. KRL-Kopf; Werte (`set …`) | Datei schreibt sich | `Machine G-code` / `Robot Program` ohne Fehler, Text lesen |
| 3 | **Werkzeug(e)**: `.tool` wählen oder anlegen, TCP | Werkzeug in der Simulation an der richtigen Stelle | Spitze trifft den ersten Pfadpunkt |
| 4 | **Geometrie**: Stufe wählen (0–3), Modell zuordnen | Maschine bewegt sich | Simulation ohne Rot |
| 5 | **Trockenlauf**: Luftdruck/-fahrt 50 mm über dem Bett, langsam | Fahrweg stimmt, Achsen richtig herum | Mensch an der Maschine, Hand am Not-Aus |
| 6 | **Testteile**: Extrusionsfaktor-Test, Wand-Test; bei Fräsen Probelauf in Schaum | Faktor, Höhe, Nullpunkt | Messwerte in die Datei, `status = tested`, Datum |
| 7 | **Freigeben**: Notizen, Fotos, Grenzen (`note`, `keep free`) | `status = verified` | erst dann in der Hausdefinition |

Dafür eine Komponente **`New Machine`** (oder ein Ablauf in LARGER.app), die Schritt 1–4 als Fragen
führt und die Dateien schreibt; Schritt 5–7 bleiben bewusst beim Menschen. Die Bibliothek
`EXAMPLE FILES/Machines/` bekommt je Art eine Vorlage (gantry, bedslinger, robot + Werkzeug, robot mit
Wechsler).

---

## 8. Reihenfolge der Umsetzung (klein und rückbaubar, `G-11`)

Jeder Schritt ist einzeln nutzbar und ändert keine bestehende `.gh`-Datei.

1. **Roboter-Zelle als `.machine`** – `kind = robot` liest `arm`, `base`, `work base`, `axis …`, `model`;
   `Robot Cell` bekommt den Eingang `Machine`. Fünf Komponenten werden eine Datei. **Gebaut 07.12.2026 (Unreleased)**:
   `Toolpaths/RobotCellFile.cs`, Vorlage `EXAMPLE FILES/Machines/Template Robot Cell.machine`, OWN_MACHINES.md 4.
2. **Werkzeug als `.tool`** – `Robot Tool` mit `File`; AE20 als erste Datei, `tool = …` in der Maschinendatei.
   **Gebaut 07.12.2026 (Unreleased)**: `Toolpaths/RobotToolFile.cs`, Vorlagen `Template Tool.tool`, `AE20 Extruder.tool`.
   Die UR-Werkzeuge bleiben vorerst Presets.
3. **`Path from Planes` + `Deconstruct Toolpath`** – die Tür für eigene Skripte. **Gebaut 07.12.2026 (Unreleased)**:
   `Toolpaths/PathFromPlanes.cs`, Komponenten im Slicer-Tab (Ausgabe-Gruppe) für GH1 und GH2.
4. **Geometrie-Stufen 0–3** ausdrücklich im Bericht; Layer `Cell::…` und `Place n`.
5. **Operation, Job, Werkzeugwechsel** – erst G-code mit `T`/`[tool change]` und KRL; Simulation über
   alle Operationen; gedrucktes Teil als Fräs-Rohteil.
6. **Weitere Postprozessoren** nach Bedarf (ABB RAPID zuerst, weil am häufigsten an Hochschulen).
7. **`New Machine`-Assistent** und Vorlagen; Tutorial („in Minuten verbinden“ aus FEATURES-Ideen).

Schritt 1–3 passen zur laufenden Zusammenlegung von Machine/Export/Check in 2.x; ab Schritt 5 wäre es
eher eine 2.1/3.0-Geschichte.

---

## 9. Entscheidungen, die bei dir liegen (`K-07`)

1. **Ordner-Paket oder eine Datei?** Vorschlag: beides erlaubt, Ordner empfohlen, sobald es mehr als
   `.machine` + `.3dm` sind.
2. **Werkzeuge getrennt (`.tool`) oder als Block in der Maschinendatei?** Vorschlag: getrennt, weil der
   AE20 an mehreren Zellen hängt.
3. **Job in Grasshopper oder erst in LARGER.app?** Vorschlag: Kern in `Toolpaths/`, Komponenten in GH;
   die App nutzt denselben Kern.
4. **Welcher Postprozessor nach KRL/URScript zuerst?** Vorschlag ABB RAPID – gibt es einen konkreten Roboter,
   der wartet?
5. **Echte Hybrid-Zelle?** Drucken → Fräsen am selben Roboter setzt einen Wechsler (oder Handwechsel mit
   Pause) voraus. Gibt es an der FH einen, oder planen wir zuerst „Handwechsel mit Pause + neu einmessen“?
6. **Status-Stufen** `draft / tested / verified` – reicht das, und wer darf `verified` setzen?
7. **Rezepte (`.ghuser`)** jetzt oder erst, wenn `Path from Planes` steht? Vorschlag: danach.

Nichts davon ist gebaut. Nach dem Abnicken: englische Fassung als `MACHINE_SYSTEM.md`, Zeilen in
`FEATURES.md` (Status *next*/*idea*) und in der Handbuch-Karte.
