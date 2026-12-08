# Zwei Arten, ein Teil für den Druck zu modellieren

[English](MODELLING.md) · **Deutsch**

## 1. Außenkantenmodell (Volumenmodell)

Die Fläche ist die Außenhaut des fertigen Teils. Du schließt sie oben und unten mit `_Cap`, dann ist sie ein geschlossenes Solid. Ein Slicer (Cura, Orca, LARGER) legt die Wände selbst nach innen: Du gibst nur an, wie viele Wände und welche Linienbreite. Der Toolpath liegt also nicht auf deiner Fläche, sondern um eine halbe Linienbreite nach innen versetzt.
Am Abstand der Flächen kann man ungefähr die Wandstärke ablesen.
In LARGER: `Slice` → `Walls` → `Continuous Path`.

## 2. Mittelflächenmodell

Die Fläche ist die Mitte der gedruckten Bahn. Links und rechts der Fläche liegt jeweils eine halbe Linienbreite Material. Die Fläche bleibt offen, also kein `_Cap` und kein Solid. Aus ihr wird der Pfad direkt abgeleitet: Fläche schneiden, und die Schnittkurve ist der Toolpath.
Die Flächen liegen so eng, wie die Bahnen später nebeneinander liegen.
Das Modell ist besser für die direkte Umwandlung in G-Code oder Roboterpfade und für statische Berechnungen, weil das Material symmetrisch zur Fläche sitzt.
In LARGER: `Slice` → **`Model Check`** (Modellprüfung) → `Walls` (eine Wall, mittig) → `Continuous Path`.

## Fragen aus dem Kurs

- **Zwei Wände?** Beim Mittelflächenmodell ja: Du machst einen Offset der Fläche um 0,8 bis 0,9 Linienbreiten (Mitte zu Mitte), immer in der Normale der Fläche genau an der Stelle, und verbindest die Enden, damit es eine Linie bleibt. Bei 0,8 bis 0,9 verschmelzen die beiden Bahnen noch minimal; ab zwei Linienbreiten bleiben sie getrennt.
- **Reihenfolge?** Die steckt nicht in der Geometrie, die legt der Slicer bzw. die Pfaderzeugung fest (z. B. pro Layer erst innen, dann außen, oder als durchgehende Spirale). Im Modell legst du nur fest, wo Material hin soll, nicht wann. Mit der `Seam` steuerst du, wo die Spirale oder der Versatz startet.
- **Geschlossen?** Das Außenkantenmodell muss ein geschlossenes Solid sein. Das Mittelflächenmodell bleibt oben und unten offen (muss aber nicht). Um zu prüfen, ob das Modell gut ist, kannst du trotzdem `_Cap` machen: Kommt eine geschlossene Geometrie heraus, ist es bereit für den Druck. Gern mit einer Linienbreite von 5, 6 oder 7 mm und 2 mm Layerhöhe konstruieren.

**Was du nehmen sollst:** Für den Roboter das Mittelflächenmodell. Dann siehst du in Rhino genau, wo die Düse langfährt, und kannst auch non-planar arbeiten. Das Außenkantenmodell lohnt sich nur, wenn das Teil in einen normalen Slicer gehen soll und dir die Wände egal sind.

## Continuous Toolpath Model mit Selfsupport

Für den Roboter (Weber DXR, Pellets) soll die Mittelfläche ein **Continuous Toolpath Model** sein: Der Pfad schlängelt sich als eine nie endende Linie durch das Modell, die stetig steigt, mit einer halben Linienbreite (2,5 mm bei 5 mm Linienbreite) Platz links und rechts zur nächsten Fläche. Innenwände sind Faltungen dieser einen Linie (hinein und wieder heraus, oder ein Dreieck in einer Ecke), nie T-Stöße, Kreuzungen oder Löcher.

`Model Check` liest die Layer von `Slice` und sagt mit den Stellen (X Y Z), was zu ändern ist:

| Befund | Was er heißt | Was tun |
|---|---|---|
| Flächen kreuzen sich (X) | zwei Flächen kreuzen sich: Die Bahn kreuzt sich in jedem Layer selbst | eine eine Linienbreite vor der anderen enden lassen, oder beide als eine Linie, die dort umkehrt |
| eine Fläche endet auf einer anderen (T) | ein offenes Ende liegt näher als 0,4 Linienbreiten an einer anderen Fläche | mindestens eine halbe Linienbreite vor der anderen enden lassen, oder als eine Linie in die andere übergehen lassen |
| Flächen zu nah | näher als 0,8 Linienbreiten, Mitte zu Mitte: Die Bahnen liegen aufeinander | 0,8 bis 0,9 Linienbreiten Abstand für zwei Bahnen, die verschmelzen, mindestens 2 Linienbreiten für getrennte (Offset in der Normale), oder eine Fläche |
| mehr als ein Stück im Layer | die Düse fährt ohne zu drucken und setzt neu an | die Flächen zu einem Pfad verbinden |
| kleines Loch | die Bahn hört am Loch in jedem Layer auf und fängt neu an | im Modell schließen, oder `Close Holes`: Die Kurven überbrücken es mit einer Delle von 0,4 Linienbreiten, um danach dort zu bohren |

Die roten Punkte im Viewport zeigen die Stellen; die Ausgänge `Crossings`, `T-Joints`, `Too Close`, `Pieces` und `Holes` geben sie als Punkte aus. Dieselben Regeln laufen in der LARGER-App (ihre `MODELL:`-Hinweise).
