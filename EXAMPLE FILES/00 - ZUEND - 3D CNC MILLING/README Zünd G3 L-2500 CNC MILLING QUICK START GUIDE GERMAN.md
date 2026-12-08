# Zünd G3 L-2500 - 3D-CNC-Fräsen Schnellstart

[English](README%20Z%C3%BCnd%20G3%20L-2500%20CNC%20MILLING%20QUICK%20START%20GUIDE%20ENGLISH.md) · **Deutsch**

## Die Maschine

**Zünd Digital Cutter G3 L-2500**  
3-Achsen-CNC-Fräs- und Schneidsystem für große Formate

### Technische Daten

| Merkmal | Wert |
|--------------|-------|
| **Modell** | Zünd G3 L-2500 Digital Cutter |
| **Arbeitsbereich** | Breite: 1800 mm, Länge: 2500 mm |
| **Arbeitshöhe** | 50 mm (normaler Betrieb) |
| **Durchlasshöhe** | 60 mm (größte Materialhöhe unter dem Balken) |
| **Modulträger** | 3-fach-Modulträger mit wechselbaren Werkzeugen |
| **Kamera** | Eingebaute kompakte Farbkamera (ICC) |

### Das Fräsmodul

**Fräsmodul RM-A, 1 kW mit MMS (Minimalmengenschmierung)**

- **Spindel**: luftgekühlte Hochfrequenzspindel mit pneumatischer 6-mm-Spannzange (QC-Schnellwechsel)
- **Leistung**: 1 kW
- **Spannzange**: 6 mm Schaftdurchmesser
- **Kühlung**: Minimalmengenschmierung (MMS)
- **Absaugung**: starke Absaugung mit elektronisch gesteuerter Saugglocke
- **Z-Ausgleich**: gleicht die Materialoberfläche aus, damit die Tiefe genau stimmt
- **Werkzeugwechsel**: automatischer Fräserwechsler (ARC) mit einstellbarem Magazin
  - Platz: bis zu 6 normale + 2 Sonderfräser (zusammen 8 Werkzeuge)
  - Extras: automatische Reinigung, Scan der Magazinplätze

### Die Fräser

**Universal-Fräserset (6 mm Schaftdurchmesser)**

**Zünd Multipurpose (9 Stück):**
- 2× R202-A (Ø2.0mm / 6mm / 1 Schneide)
- 2× R204-A (Ø4.0mm / 14mm / 1 Schneide)
- 2× R206-A (Ø6.0mm / 22mm / 1 Schneide)
- 1× R141-A (V-Nut 90°)
- 2× E6-A (Ø6mm / 92° / 1 Schneide)

**Zünd ACM (6 Stück):**
- 2× R207-A (Ø2.0mm / 6mm / 1 Schneide)
- 2× R208-A (Ø3.0mm / 8mm / 1 Schneide)
- 2× R209-A (Ø4.0mm / 8mm / 1 Schneide)

### Vakuum

- **Einstellbare Vakuumfläche**: lässt sich an die Größe des Materials anpassen
- **Unterlage**: 4× Fräsunterlage Sealgrip (1m × 1.6m)
- **Schneidunterlage**: PLP-Schneidmatte (anthrazit), 2.5mm dick, 1880mm × 2884mm (4-teilig)

### Absaugung

- **Sauger**: CLEANTEX CTM 48 E Industriesauger
- **Zweck**: saugt die Frässpäne ab
- **Dabei**: kompaktes Reinigungsset

### Weitere Ausstattung

- **Laserpointer**: eingebaut, damit du das Material genau ausrichten kannst
- **Schlauchführung**: am Portal montiert (Raumhöhe mindestens 3.0m)
- **Kamera**: ICC-Farbkamera, erkennt Passermarken sicher
  - geht auch bei wenig Farbkontrast und schlechtem Licht
  - geht auch bei spiegelnden Materialien
  - hat 3 Anschlüsse für angetriebene Werkzeuge
- **Framegrabber-Box**: steuert die ICC-Kamera über Zünd Cut Center (V3.5.6+) oder MIND Software (V6.1+), Anschluss über USB-C

## Wichtig vor dem Arbeiten

⚠️ **WICHTIG FÜR DEN BETRIEB**

1. **Normalbetrieb**: Normales Schneiden und 2D-Arbeiten machst du mit der Software **Zünd Cut Center**
2. **Grasshopper**: Die LARGER.slicer-Komponenten im Reiter **LARGER > CNC** (`CNC - Plate`, `CNC - Cutter`, `CNC - Tool Magazine`, `CNC - Rough and Finish` oder `Example 9 - Milling on the Zünd` im Bereich Quick Start) sind nur für das **3D-Fräsen von Höhenmodellen** gemacht. Das Beispiel ist `Zünd Rough and Finish (height model).gh` in diesem Ordner
3. **Grenzen beim Material**: Materialdicke höchstens 50mm Arbeitshöhe, 60mm Durchlasshöhe
4. **Sicherheit**: Halte dich immer an die Sicherheitsregeln von Zünd und sorge dafür, dass die Absaugung läuft

## Was du brauchst

- Rhino 8 oder 9 mit Grasshopper (Grasshopper 2 in Rhino 9 hat dieselben CNC-Komponenten)
- LARGER.slicer 2.0 oder neuer
- 3D-Geometrie in Rhino (Mesh, Fläche, Brep oder SubD), in Millimetern

### Der alte Weg (CNC - Program, archiviert)

Bis 1.3 gab es eine einzige Komponente, `CNC - Program` mit `CNC - Cutter Selector`. Sie machte einen Zickzack-Durchgang (Boustrophedon) und eine PLT-Datei. Ihre Definition liegt jetzt in `../99 - ARCHIVE/Zünd HPGL PLT MSA (CNC - Program, old).gh`; `ZündHGPL PLT MSA.3dm` bleibt in diesem Ordner. Ab 2.0.5 sind beide Komponenten nicht mehr in der Werkzeugleiste (alte Dateien öffnen sie noch). Nimm `CNC - Rough and Finish` und `CNC - Cutter`: Sie schruppen in Ebenen, schlichten mit einem Kugelfräser, schneiden das Teil aus und prüfen das Ergebnis, bevor eine Datei geschrieben wird.

## Schnellstart: eine Topografie in drei Schritten fräsen

Zieh **Example 9 - Milling on the Zünd** (LARGER > Quick Start) auf die Leinwand oder öffne `Zünd Rough and Finish (height model).gh`. Eine Topografie
wird aus einer Platte geschruppt, mit einem Kugelfräser geschlichtet und am Ende rundum ausgeschnitten.

| Schritt | Komponente | Was du machst |
|---|---|---|
| 1 | **CNC - Relief** oder *Dein Modell* | wähle eines von 12 Reliefs (Geländemodell, Fassade, Schuppen, Gewölbe ...), oder trenn den Draht und klick mit rechts auf *Dein Modell* > Set one Geometry: dein Mesh, deine Fläche oder dein Brep, in Millimetern, irgendwo im Raum |
| 2 | **CNC - Plate** | miss die echte Platte und gib Length, Width, Thickness ein; wähle Material. Das Modell kommt in die Mitte, sein höchster Punkt liegt einen halben Millimeter unter der Oberseite |
| 3 | **CNC - Tool Magazine**, **CNC - Cutter** (2x) | Das Magazin sagt, welcher Fräser auf welchem Platz der Maschine sitzt (Example 9 hat es; stell es so ein, wie die Maschine bestückt ist, die Plätze kannst du jederzeit ändern). Ein dicker Flachfräser (R206-A), ein Kugelfräser; mit verbundenem Magazin finden sie ihren Platz selbst. **Magazine** am Fräser = der Platz, auf dem der Fräser wirklich sitzt. Das brauchst du nur ohne Magazin oder für einen Fräser, den du von Hand wechselst (1 bis 10: die Maschine hält an und fragt danach). Ein Fräser, der nicht in der Liste steht: ab 2.0.5 **Cutter** 6 (eigener Flachfräser) oder 7 (eigener Kugelfräser) mit den Eingängen Diameter, Cutting Length, Max Depth und Spindle Speed (das alte CNC - Own Cutter öffnet sich in alten Dateien noch). **Module**: 11, 21 oder 31, das Modul, in dem die Frässpindel sitzt (FH Münster: 31) |
| 4 | **CNC - Rough and Finish** | die Komponente zeigt READY oder STOP mit dem Grund (z. B. *STOP: plate too thick for the cutter*); die Sprechblase darüber sagt, was du tun sollst. Solange STOP dasteht, wird nichts geschrieben. Mit Rhino auf Deutsch sind die Meldungen deutsch und nennen die Eingänge so wie die deutsche Leinwand (Dicke, Halterung, Zustellung ...) |
| 5 | Rhino | orange = Schruppen, blau = Schlichten, rot = Ausschneiden, grau = Wege mit angehobenem Fräser, dazu das fertige Teil |
| 6 | *Save PLT* | die Datei landet auf dem Schreibtisch. Lade sie in Zünd Cut Center |

### Der schnellste Weg: CNC - Easy Mill (ab 2.0.7)

1. Zieh **CNC - Easy Mill** (LARGER > CNC) auf die Leinwand.
2. Verbinde dein Modell mit **Model** (Mesh, Fläche, Brep oder SubD, in Millimetern).
3. Miss die Platte und stell **Length**, **Width**, **Thickness** und **Material** ein.
4. Lies **Status**: *READY: about N min* → klick **Save PLT** und lade die Datei in Zünd Cut Center. *STOP: …* → die Zeile sagt, was du ändern musst.

Alles andere ist so eingestellt wie an der Maschine der FH Münster: Der R206-A schruppt von seinem Magazinplatz, ein 6-mm-Kugelfräser schlichtet aus Platz 1 des Magazins (dort statt des R202-A: vor dem Fräsen einsetzen), das Teil wird bis 22 mm Plattendicke mit 4 Haltestegen ausgeschnitten und bleibt in dickeren Platten stecken. Für andere Fräser, feineres Schlichten oder eine andere Halterung nimm `CNC - Rough and Finish` mit `CNC - Plate` und `CNC - Cutter`.

### Für Studierende: drei Regeln für die Platte

Der längste Fräser, der 6-mm-R206-A, kommt nur **22 mm** tief ins Material (so lang ist seine Schneide). Also:

1. **Platte bis 22 mm dick:** Das Teil wird ausgeschnitten (Hold *Cut out, tabs hold it*).
2. **Dickere Platte:** Hold **Stays in the plate**, Height von `CNC - Plate` **Level with the top of the plate** (die Voreinstellung), und ein Modell höchstens 22 mm hoch. Das Teil bleibt in der Platte; säg es danach heraus, wenn nötig.
3. **Rand:** Die Platte ist in X und in Y mindestens 2 x (10 mm + 6 mm) größer als das Modell. So bleibt der Rest der Platte steif und hält das Teil.

Wie viel ein Fräser in einem Durchgang abnimmt, ist die Zustellung, **Step Down** an `CNC - Cutter`; wie weit die Bahnen auseinanderliegen, ist **Stepover**. 0 = aus den Schnittdaten des Materials.

### Schnittdaten: das Material bestimmt Geschwindigkeiten und Ebenen

**Material** von `CNC - Plate` bringt die Frästabelle der Zünd mit (FH Münster, Dezember 2026): für jeden Fräser
Drehzahl, Vorschub, Eintauchen, Vorschub beim Schlichten, wie tief eine Ebene geht und wie weit die Bahnen beim Schruppen auseinanderliegen.
`CNC - Rough and Finish` nimmt sie selbst und sagt in Info, welche Zeile es genommen hat. Beispiel MDF, R206-A:
20000 U/min, Vorschub 62.5 mm/s (`VS6.25` in der PLT, cm/s), Eintauchen 25 mm/s (`VW2.5`), 2.2 mm pro Ebene; der Kugelfräser 6 mm
schlichtet mit 50 mm/s. Eine 20-mm-Platte wird in 10 Ebenen zu 2 mm ausgeschnitten.

Kein Fräser geht in einem Durchgang tiefer, als seine Schneide lang ist: **2 mm → 5 mm, 3 mm → 11 mm, 4 mm → 14 mm,
6 mm → 22 mm**. So tief kommt er auch in die Platte.

| Material | 2 mm (R202-A) | 3 mm (R208-A) | 4 mm (R204-A) | 5 mm (R205-A) | 6 mm (R206-A) |
|---|---|---|---|---|---|
| MDF | 35000 U/min, 25-33 mm/s, 0.8 mm | 30000, 33-47, 1.2 | 25000, 42-58, 1.5 | 23000, 44-66, 1.8 | 20000, 50-75, 2.2 |
| Sperrholz | 30000, 20-30, 0.8 | 25000, 30-42, 1.2 | 23000, 33-50, 1.5 | 22000, 38-58, 1.7 | 20000, 42-67, 2.2 |
| HDF | 27500, 20-28, 0.7 | 25000, 28-40, 0.85 | 23000, 30-45, 1.2 | 21000, 35-52, 1.4 | 17000, 35-58, 1.8 |
| Acryl | 25000, 13-20, 0.4 | 21500, 17-25, 0.65 | 18500, 20-33, 0.9 | 18000, 25-40, 1.0 | 16000, 30-50, 1.2 |
| Schaum (Styrodur) | | | | | R219-A / R220-A: 9000 U/min, 180 mm/s, 15 mm |

Von einem Bereich wird die Mitte genommen. Kugelfräser nehmen die Zeile ihres Durchmessers mit halber Tiefe. Jeden Wert
kannst du an `CNC - Cutter` einstellen (der gilt dann vor der Tabelle). Materialien und Fräser ändern oder ergänzen: `CNC - Cutting Data`
→ Copy, dann die `.mill`-Datei in `Documents/LARGER/Milling` bearbeiten - siehe [docs/MILLING_DATA.de.md](../../docs/MILLING_DATA.de.md).

### Deine eigenen Bahnen: CNC - Own Path

Für alles, was kein Relief ist (Nuten, Taschen Linie für Linie gezeichnet, Gravuren, eine selbst berechnete Bahn), so
frei wie eigener G-Code für einen Drucker. Beispiel: `Example 10 - Own Paths on the Zünd` im Bereich Quick Start (dasselbe wie `Zünd Own Path (free paths).gh`).

- **Curves**: je eine Bahn, in der Reihenfolge der Liste, in Maschinenkoordinaten: X und Y auf dem Tisch, Z 0 = Tisch,
  die Oberseite der Platte = ihre Dicke.
- **Depth** pro Kurve: 0 = so gefräst, wie gezeichnet (Z = Spitze des Fräsers). Über 0 = auf die Oberseite der Platte gelegt und
  so tief geschnitten, in gleichen Ebenen innerhalb der Zustellung aus den Schnittdaten (geschlossene Kurven gehen rundum, offene hin und her).
- **Cutters** pro Kurve (der letzte gilt für den Rest). Grasshopper nimmt denselben Draht nur einmal: für denselben
  Fräser an zwei Kurven nimm ein zweites `CNC - Cutter`.
- **Feed** pro Kurve in mm/s (0 = Schnittdaten), **Finishing** = Vorschub beim Schlichten, **Point Feeds** = ein Zweig pro
  Kurve, ein Wert pro Punkt ihrer Polylinie: die PLT bekommt ein `VW` überall dort, wo sich der Vorschub ändert.
- Hält an, wenn eine Bahn unter den Tisch geht, tiefer als die Platte oder tiefer, als der Fräser reicht.

### Meldungen und was du tust

| Meldung (Englisch / Deutsch) | Was du tust |
|---|---|
| plate too thick for the cutter / Platte zu dick für den Fräser | dünnere Platte (höchstens 22 mm), oder Regel 2 oben |
| plate too thick to cut through / Platte zu dick zum Durchschneiden | dünnere Platte, oder Hold *Stays in the plate* |
| model higher than the plate / Modell höher als die Platte | dickere Platte, oder das Modell kleiner skalieren |
| model below the table / Modell unter dem Tisch | Height von `CNC - Plate`: *Level with the top of the plate* |
| plate too small / Platte zu klein | größere Platte (Length, Width), oder kleineres Modell |
| Frame too narrow / Rand zu schmal (gelb) | Platte um das Maß größer, das die Meldung nennt, oder Hold *Stays in the plate* |
| cut out without tabs / ohne Haltestege (gelb) | Tabs 4 an `CNC - Rough and Finish`, oder Hold *Cut out, a thin skin holds it* |
| Step Down too deep / Step Down zu tief | Step Down an `CNC - Cutter` höchstens so groß wie die Schneidenlänge, oder 0 |
| two cutters on one place / zwei Fräser auf einem Platz | Magazine an jedem `CNC - Cutter` einstellen, oder `CNC - Tool Magazine` verbinden |

Gelbe Meldungen sind Hinweise: Die Datei wird trotzdem geschrieben. Rote halten sie auf.

### Fräs die Landschaft zuerst in Schaum

Bevor du dein erstes eigenes Teil fräst, fräs die Beispiel-*Topography* aus Example 9 in Schaum. Beim Schlichten bewegen sich X, Y und Z
gleichzeitig (drei Achsen zugleich). Dieser eine Lauf zeigt also, ob die Maschine Z so zählt wie das Plug-in: Die Landschaft
steht wie im Rhino-Modell (nicht gespiegelt, nicht auf dem Kopf), ihre tiefste Stelle liegt so tief unter der Oberseite der Platte, wie der
Bericht sagt („... mm deep at most“), und der Schnitt rundum endet am Tisch. Wenn nicht: aufhören.

Z in der Datei: **0 = Tisch, -Dicke = Oberseite der Platte**, alles dazwischen wird gefräst. Dafür muss die Maschine
auf die Unterlage initialisiert sein (ITI), nicht von Hand auf die Oberseite der Platte.

Was auf der Maschine passiert:

1. **Schruppen**: Der dicke Fräser nimmt den Großteil in Ebenen weg, in Ringen von der Mitte nach außen, immer in dieselbe Richtung (Gleichlauf). Er taucht entlang eines Rings ein, 3 Grad steil.
2. **Schlichten**: Die Maschine wechselt den Fräser (`XX351`), der Kugelfräser fährt rundum über die Fläche, vom Rand nach innen. *Stepover* des Kugelfräsers bestimmt, wie glatt es wird (0.6 mm = Rillen von 0.015 mm mit einem 6-mm-Kugelfräser). Zeilen statt Ringe: *Finishing*.
3. **Ausschneiden**: wieder der dicke Fräser, rundherum, jedes Mal tiefer, bis zum Tisch. *Hold* sagt, was das Teil festhält: Haltestege (8 x 2 mm, 4 Stück), eine dünne Haut von 0.6 mm, oder es bleibt in der Platte (auch mit schrägem Rand). Haltestege und Haut schneidest du mit einem Messer durch. Rund um den Schnitt sollten mindestens 10 mm Platte stehen bleiben.

Gut zu wissen

- Der R206-A schneidet höchstens 22 mm durch. Für dickere Platten wähl *Stays in the plate* oder nimm einen längeren Fräser.
- *Step Down* 0: aus den Schnittdaten des Materials (Tabelle oben). Fräser, die nicht in der Tabelle stehen: Schaum 1 x, PU-Platte 0.7 x, MDF und Sperrholz 0.5 x, HDF 0.3 x, Hartholz 0.33 x, Acryl 0.2 x der Durchmesser. Probier sie an einem Reststück aus.
- Bestückt am 30.11.2026 (FH Münster): Platz 1 2 mm, 2 3 mm, 3 4 mm, 4 6 mm (R206-A), 5 Gravierstichel, 6 leer (10-mm-Halter), 7 V-Nut-Fräser, 8 leer (10-mm-Halter), 9 Sperrstift. Das ist die **Vorlage** von `CNC - Tool Magazine`; der Knopf *Template* stellt sie wieder her. Jeder Platz lässt sich ändern, auch auf die Zünd-Fräser, die als Dateien mitkommen (R205-A, R219-A ...), und auf Fräser, die du mit `CNC - Save Cutter` gespeichert hast; ein Platz aus der Bibliothek behält seinen Fräser über den Namen. Prüf vor jedem Auftrag, ob die Plätze so sind wie in der Maschine.
- **Der Handwechsel ist gesperrt** (seit 12.2026): Am 04.12.2026 hat die Maschine den Fräser abgelegt und ist ohne neuen zur Platte zurückgefahren. Jeder Fräser muss in einem Magazinplatz 1 bis 8 sitzen (`XX351,11` bis `18`); ein Fräser ohne Platz oder mit Handwechsel (`XX351,1` bis `10`, alte Dateien) stoppt `CNC - Rough and Finish` und `CNC - Own Path` mit STOPP. Example 9 und die Beispieldatei haben die 6-mm-Kugel in Platz 1 statt des R202-A: dort einsetzen.
- Ein Fräser, der auf einen bei `CNC - Tool Magazine` leeren Platz gestellt ist, gilt als dort geladen (eine Warnung sagt, ihn einzutragen).
- **Kamera, Ecke der Platte suchen:** Das HP-GL-Handbuch der G3 hat dafür keinen Befehl, nur das Licht der Kamera (`XX191` bis `XX197`), ihren Versatz (`XX992`) und die Kamera als Werkzeug (`SP 8`). Die Kantenerkennung macht Zünd Cut Center (Register → Border). Um sie einzubauen, zuerst an der Maschine einen ZCC-Auftrag mit Kanten-Registrierung exportieren; bis dahin die Platte von Hand an ihre Ecke legen (CNC - Plate, Corner).
- Nur die Oberseite des Modells zählt; Hinterschnitte lassen sich nicht fräsen.

⚠️ Der Fräserwechsel (`XX351`) ist mit diesem Plug-in noch nicht gelaufen. Erster Lauf: Schaum, nichts auf dem Tisch, das
nicht getroffen werden darf, Hand am Not-Aus.

## Dateien

```
00 - ZUEND - 3D CNC MILLING/
├── README Zünd G3 L-2500 CNC MILLING QUICK START GUIDE GERMAN.md  # diese Anleitung
├── Zünd Rough and Finish (height model).gh                  # Schruppen, Schlichten, Ausschneiden (wie Example 9)
├── Schalungen Skript.gh                                     # Schalungsskript, reines Grasshopper
└── ZündHGPL PLT MSA.3dm                                     # Rhino-Datei der alten CNC - Program-Definition

99 - ARCHIVE/
└── Zünd HPGL PLT MSA (CNC - Program, old).gh                # die alte Zickzack-Definition in einem Durchgang (CNC - Program)
```

## Fehlersuche

| Problem | Lösung |
|---------|----------|
| Werkzeugweg geht über den Arbeitsbereich hinaus | Geometrie skalieren oder innerhalb von 1800×2500mm neu platzieren |
| Fehler bei der Z-Höhe | Prüfen, ob die Z-Werte der Geometrie innerhalb der 50mm-Grenze liegen |
| Werkzeug nicht gefunden | Magazin des ARC und Werkzeugbestand prüfen |
| Oberfläche schlecht | Stepover kleiner, Vorschub kleiner, Drehzahl höher |
| Starkes Rattern | Drehzahl kleiner, Vorschub höher, Schärfe des Fräsers prüfen |
| Vakuum zu schwach | Schneidmatte reinigen, prüfen, ob das Material flach liegt, Vakuum stärker stellen |

## Sicherheit

- Trag immer eine Schutzbrille, wenn du an der CNC-Maschine arbeitest
- Schalte die Absaugung ein, bevor du mit dem Fräsen anfängst
- Greif nie in den Arbeitsbereich, solange die Maschine läuft
- Prüf, dass du den Not-Aus erreichst
- Prüf den Zustand des Fräsers vor jedem Auftrag
- Halte das Material sicher mit dem Vakuum fest
- Überschreite nie die größte Materialdicke (50mm)

## Weitere Infos

- **LARGERslicer-Plug-in**: Die CNC-Komponenten stehen im [Haupt-README](../../README.md)
- **Website (Deutsch)**: [Fräsen mit der Zünd](https://parametricsolutions.de/larger-slicer/zuend/)
- **Zünd Cut Center**: Für normale Arbeiten siehe die offizielle Dokumentation der Zünd-Software

---

**Standort der Maschine**: FH Münster  
**Software**: Zünd Cut Center V3.5.6+ / MIND Software V6.1+  
**Zuletzt aktualisiert**: November 2026
