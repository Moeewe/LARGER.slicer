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

## 3. Hohlräume und Schalen, ohne Mittelflächen

Bei doppelt gekrümmten Teilen ist es kaum möglich, Mittelflächen oder Wand-Offsets sauber zu modellieren: Offsets falten sich, schneiden sich selbst oder klappen an engen Radien um. Das musst du nicht. **Modelliere nur die Außenform**, als geschlossenen Körper (Außenkantenmodell). Wände, Hohlräume und Dächer entstehen im Slicer, Layer für Layer in 2D, und ein 2D-Offset eines Schnitts ist immer sauber, egal wie stark die Form gekrümmt ist.

In LARGER: `Slice` → **`Cavities`** → `Walls` → `Continuous Path`.

- **Eigene Hohlräume:** beliebige grobe, geschlossene Körper ins Teil legen (Kugel, Blob, SubD, Box) und an `Cavities` anschließen. Sie dürfen aus dem Teil ragen: Sie werden auf die **Mindestwand** zurückgeschnitten, seitlich, oben und unten.
- **Hohlräume zeichnen lassen:** `Cavity Rooms` legt ein Raster von Räumen ins Teil (oder Räume entlang Kurven, an Punkten, Kanäle entlang Kurven). Die Räume stehen so, dass zwischen zwei Räumen genau eine Rippe aus zwei verschmolzenen Linien bleibt. Form *Raute* oder *Tropfen* trägt ihr Dach selbst.
- **Nur eine Schale:** an `Cavities` **Max Wall** setzen (z. B. 20 mm) und keinen Körper anschließen. Alles, was dicker ist, wird innen hohl: eine gleichmäßige Schale aus jeder Form. Mit Räumen zusammen sorgt Max Wall dafür, dass nirgends dickes Material bleibt; dann reichen 3 Wände in `Walls` und kein Infill.
- **Selbsttragend:** Eine Decke, die schneller schließt als der Überhang erlaubt (45°, höchstens eine halbe Linienbreite pro Layer), wird zu einem Spitzdach hochgezogen. Wo die Mindestwand das nicht zulässt, wird der Hohlraum von unten aufgefüllt. Kein Layer wird in die Luft gedruckt.
- **Fuß und Deckel:** Die Mindestwand gilt auch nach unten und oben; diese Layer sind voll. Sie mit `Bottom Fill` füllen (Bottom Layers und Top Layers = Mindestwand / Layerhöhe, bei 9,25 mm und 2 mm also 5).
- Den Ausgang `Cavities` von `Cavities` ansehen: Dort sieht man die Hohlräume, wie sie geschnitten werden, mit ihren Dächern.

Beispiel: **Quick Start → Example 12** setzt die ganze Kette mit einem gekrümmten Hocker auf die Arbeitsfläche.

## Von einzelnen Flächen zu einem Modell: `Continuous Model`

Haut und Innenwände (Stege) als einzelne Mittelflächen zeichnen, jeden Steg bis an die Haut (oder durch sie hindurch) oder bis an einen anderen Steg. `Continuous Model` macht jeden Steg zu einer Falte der Haut: zwei Flächen 0,8 bis 0,9 Linienbreiten auseinander (`Fold`), die ins Teil hineinlaufen und am freien Ende umkehren. Die Linie läuft dann in jedem Layer die Haut entlang, in jeden Steg hinein, um sein Ende herum und zurück. Stege auf Stegen werden verzweigte Falten; sich kreuzende Stege werden in zwei Falten geteilt; ein Steg von Haut zu Haut oder ein Ring aus Stegen (eine Zelle) würde das Teil zerteilen, darum wird ein Ende um `End Gap` zurückgenommen. Info sagt, ob jeder Layer eine Linie ist; `Section` zeigt einen. Danach `Slice` → `Model Check` → `Walls` (eine Wall, mittig) → `Continuous Path`.

Für eine zweite Haut neben einer Fläche oder eine Wandseite in festem Abstand: `Offset Along Normals` versetzt die Fläche rechtwinklig zu sich selbst, entlang ihrer Normalen.

## Vom Druckpfad zurück zu Mittelflächen: `Mid Surfaces`

Der umgekehrte Weg: `Mid Surfaces` nimmt den fertigen Druckpfad (`Continuous Path`) und gibt die Mittelflächen seiner Walls und Infill-Stege als glatte NURBS zurück, eine pro Wandstück zwischen Ecken und Stegansätzen und eine pro Steg, u entlang der Bahn, v über die Layer. Zu jeder gibt es die Dicke aus der Linienbreite (`Thickness From`: die Linienbreite, das gleiche Volumen mit runden Seiten oder die schmalste Stelle, wo zwei Layer aufeinandertreffen). `Joints` sind die gemeinsamen Kanten, `Touch A`/`Touch B` die Stellen, an denen zwei Walls aneinanderliegen. Für eine statische Berechnung des gedruckten Teils (FE oder Schalenanalyse: Flächen + Dicke), eine Schnittzeichnung oder ein leichtes Modell. `Print Plane` und `Use Plane` bringen das Teil vom Druckbett in die Lage, in der es benutzt wird. Dichter Infill und Linien, die von Layer zu Layer kommen und gehen, bleiben weg; Info sagt, wie viel vom Pfad im Modell ist.
