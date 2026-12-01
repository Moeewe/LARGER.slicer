# Fishnet: gedruckte Netze aus einer Hülle

[English](FISHNET.md) · **Deutsch**

`Fishnet` macht aus einer äußeren Hülle eine einzige durchgehende Spirale, zum Beispiel aus einer Vase, einem Lampenschirm oder einem Ring. Ihre Runden schwingen auf und ab und berühren die Runde darunter nur an den Knoten. Zwischen den Knoten hängt der Faden frei, so wird die Wall ein offenes Netz. Mit `Direction` 1 schwingen die Runden stattdessen seitlich: Es entsteht eine geschlossene, gewebte Wall.

```
Shell + Print Settings → Fishnet → Start and End (Brim) → Machine G-code / Send to Printer
                                   Machine → Fan Schedule ↗
```

**Beispiele:**
- `EXAMPLE FILES/LARGERslicer - Fishnet Test`, `Fishnet Variants`, `Woven Wall Test` und `Fishnet Lamp`, jeweils `(Bambu X1C, 0.8 mm, PETG).gh`
- `00 - WEBER - GINGER …/LARGERslicer - Fishnet Lamp (Ginger One Marlin, non-planar).gh`

## So wird die Bahn gebaut

- **Eine Spirale:** Jede Runde ist eine Sinuswelle mit einer halben Welle mehr als die Runde darunter. So liegt ein Tal der Runde *k* auf einem Berg der Runde *k − 1*. Diese Stelle ist ein **Knoten**.
- **Knotenhöhe:** Am Knoten fährt die Düse eine Bahnhöhe (`Knot Height`, 0 = die Layerhöhe) über dem Berg darunter. Die Runden liegen `Knotenhöhe + 2 × Amplitude` auseinander. Die offene Masche zwischen zwei Knoten ist etwa `4 × Amplitude` hoch und eine halbe Welle breit.
- **Fuß und Rand:** `Base Height` ist ein geschlossener Fuß aus normaler, flacher Bahn. Über `Fade` wächst die Amplitude von 0 an, dann läuft sie wieder in einen geschlossenen Rand von `Top Height` aus.
- **Kein Absatz an der Seam:** Die Amplitude folgt der Zahl der Runden, nicht der Höhe. Die erste steigende Runde beginnt bei 40 % einer Bahn.
- **Bahnhöhen:** Sie kommen aus der Runde darunter. Der Bead-Room-Schnitt kürzt eine Runde nicht gegen die Runde, die sie absichtlich kreuzt.
- **Drift** schiebt die Knoten pro Runde weiter: schräge Reihen. **Curl** lässt die Runde zusätzlich vor und zurück laufen: 0,8–1 ergibt Haken wie gestrickte Maschen, über 1 kleine Schlaufen.

## Material und Tempo: die Logik

| Was | Eingang | Logik |
|---|---|---|
| Freier Faden | `Strand Flow` | Ein frei hängender Faden braucht einen runden, vollen Querschnitt. 0 = automatisch: π·w²/4 über der flachen Bahn, also 1,8 bei 0,82 × 0,4 mm. Die X1C-Tests nehmen 2,2 (0,65 mm², ein Faden von etwa 0,9 mm). Das Mehr an Material steigt mit dem Quadrat der Öffnung, so bleiben Fuß und Rand normal. |
| Knoten | `Knot Flow` | Mehr Material, wo die Runde auf der Runde darunter liegt. 1,3–1,6 verschweißt den Knoten als kleinen Klecks. |
| Netz-Tempo | `Net Speed` | Setzt Max Volume Rate = Fadenquerschnitt × Netz-Tempo. Jede Bewegung mit mehr Material wird durch diese Grenze langsamer. |
| Gleichmäßige Förderung | (automatisch) | Durch diese Grenze fördert der Extruder überall gleich viel mm³/s. Wo der Querschnitt wächst (das Netz öffnet sich, die Knoten), wird die Düse langsamer. Fishnet senkt Min Speed auf 1,5 mm/s, damit die Knoten auch langsamer als 5 mm/s laufen dürfen. |
| Knoten-Tempo | `Knot Speed` | Ein zusätzlicher Faktor an den Knoten (0,5 = halbes Tempo, Zeit zum Verschweißen). Die freien Spannen behalten `Net Speed`. Ein Tempo pro Punkt in der Bahn, nach der Mengengrenze angewendet. |

Gemessen an den X1C-Varianten (0,8-mm-Düse, PETG):
- **Netz:** 0,65 mm² bei 3 mm/s.
- **Knoten mit `Knot Flow` 1,6:** 2 mm/s.
- **Fördermenge:** im ganzen Netz 1,9 mm³/s.

## Ein erster Layer, der hält (Lektion vom 01.12.2026)

Die ersten X1C-Ringe haben sich gelöst. Nach Gewicht sortiert:

1. **Short Start:** Er sucht Z mit kalter, ungeputzter Düse. Ein Rest Filament an der Spitze hebt Z um seine Dicke an, und ein erster Layer von 0,2 mm berührt die Platte dann kaum.
   - Nimm den vollen Start: Düse wischen, Z mit sauberer Düse, Bettprofil unter dem ersten Layer.
   - `Machine` warnt, wenn Short Start an ist.
2. **Ein Ring aus einer Bahn** steht auf 0,82 mm.
   - Nimm einen Brim auf beiden Seiten (`Start and End`: Brim 3, Brim Loops 5). Das ist etwa die zehnfache Fläche.
   - `Machine G-code` warnt, wenn ein hohes Teil auf einem Streifen schmaler als 2,5 Linienbreiten steht.
3. **Der Lüfter ab Layer 2:** Er kühlt den Fuß, der schrumpft und hebt sich am Rand.
   - Nimm `Fan Schedule`: 3 Layer aus, dann steigend auf voll bis zu dem Layer, an dem das Netz beginnt.
4. **Zu schnell:** Erster Layer 15 mm/s, dazu Bambus Beschleunigung von 10 000 mm/s² auf feinen Wellen.
   - Neu: erster Layer 6 mm/s, Fuß 8 mm/s, Netz 3–4 mm/s.
   - Neu: `Machine` → `Acceleration` 1000 (M204 nach dem Startcode).

**Platte:** strukturierte PEI-Platte, mit Spülmittel gewaschen. PETG auf glatter PEI-Platte nur mit Klebestift, sonst reißt es Stücke heraus.

## Startwerte

| | X1C, 0,8 mm, PETG | Ginger One, 4-mm-Pellets |
|---|---|---|
| Linienbreite × Layer | 0,82 × 0,4 mm | 4 × 2 mm |
| Erster Layer | 0,2 mm bei 6 mm/s | mindestens 1,8 mm, besser 2 mm |
| Amplitude / Welle | 0,6–0,8 mm / 8–10 mm | 3 mm / 30 mm |
| Strand Flow | 2,2 | automatisch |
| Net Speed | 3–4 mm/s | so langsam, dass der Faden fest wird |
| Lüfter | 3 Layer aus, 90 % ab dem Netz | 100 % ab Layer 2 |
| Start and End | Brim 3, 5 Loops, kein Skirt | Brim 4 |

## Wenn es schiefgeht

| Du siehst | Wahrscheinliche Ursache | Ändern |
|---|---|---|
| Der Ring löst sich von der Platte | Z mit schmutziger Düse gesucht, schmaler Fuß, Lüfter zu früh | voller Start, Brim auf beiden Seiten, `Fan Schedule` |
| Fäden hängen zwischen den Knoten durch | zu heiß, wird zu langsam fest, Lüfter zu schwach | Lüfter 90–100 % ab dem Netz, `Nozzle Temperature` senken (PETG 240), kleinere Welle |
| Fäden dünn oder gerissen | zu wenig Material | `Strand Flow` erhöhen (2,2 → 2,5) oder `Net Speed` senken |
| Knoten halten nicht | die Runde berührt die Runde darunter kaum | `Knot Flow` 1,3–1,6, `Knot Speed` 0,5–0,65 |
| Kleckse an den Knoten | zu viel an den Knoten | `Knot Flow` senken |
| Bewegungen wirken zu groß | Amplitude zu groß für die Bahn | Amplitude höchstens Linienbreite; Welle mindestens 10 × Amplitude |
| Absatz an der Seam | alte Version | neu rechnen: die Amplitude folgt der Zahl der Runden |
| Der Drucker sagt, das AMS unterstütze das Filament nicht | Material der Datei passt nicht zum Slot | `Machine` → `Material` auf das stellen, was im Slot liegt |

**Path Check** nennt die freien Fäden NOT SUPPORTED. Das ist das Netz, also gewollt.

**Info** von `Fishnet` zeigt:
- Runden, Knoten und Maschengröße
- den steilsten Anstieg
- das Material pro mm
- die Geschwindigkeiten
- den Rat zum Lüfter
