# Glossar / Glossary – LARGER.slicer

Rule `T-03`. One term per thing. The German texts on the canvas (`de.tsv`) use these words; the German
README uses the same ones. English is the source in the code; German comes from `de.tsv` (see `Lang.cs`).

## Terms

English slicer words that German makers use in English stay English (Moritz, 2026-11-30: „sonst versteht die keiner“).
Gender in German sentences: der Layer, die Wall / die Walls, die Seam, der Toolpath, das Infill, der Support,
der Skirt, der Brim, der Travel (die Travel-Bewegung), der Retract, der Slicer; „slicen“ as verb.

| English | Deutsch | Not / Hinweis |
|---|---|---|
| layer | Layer (der Layer, die Layer) | never „Lage“, „Schicht“ |
| layer height | Layerhöhe | |
| first layer | erster Layer | |
| top layers / bottom layers | Top-Layer / Bottom-Layer | |
| sacrificial layers | Opfer-Layer | |
| layer time | Layerzeit | |
| layered (not spiral) | Layer für Layer | |
| wall (printed) | Wall (die Wall, die Walls) | never „Wand“ for the printed line |
| wall thickness (of the part to model) | Wall-Stärke | |
| seam | Seam (die Seam) | never „Naht“ |
| toolpath (the output / data type) | Toolpath | „path“ in prose may be „Bahn“ |
| bead | Bahn | never „Raupe“, never „Strang“ |
| bead width | Linienbreite | never „Raupenbreite“, „Bahnbreite“; Moritz: Linienbreite, Layerbreite, Bead Width |
| bead spacing | Linienabstand | |
| slice (verb) / slicer | slicen / Slicer | never „schneiden“ for slicing |
| infill | Infill | |
| rib (infill) | Steg | |
| support | Support | never „Stütze“, „Stützstruktur“ |
| skirt, brim, raft | Skirt, Brim, Raft | |
| travel (move) | Travel | never „Leerfahrt“ |
| retract / retraction | Retract | never „Rückzug“ |
| coasting, prime, wipe, Z-hop | Coasting, Prime, Wipe, Z-Hop | |
| spiral / vase mode | Spiral (Vase) | |
| non-planar, multi-axis | non-planar, Multi-Axis | |
| overhang | Überhang | |
| bottom (fill) | Boden | |
| nozzle | Düse | |
| print bed | Druckbett | |
| extruder, pellets | Extruder, Granulat | |
| feed, feed rate | Vorschub | F in G-code/DXR |
| speed | Geschwindigkeit | |
| canvas | Leinwand | |
| input / output | Eingang / Ausgang | |
| component | Komponente | |
| setting row | Zeile | the rows drawn under a component |
| wire | Draht | |
| check (noun) | Prüfung | |
| report | Bericht | |
| guide surface / curve | Führungsfläche / Führungskurve | |
| Rhino layer (of a .3dm file) | Rhino-Layer | |
| cutter (CNC) | Fräser | |
| tool path (CNC milling) | Werkzeugweg | |
| plate (CNC) | Platte | |
| roughing / finishing | Schruppen / Schlichten | |
| formwork | Schalung | |
| honeycomb, grid, wave, truss, meander | Waben, Gitter, Welle, Fachwerk, Mäander | |
| zigzag, contour | Zickzack, Kontur | |
| on / off | an / aus | |
| connected | verbunden | |

Stay as they are: G-code → G-Code, DXR, KRL, KUKA, UR, Klipper, Marlin, Galapagos, NURBS, Brep, Mesh, SubD, PTP, IGA, FE,
machine and material names (e.g. „Ginger One“, „Carbon-P PETG“), Zünd tool names (UCT, POT …), units, abbreviations of nicknames (`G`, `LH`).

## Component names

| English | Deutsch |
|---|---|
| Align Curves | Kurven ausrichten |
| Alternate Curves | Kurven abwechseln |
| Best Angle | Bester Winkel |
| Bottom Fill | Bodenfüllung |
| CAD Package Export | CAD-Paket-Export |
| CNC - Cutter | CNC - Fräser |
| CNC - Cutter Selector | CNC - Fräserauswahl |
| CNC - Own Cutter | CNC - Eigener Fräser |
| CNC - Plate | CNC - Platte |
| CNC - Program | CNC - Programm |
| CNC - Quick Start | CNC - Schnellstart |
| CNC - Relief | CNC - Relief |
| CNC - Rough and Finish | CNC - Schruppen und Schlichten |
| CNC - Tool Magazine | CNC - Werkzeugmagazin |
| Cell Geometry | Zellgeometrie |
| Compare Variants | Varianten vergleichen |
| Component Labels | Komponentennamen |
| Continuous Path | Durchgehende Bahn |
| Control Panel | Bedienfeld |
| Curve Bridge | Kurvenbrücke |
| Curve Continuous Infill | Kurve durchgehendes Infill |
| Curve Continuous Path | Kurve durchgehende Bahn |
| Curve Fill Cells | Kurve Zellenfüllung |
| Curve Fill Contour | Kurve Konturfüllung |
| Curve Fill Cross Lines | Kurve Kreuzlinienfüllung |
| Curve Fill Euler | Kurve Euler-Füllung |
| Curve Fill Zigzag | Kurve Zickzackfüllung |
| Curve Join and Order | Kurven verbinden und ordnen |
| Curve Pattern Split | Kurvenmuster teilen |
| Curve Uncross | Kurven entkreuzen |
| Curve Wall and Zigzag | Kurve Wall und Zickzack |
| Curves to Layers | Kurven zu Layern |
| Custom Preview Lineweights | Vorschau-Linienstärken |
| DXR E Remap | DXR E umrechnen |
| DXR File Health Check | DXR-Dateiprüfung |
| DXR Generator | DXR-Generator |
| DXR Variable Width | DXR variable Breite |
| DXR Width Preview | DXR-Breitenvorschau |
| Date Timestamp | Datum und Uhrzeit |
| Design Rules | Entwurfsregeln |
| Desktop Path | Schreibtischpfad |
| Desktop Test Print | Testdruck Filamentdrucker |
| Easy Slicer | Easy Slicer |
| Experiment Record | Versuchsprotokoll |
| External Axis | Externe Achse |
| Extrusion and Speed | Extrusion und Geschwindigkeit |
| Fan Schedule | Lüfterplan |
| Fast Deconstruct Point | Punkt schnell zerlegen |
| Feedrate Calculator | Vorschubrechner |
| Formwork - Bill of Materials | Schalung - Stückliste |
| Formwork - Board Layers | Schalung - Plattenlagen |
| Formwork - Dimensions | Schalung - Maße |
| Formwork - Export | Schalung - Export |
| Formwork - Fixtures | Schalung - Spannmittel |
| Formwork - Milling Depth | Schalung - Frästiefe |
| Formwork - Orient Part | Schalung - Teil ausrichten |
| Formwork - Raw Block | Schalung - Rohblock |
| Formwork - Split Joint | Schalung - Teilungsfuge |
| G-code Diff Check | G-Code-Vergleich |
| G-code to DXR | G-Code zu DXR |
| Ginger G-code | Ginger-G-Code |
| Import G-code | G-Code importieren |
| Infill | Infill |
| Infill Cells | Infill Zellen |
| Infill Chambers | Infill Kammern |
| Infill Ribs | Infill Stege |
| Infill Sketch | Infill Skizze |
| Infill Wave | Infill Welle |
| Join Open Contours | Offene Konturen verbinden |
| Joint Data | Fugendaten |
| Language | Sprache |
| Layers to Curves | Layer zu Kurven |
| Machine | Maschine |
| Machine G-code | Maschinen-G-Code |
| Machine Profile | Maschinenprofil |
| Machine Settings | Maschineneinstellungen |
| Machine Settings Extended | Maschineneinstellungen erweitert |
| Material | Material |
| Material Factor | Materialfaktor |
| Material Field | Materialfeld |
| Multi-Axis Check | Multi-Axis-Prüfung |
| Non-Planar Check | Non-planar-Prüfung |
| Overlap Tester Var Width | Überlappungstest variable Breite |
| Path Check | Bahnprüfung |
| Path Heat | Bahnwerte |
| Path Planner | Bahnplaner |
| Print Bed | Druckbett |
| Print Settings | Druckeinstellungen |
| Print Tuning | Druckabstimmung |
| Print to Shells | Druck zu Schalen |
| Printer Simulation | Druckersimulation |
| Quick Start | Schnellstart |
| RTree Closest Point | RTree nächster Punkt |
| RTree Sort | RTree sortieren |
| Reshape Code | Code umformen |
| Reshape Path | Bahn umformen |
| Result | Ergebnis |
| Result Field | Ergebnisfeld |
| Result View | Ergebnisansicht |
| Robot | Roboter |
| Robot Cell | Roboterzelle |
| Robot Program | Roboterprogramm |
| Robot Simulation | Robotersimulation |
| Robot Tool | Roboterwerkzeug |
| Round Corners | Ecken runden |
| Round and Lead | Runden und Anfahren |
| Save Text File | Textdatei speichern |
| Self Support Check | Self-Support-Prüfung |
| Self Supporting Envelope | Selbsttragende Hülle |
| Shape Field | Formfeld |
| Slice | Slice |
| Slice Options | Slice-Optionen |
| Start and End | Start und Ende |
| Stream Freeze | Daten einfrieren |
| Super Printpath Preview | Toolpath-Vorschau |
| Support Fins | Support Fins |
| Surface Pattern | Oberflächenmuster |
| Surface Thickness Heatmap | Wandstärken-Heatmap |
| Toolpath to Robot Lines | Toolpath zu Roboterzeilen |
| UR Cell | UR-Zelle |
| UR Program | UR-Programm |
| UR Simulation | UR-Simulation |
| Walls | Walls |
| Weave | Verweben |
| Weave Test | Webtest |
| Weave Variants | Webvarianten |
| Weave Zones | Webzonen |
| CNC - Cutter Library | CNC - Fräserbibliothek |
| CNC - Save Cutter | CNC - Fräser speichern |
| Quick Start - All Examples | Schnellstart - Alle Beispiele |
| Example 1 - Flat Layers to the Machine | Beispiel 1 - Flache Layer zur Maschine |
| Example 2 - Non-Planar Layers | Beispiel 2 - Non-planare Layer |
| Example 3 - Multi-Axis Layers | Beispiel 3 - Multi-Axis-Layer |
| Example 4 - Opening and Wave Infill | Beispiel 4 - Öffnung und Wellen-Infill |
| Example 5 - Angled Layers | Beispiel 5 - Schräge Layer |
| Example 6 - Easy Slicer | Beispiel 6 - Easy Slicer |
| Example 7 - Head, Non-Planar (Ginger One) | Beispiel 7 - Kopf, non-planar (Ginger One) |
| Example 8 - Vase with Surface Pattern | Beispiel 8 - Vase mit Oberflächenmuster |
| Example 9 - Milling on the Zünd | Beispiel 9 - Fräsen auf dem Zünd |
