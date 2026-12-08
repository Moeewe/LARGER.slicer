# Fragen beim ersten Slicen

Fragen, die Studierende stellen, wenn sie zum ersten Mal ihr eigenes Teil slicen, mit den Antworten.
Gesammelt aus echten Fragen (die erste: ein Fassadenmodul, als eine Fläche gezeichnet, mit dem Roboter
gedruckt, Dezember 2026). [English](FAQ.md) · **Deutsch**

Vor der Frage: **die Version angeben.** Sie steht unter dem Titel des Quick Start und am Ende jedes
Path-Check-Reports („LARGER.slicer 2.0.18 …“). Viele Antworten hängen davon ab.

---

## Was bedeuten die Farben und Zeichen im Rhino-Viewport?

| Du siehst | Das ist |
|---|---|
| Bahnen von Terrakotta (unten) bis Nachtblau (oben) | der Druckpfad, eine Bahn pro gedruckter Linie. In einer Drahtmodell-Ansicht dieselben Farben als Linien. |
| Eine orange Bahn | die Seam, wo ein Layer in den nächsten übergeht |
| Dünne orange Linien | Bewegungen ohne Material: Travel und die Abfahrt vom Teil am Ende (Exit Length, Exit Lift an Start and End) |
| Ein kleines Kreuz | hier beginnt der Pfad |
| Rote Punkte mit **in der Luft** | Path Check: Diese Bahnen liegen mehr als eine halbe Linienbreite neben dem Layer darunter, hängen also über |
| Rote Punkte mit **Kreuzung** | Path Check: Der Pfad kreuzt sich, legt eine Bahn in eine schon gedruckte, oder ein Travel geht durch den Druck |
| Rote Geometrie ohne Beschriftung | etwas, das Grasshopper selbst zeichnet (Punkte, Kurven eines Ausgangs); grün, wenn ihre Komponente ausgewählt ist |

Bis Version 2.0.18 waren die Pfade dünne Linien: Walls blau, Travel grau, Infill orange, und Path Check
zeichnete seine Punkte als einfache rote Kreuze ohne Beschriftung.

Dieselbe Legende steht in jeder „So geht es“-Notiz des Quick Start.

## Warum beginnt mein Pfad über der Unterkante und endet vor (oder über) der Oberkante?

- **Unten:** Der Pfad ist dort, wo die Düse fährt, und die Düse fährt auf der Oberkante jedes Layers. Der
  erste Pfad liegt eine erste Layerhöhe über der Unterkante des Teils, nie auf dem Druckbett.
- **Oben:** Es werden nur ganze Layer gedruckt. Ein Teil von 59,3 mm bekommt bei 2 mm Layern 30 Layer; der
  letzte Pfad liegt dann 0,7 mm *über* der Oberkante (es blieb mehr als ein halber Layer übrig). Ein Teil
  von 58,6 mm bekommt 29; der letzte Pfad liegt 0,6 mm unter der Oberkante.
- **Schräge Wände:** Jeder Layer wird in seiner Mitte geschnitten und die Kontur auf seine Oberkante
  gehoben, wo die Düse fährt. An einer geneigten Wand liegt der Pfad dadurch etwas neben der Fläche.

Slice sagt das in einem Hinweis („Höhen: 30 Layer; der erste Pfad liegt 2 mm über …“).

## Mein Teil ist eine einzelne Fläche, kein Volumen. Geht das?

Für den großen Drucker: ja. Slice nimmt Flächen, Breps, SubDs und Meshes, offen oder geschlossen. Eine
Fläche ergibt offene Konturen, und Walls legt eine Bahn **mittig** darauf; Position (Inside / Outside)
gilt nur für geschlossene Konturen. Walls sagt das in einem Hinweis. Weitere Walls kommen nur an
geschlossene Konturen.

## Warum springt die Bahn unten und oben an meinem Flächen-Modul nach innen?

Bis Version 2.0.18: Wo ein Layer die Fläche ganz umläuft (ein Ring ohne Öffnung und ohne Loch), ist die
Kontur geschlossen, und Walls mit Position *Innerhalb der Geometrie* legte die Bahn eine halbe
Linienbreite nach innen. Wo das Fenster oder die Bolzenlöcher den Ring aufbrechen, ist die Kontur offen,
und die Bahn lag mittig. Die Wand sprang also eine halbe Linienbreite hinein und wieder heraus, und
Path Check markierte die ersten Layer nach jedem Sprung als „in der Luft“. Ab 2.0.19 liegt ein Teil aus
einer Fläche überall mittig (Walls zeigt „centred (surface)“). In älteren Versionen bei Position
*Mittig auf der Geometrie* wählen. Soll die Außenseite genau auf der Fläche liegen: dem Teil eine Dicke
geben (geschlossener Körper) oder *Außerhalb der Geometrie* wählen.

Für Bambu Studio, OrcaSlicer, Cura oder PrusaSlicer: nein. Sie slicen nur geschlossene Körper, eine
Fläche ergibt „fehlende Layer“ oder leere Layer. Dafür gibt es **Körper für Slicer** (Solid for Slicer,
Slicer-Tab, Output): Die Komponente verdickt die Fläche (mittig oder zu einer Seite), prüft, ob der Körper
geschlossen ist, und speichert eine STL. Dort normal drucken, nicht im Vasenmodus: Der braucht pro Layer
eine geschlossene Kontur um das ganze Teil. Ist die Unterkante geneigt oder gekrümmt, steht der Körper nur
auf einer Linie und der Slicer meldet einen leeren ersten Layer: etwa 1 mm über der Unterkante flach
abschneiden (Werkzeug Schneiden) oder das Teil auf die Seite legen. Körper für Slicer sagt das in Info.

Genau den Pfad des großen Druckers verkleinert drucken? **Testdruck Filamentdrucker** (Desktop Test
Print) schreibt G-Code für Bambu Lab, Prusa, Creality, Elegoo und andere Drucker direkt.

## Ich habe die Führungskurve aus Beispiel 3 entfernt. Warum folgt die Düse dem Teil nicht mehr?

Ohne Führung schneidet Slice flache Layer (oder um Angle gekippte). Es sagt das: „flach“ unter der
Komponente und „flat (no guide)“ in Info. Guide Mode 0 und 1 und Tool Axis wirken nur mit einer Führung.

Damit die Layer dem Teil folgen:

| Teil | Wählen | Werkzeug |
|---|---|---|
| wächst entlang einer gebogenen Achse | eine **Führungskurve** entlang seiner Mittellinie (Beispiel 3) oder Guide Mode 5 ohne Führung: Slice findet die Achse | kippt mit den Layern (Roboter) |
| Ober- oder Unterkante ist gewölbt | eine **Führungsfläche** (Beispiel 2) oder Guide Mode 4: die Oberseite des Teils ist die Führung | kippt mit Tool Axis 0 (Roboter), senkrecht mit 1 |
| neigt sich in eine Richtung | **Angle** an Slice (Beispiel 5) | rechtwinklig zu den Layern (Roboter) |
| Überhänge, jeder Drucker | Guide Mode 2 **Follow the part** | bleibt senkrecht |

Eine Führungskurve darf **jede Kurve im Raum** sein, in jede Richtung gebogen. „Doppelt gekrümmt“ ist eine
Eigenschaft von Flächen, nicht von Kurven. Die Mittellinie des Teils vom Fuß bis oben zeichnen.

Mit dem Einfachsten anfangen, das funktioniert: erst flache Layer, und nur wenn Path Check Bahnen in der
Luft findet, die nächste Zeile. Mit dem Roboter den Report von Robot Program lesen (Reichweite, Achsen,
Kollisionen) und die Simulation abspielen, bevor die DXR gespeichert wird.

## Path Check sagt „CHECK THE SUPPORT“. Was jetzt?

Der Pfad ist die Mitte der Bahn. Eine Bahn hält, wenn sie auf der Bahn darunter liegt, also darf ein
Pfadpunkt höchstens eine halbe Linienbreite neben dem Layer darunter sitzen. Der Report sagt, wie weit
sich die Wand neigt, welchen Winkel Linienbreite und Layerhöhe tragen, welche Layerhöhe es tragen würde,
und was hilft, das Einfachste zuerst: eine kleinere Layerhöhe oder eine größere Linienbreite, dann
gekippte Layer, dann Layer, die dem Teil folgen.

## Welche Datei geht an welche Maschine?

| Maschine | Komponente | Datei |
|---|---|---|
| Ginger One (Marlin, Klipper) | Machine G-code | `GIN_....gcode` |
| Roboter mit Weber DXR | Robot Program, DXR Generator, dann DXR File Health Check | `DXR_....dxr` (kurzer ASCII-Name, höchstens 45 Zeichen) |
| Desktop-Drucker, verkleinert | Testdruck Filamentdrucker (Desktop Test Print) | `TEST_....gcode` |
| Desktop-Slicer (Bambu Studio, OrcaSlicer …) | Körper für Slicer (Solid for Slicer) | `SOLID_....stl` |
