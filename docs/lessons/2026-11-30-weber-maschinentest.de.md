# Maschinentest Weber DXR25, 30.11.2026 – was wir gelernt haben

[English](2026-11-30-weber-machine-test.md) · **Deutsch**

Erster Tag mit LARGER.slicer-Dateien an der Weber DXR25 (KUKA KR120, Extruder AE20) der FH Münster.
Material PETG (Rezept „PETG Ø3mm“), Düse **D3mm_lang** (Bohrung 3 mm, wirksamer Außendurchmesser 4 mm),
Bett 80 °C, Zonen 230 °C, Bauteilkühlung 100 %. Gedruckt: Probelauf, drei Faktortests, der Kopf.

Jeder Punkt hat dieselbe Form: **Was passiert ist → warum → was jetzt im Plug-in anders ist → was ihr selbst beachten müsst.**

---

## 1. Die Steuerung hat die Datei nicht geladen

**Was:** Beim Laden kam „Länge des Strings überschritten (50 Zeichen)“, `RECIPE_Name(n).Visible`, „Index außerhalb des gültigen Bereichs“ in `GCode_ReadConfig`; der Roboter brach beim Start ab.

**Warum:** Der Dateiname hatte 76 Zeichen mit Leerzeichen und Klammern, die Datei hatte Mac-Zeilenenden und ein „ü“ in der letzten Zeile. Webers eigene Dateien sind kurz benannt, haben Windows-Zeilenenden und reines ASCII.

**Jetzt:** Maschinendateien heißen höchstens 45 Zeichen lang, nur `A–Z a–z 0–9 _ -`, ein Punkt; .dxr und .src werden mit Windows-Zeilenenden in ASCII geschrieben. `DXR File Health Check` und der DXR Viewer melden Verstöße rot.

**Selbst beachten:** Dateien nie von Hand umbenennen mit Leerzeichen oder Umlauten. Eine `.src` muss so heißen wie ihre Zeile `DEF …()`.

## 2. Die Fahrt weg vom Teil am Ende war viel zu schnell

**Was:** Nach der letzten Bahn riss der Roboter mit 200 mm/s seitlich weg.

**Warum:** Die Abfahrt zählte als Travel und bekam die Höchstgeschwindigkeit.

**Jetzt:** Alles nach der letzten Bahn fährt mit Druckgeschwindigkeit (G-code, DXR, KUKA).

## 3. Der Extrusionsfaktor: 1,0 statt 1,128

**Was:** Drei Walls mit Faktor 1,000 / 1,128 / 1,258. Die erste war sauber, die anderen quollen auf.

**Warum:** 1,128 ist ein alter Wert aus Cura, nie an dieser Maschine gemessen. Möglich ist auch, dass das Material an dem Tag zu heiß oder zu feucht war – dann quillt jede Wall etwas mehr.

**Jetzt:** Das Maschinenprofil „Weber Additive · DXR25 on a robot“ hat Faktor **1,0**.

**Selbst beachten:** Die Wall-Breite der 1,0-Wall mit dem Messschieber messen (Soll 5 mm). Neuer Faktor = 5 / gemessen × 1,0. Wenn das Material feucht war: trocknen und den Test wiederholen.

## 4. Klumpen und Fäden, wo der erste in den zweiten Layer übergeht

**Was:** Am Kopf an der Seam ein Klumpen, Fäden quer durch die Mitte (Foto vom Druck).

**Warum:** Zwei Sprünge an derselben Stelle. Die Menge fiel von einer vollen Bahn auf null (der zweite Layer wuchs „aus dem Nichts“), und die Geschwindigkeit fiel von 20 auf 5 mm/s, weil der zweite Layer für die Mindest-Layerzeit gebremst war. Ein Pellet-Extruder hat Druck in der Schnecke und kann das nicht sofort mitmachen: Er drückt weiter, als ob er noch voll und schnell druckt.

**Jetzt:**
- Die erste steigende Runde beginnt mit **40 %** der Layerhöhe statt bei null (auch bei der ersten Rampe flacher Layer).
- **Geschwindigkeitswechsel sind allmählich**: höchstens die Druckgeschwindigkeit über zehn Linienbreiten (50 mm bei 5 mm Bahn). Vor einer langsamen Stelle wird vorher gebremst. Am Kopf sinkt die Fördermenge jetzt über 50 mm von 150 auf 39 mm³/s statt auf einen Schlag auf fast null.

**Selbst beachten:** Grundregel für Pellets: **Menge und Geschwindigkeit nie springen lassen.** Wo im Pfad etwas plötzlich langsamer, dünner oder dicker wird, gibt es dort Klumpen oder Lücken.

## 5. Zu langsam – Mindest-Layerzeit für kleine Teile

**Was:** Mit 45 s Mindest-Layerzeit lief der Kopf mit 5 mm/s; selbst auf 200 % am HMI noch zu langsam. Ab etwa dem zehnten Layer wurden die Bahnen wellig und tropften.

**Warum:** Bei 5 mm/s sitzt die heiße Düse lange auf derselben Stelle und heizt die Bahn darunter nach. Zusammen mit 11 % zu viel Material (Faktor 1,128) quillt sie seitlich weg. Langsamer ist bei Pellets nicht automatisch kühler.

**Jetzt (Kopf, Datei `T6_Kopf_v3`):** Mindest-Layerzeit **20 s**, kurze Runden **30 s**, nie langsamer als **10 mm/s**, Lüfter 100 %. Ergebnis: 55 statt 115 Minuten.

**Selbst beachten:** Bei kleinen Teilen ist die Kühlung (Lüfter) wirksamer als Langsamfahren. Die Kuppe ganz oben bleibt trotzdem zu kurz (wenige Sekunden pro Runde): dort zuschauen, notfalls von außen kühlen.

## 6. Der Rand (Brim)

**Was:** An den Stufen von einer Randrunde zur nächsten lag Material doppelt (zwei enge 90°-Ecken mit 1,25 mm Rundung).

**Jetzt:** Die Runden sind schräg durch ihre Lücke verbunden; die Bahn knickt nur um etwa 40°.

## 7. Die Düse

Die Tabelle der Weber-Düsen (HMI → Düse) steht jetzt im Plug-in:

| Name | Bohrung | wirksamer Außendurchmesser | Düsenlänge |
|---|---|---|---|
| D1mm_lang | 1 mm | 2 mm | 41,5 mm |
| D2mm_lang | 2 mm | 3 mm | 41,5 mm |
| D3mm_lang | 3 mm | 4 mm | 41,5 mm |
| D4mm_lang | 4 mm | 5 mm | 41,5 mm |
| D6mm_lang | 6 mm | 7 mm | 41,5 mm |
| D8mm_lang | 8 mm | 9 mm | 72 mm |

Der Außendurchmesser ist die flache Stirnfläche, die die Bahn andrückt. Unsere 5-mm-Bahn mit der D3 (4 mm Stirn) ist etwas breiter als die Stirn; das ging, ist aber die obere Grenze. `Installed Nozzle` in Print Settings nennt die Weber-Düse und ihren Außendurchmesser.

---

## Vergleich: der gute Kopf vom Ginger (2024)

Der Kopf, der auf dem Ginger One gut wurde, hat gleichmäßige Bahnen ohne Wellen und eine Seam als feine Punktlinie. Was er anders hatte: dünnere Bahn, Mindest-Layerzeit 35 s und kurze Runden 40 s bei einer viel kleineren Bahn (also schneller pro Runde), ein Extruder, der schneller auf Änderungen reagiert. Daraus für den Weber: Zeit pro Runde ja, aber **nicht über Kriechgeschwindigkeit**, sondern über Kühlung; und keine Sprünge in Menge und Tempo.

## Noch offen

- Wall-Breite der Faktortests messen und den Faktor genau setzen.
- Material trocken? Beim nächsten Test vorher trocknen.
- Lüfter im Extended-Format (0–255 oder Prozent) an der Steuerung prüfen.
- Kuppe des Kopfs: zu kurze Runden – Idee: dort den Lüfter fest auf 100 % und die Kuppe flacher abschließen.

## Was automatisch für alle Beispiele gilt

Punkte 1–4 und 6 sind im Plug-in und wirken in jeder Datei, die neu gerechnet wird – Hausdefinition, Beispiele für Studierende, Quick Start. Punkt 5 (Layerzeit, Mindesttempo) ist eine Einstellung pro Teil; die Werte oben gelten für kleine Teile auf dem Weber und stehen jetzt im Beispiel `Head (Robot, DXR25).gh`.
