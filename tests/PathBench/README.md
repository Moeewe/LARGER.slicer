# PathBench – Bahnprüfung der Slicer-Kette

Rechnet die Kette von Easy Slicer (Slice → Walls → Boden/Deckel → Füllung → Continuous Path → Round Corners → Start and End → Check) für 13 Testformen × 3 Raupenbreiten (3/5/8 mm) × 37 Einstellungen (1 443 Fälle) und misst jede Bahn **unabhängig vom eigenen Path Check des Plug-ins**:

| Spalte | Bedeutung |
|---|---|
| `travel_in` | Bewegungen ohne Extrusion > 1 mm zwischen erstem und letztem Druckpunkt (Skirt und Ausfahrt zählen nicht) |
| `cross` | gedruckte Linien einer Lage, die sich kreuzen (gleiche Höhe ± halbe Lagenhöhe) |
| `close_mm` | Länge, auf der eine Linie näher als 0,9 × Raupenabstand an einer anderen liegt (halb aufeinander) |
| `double_mm` | Länge, auf der sie näher als eine halbe Raupenbreite liegt (doppelt) |
| `adapted_mm` / `adapted_x` | dieselben Stellen, wo das Plug-in die Menge oder Höhe bewusst verringert hat (Rampe, Schließlauf, Bead room) – getrennt gezählt |
| `unsup` | Punkte, die mehr als eine halbe Raupenbreite neben der Lage darunter liegen |
| `broken` | NaN, negative Menge, Menge ohne Höhe/Breite, Nulllängen |

Jeder Fall schreibt außerdem G-code (Ginger One), den `gcode_audit.py` (eigenes Prüfwerkzeug, nicht in diesem Repo; Pfad in der Umgebungsvariable `GCODE_AUDIT`) als zweites, unabhängiges Werkzeug prüft (Kreuzungen, doppelt, zu nah, Löcher in Volllagen).

## Ausführen

```bash
dotnet build LARGERslicer/LARGERslicer.csproj -c Release -f net7.0
dotnet build tests/PathBench -c Release
```

Dann `run.csx` in `run_csharp` eines eigenen Rhino-8-Testplatzes einfügen (Ausgabeordner, Filter, Startfall, Sekunden oben anpassen; ein Aufruf schafft rund 700 Fälle in 4 Minuten, danach mit `START = next` weiter).

G-code prüfen (6 parallel):

```bash
python3 tests/PathBench/tools/audit.py /tmp/pathbench/<lauf>        # G-code-Prüfung, 6 parallel
python3 tests/PathBench/tools/reg.py <lauf A>/results.tsv <lauf B>/results.tsv   # Vergleich zweier Läufe
python3 tests/PathBench/tools/gsanity.py <lauf>       # F0, NaN, negative E, Z rückwärts, außerhalb des Betts
```

Hinweise zum Testaufbau:
- Die Bibliothek wird in einen eigenen, entladbaren AssemblyLoadContext geladen (eigene Kopie von LARGERslicer.gha und Clipper2Lib). In derselben Rhino-Sitzung **erst Grasshopper-Dateien rechnen, dann die Bank laden** – sonst bindet das von Grasshopper geladene Plug-in die entladbare Clipper2Lib und meldet „Operation is not supported“.
- Beispieldateien (`.gh`) werden ohne Canvas gerechnet: `GH_Archive` lesen, bei allen LARGER-Komponenten `Background` aus, `NewSolution`, dann jede Ausgabe vom Typ Toolpath mit `MeasureForeign` messen.

## Lücken in Volllagen (Gaps.cs)

`Gaps.Run(outDir, filter, start, seconds)` rechnet 13 Formen × 3 Raupenbreiten × 3 Muster (Auto, Zickzack, Kontur) × 1/2 Wände mit zwei Bodenlagen und misst für die ersten beiden Lagen, welche Fläche des Bauteilquerschnitts keine Raupe bedeckt (jede gedruckte Bewegung mit ihrer eigenen Breite, runde Enden). Jede Lücke bekommt ihre breiteste Stelle; Lücken ab einer Viertel-Raupenbreite zählen (`gap_mm2`), schmalere sind Zwickel (`sliver_mm2`). Für Bilder schreibt es je Fall eine Textdatei (T = Umriss, L = Bahn mit Breite, G = Lücke).

`Gaps.Notes(shape, bead, layer, pattern, walls)` gibt die Meldungen eines Falls aus und zählt Bodenpunkte, die der Bead-room-Schritt am Ende ohne Material lässt.

`B.GapFill = false` schaltet das Schließen der Lücken für Vergleiche ab (dieselbe Bank mit und ohne, dann `tools/reg.py`).
