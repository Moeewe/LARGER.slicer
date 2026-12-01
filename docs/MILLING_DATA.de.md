# Schnittdaten zum Fräsen (Zünd G3 L-2500)

[English](MILLING_DATA.md) · **Deutsch**

Wie schnell ein Fräser dreht und fährt, wie tief eine Ebene geht und wie weit die Bahnen auseinanderliegen, hängt vom
Material und vom Fräser ab. LARGER.slicer hält diese Werte in **Datendateien** (`.mill`), nicht im Code
(Regel G-04, wie die Maschinen in `.machine`-Dateien). Die Werte, die mit dem Plug-in kommen, sind die Frästabelle
des Zünd G3 L-2500 (1-kW-Fräsmodul RM-A) an der FH Münster, Dezember 2026.

## Wer sie nutzt

- `CNC - Plate` → **Material** wählt die Tabelle: 0 Schaum (XPS, EPS), 1 PU-Platte, 2 MDF, 3 Sperrholz/Weichholz,
  4 Hartholz, 5 HDF, 6 Acryl (PMMA), danach deine eigenen.
- `CNC - Rough and Finish` und `CNC - Easy Mill` setzen für jeden Fräser die Werte aus seiner Zeile der Tabelle ein:
  Drehzahl (`XX150`), Vorschub (`VS`, in cm/s geschrieben, so wie der Zünd zählt: 62.5 mm/s = `VS6.25`), Eintauchvorschub
  (`VW` beim Abwärtsfahren), den Vorschub der Schlicht-Durchgänge, **Step Down** (die Zustellung: wie tief eine Ebene geht) und,
  für den Schruppfräser, **Stepover** (die seitliche Zustellung: wie viel er an der Seite nimmt).
- Die Ebenen (Durchgänge) beim Schruppen und Ausschneiden werden gleichmäßig von der Platte nach unten verteilt, keine tiefer als
  Step Down: 20 mm MDF mit dem R206-A ausgeschnitten (2.2 mm pro Ebene) = 10 Ebenen zu je 2 mm.
- **Tiefe pro Durchgang** (`[depth per pass]`): Keine Ebene geht tiefer, als der Fräser in einem Durchgang schafft
  (so lang wie seine Schneide): 2 mm → 5 mm, 3 mm → 11 mm, 4 mm → 14 mm, 6 mm → 22 mm. Ein Durchmesser zwischen zwei
  Zeilen nimmt die kleinere (5 mm → 14 mm). Innerhalb davon entscheidet die Zustellung des Materials: Ein 45-mm-Block,
  aus dem 40 mm herausgefräst werden, bekommt in MDF 18 Ebenen zu 2,16 mm, in Schaum 3 Ebenen zu 12,95 mm.
- **Reichweite** (`[reach]`): wie tief der Fräser überhaupt in die Platte kommt, Ebene für Ebene, bevor Halter oder
  Saugglocke im Weg sind. Jeder Fräser muss ein Teil ausschneiden können, deshalb ist die eingebaute Reichweite 50 mm
  (die dickste Platte von `CNC - Plate`) für 2, 3, 4 und 6 mm. Tiefer als seine Schneide geht der Fräser Ebene für
  Ebene; der Bericht sagt dann, wie weit er mindestens aus dem Halter ragen muss (Schnitt + 3,3 mm für die Saugglocke).
  Noch nicht an der Maschine gemessen: Ragt ein Fräser weniger heraus, seine Zeile senken (`CNC - Cutting Data` → Copy,
  dann die `[reach]`-Zeilen der Tiefen-Datei). Ein tieferer Schnitt wird mit einer Meldung abgelehnt.
- **Ausschneiden mit einem dünnen Fräser**: Die 2-, 3- und 4-mm-Fräser sitzen auf einem 6-mm-Schaft. Tiefer als ihre
  Schneide würde der Schaft in einem Schlitz von Fräserbreite reiben. Deshalb wird der Schlitz zuerst nach außen, in den
  Abfall, auf Schaft + 1 mm (7 mm) verbreitert, so tief wie der Schaft kommt. Gemessen an einer 45-mm-MDF-Platte:
  R206-A 21 Ebenen à 2,14 mm, ohne Verbreitern; R204-A 1 Zusatzrunde, 30 Ebenen à 1,5 mm; R202-A 4 Zusatzrunden,
  57 Ebenen à 0,79 mm (etwa 2 Stunden).
- `CNC - Cutting Data` zeigt die Tabelle eines Materials, die Tiefe pro Durchgang und was ein verbundener Fräser bekommt.
- Die Info von `CNC - Rough and Finish` sagt für jeden Fräser, welche Zeile er genommen hat und jeden Wert, den er genommen hat.

- `CNC - Own Path` nutzt sie auch für deine eigenen Bahnen: Vorschub, Eintauchvorschub, Drehzahl und die Ebenen einer Kurve mit
  Depth, außer die Kurve hat ihren eigenen Feed oder Point Feeds.

## Welche Zeile ein Fräser nimmt

1. Die Zeile, die ihn nennt (`R208-A/R133-A` gilt für beide).
2. Sonst die **flache** Zeile seines Durchmessers. Ein **Kugelfräser** nimmt die flache Zeile seines Durchmessers mit
   Step Down x `ball depth` (0.5: „Tiefe gering halten“, wie die Tabelle sagt).
3. Keine Zeile: sein eigener Vorschub und seine eigene Drehzahl; Step Down = `step share` x Durchmesser.

Ein Bereich (`50-75`) wird mit seiner Mitte genutzt.

## Einen Wert selbst setzen (gewinnt gegen die Tabelle)

- `CNC - Cutter`: **Feed**, **Step Down**, **Stepover** (0 = aus der Tabelle). Ein eigener Fräser (Cutter 6 oder 7)
  behält seine eigene **Spindle Speed**.
- Ein gespeicherter Fräser (`Documents/LARGER/Cutters/*.cutter`): `feed`, `spindle speed`, `plunge`, `finish feed`,
  `step down`, `stepover` - 0 = aus der Tabelle, jede andere Zahl gewinnt.
- Ist `Step Down` tiefer als die Tiefe pro Durchgang, stoppt der Job mit einer Meldung. Ein Tabellenwert, der zu tief ist,
  wird auf die Tiefe pro Durchgang gekürzt (ein Hinweis sagt das).

## Werte ändern oder hinzufügen

Deine eigenen `.mill`-Dateien liegen in **Documents/LARGER/Milling**. `CNC - Cutting Data` → **Copy** kopiert die
eingebaute Datei eines Materials (und die Tiefe pro Durchgang) dorthin. Öffne sie mit einem beliebigen Texteditor.

- Eine Datei mit dem `name` eines eingebauten Materials **ersetzt** es (behalte `number`, damit alte Dateien ihre Auswahl behalten).
- Ein neuer `name` **fügt** ein Material **hinzu**. Es kommt in der Liste von `CNC - Plate` nach den eingebauten.
- Ein Block `[depth per pass]` ersetzt die Zeilen mit demselben Durchmesser. Ein Fräsername (`R219-A = 40`) gewinnt gegen
  seinen Durchmesser.

Eine Materialdatei:

```
name = MDF
number = 2                 # sein Platz in der Liste von CNC - Plate
machine = Zünd G3 L-2500
source = where the values come from
step share = 0.5           # Fräser, die nicht in der Tabelle stehen: eine Ebene = dies x Durchmesser
ball depth = 0.5           # Kugelfräser: die flache Zeile ihres Durchmessers, Step Down x dies
note = shown in the Info

[cutters]
# cutter          shape  diameter  rpm    feed    step down  stepover  plunge  finish
R206-A/R136-A     flat   6         20000  50-75   2.2        2-3.5     20-30   35-65
```

Spalten: `cutter` (Namen, getrennt durch `/`), `shape` (`flat` oder `v`), `diameter` mm, `rpm`, `feed` mm/s,
`step down` mm, `stepover` mm, `plunge` mm/s, `finish` mm/s. `-` = nicht bekannt. Zeilen, die mit `#` beginnen, sind
Kommentare.

Die Tiefe pro Durchgang und die Reichweite:

```
[depth per pass]
# Durchmesser mm = mm in einem Durchgang
2 = 5
6 = 22
R219-A = 40

[reach]
# Durchmesser mm = mm höchstens in die Platte, über mehrere Ebenen
6 = 40
```

Die eingebauten Dateien liegen in `LARGERslicer/Resources/Milling`. Die Fräser der Tabelle, die vorher nicht im
Plug-in waren (R205-A, R133-A, R134-A, R136-A, R219-A, R220-A), sind `.cutter`-Dateien in
`LARGERslicer/Resources/Cutters` und erscheinen in `CNC - Cutter Library`.

## Updates, Entfernen, Zurückholen

- **Updates fassen deine Dateien nicht an.** Sie liegen in Dokumente/LARGER/Milling, außerhalb des Plug-ins. Eine neue Version bringt neue eingebaute Werte, aber eine Datei von dir mit dem Namen eines Materials gewinnt weiter. `CNC - Cutting Data` sagt das in seiner Info („Deine eigene Datei ersetzt die eingebauten Werte“).
- **Copy überschreibt nie** eine Datei, die schon da ist. Mit Overwrite (im Code) wandert die alte Datei vorher nach `Removed`.
- **Remove** (Knopf an `CNC - Cutting Data`) nimmt deine eigene Datei des gewählten Materials heraus. Sie wandert nach **Dokumente/LARGER/Milling/Removed**, mit Datum und Uhrzeit im Namen. Nichts wird endgültig gelöscht.
  - Ein eingebautes Material hat dann wieder seine eingebauten Werte.
  - Dein eigenes neues Material verschwindet aus der Liste von `CNC - Plate`.
  - Eingebaute Materialien lassen sich nicht entfernen.
- **Zurückholen:** die Datei aus `Removed` wieder nach Dokumente/LARGER/Milling schieben (und ihr den alten Namen geben). Eine Datei in Dokumente/LARGER/Milling von Hand zu löschen geht auch; das Plug-in liest den Ordner neu, wenn er sich ändert.

## Offene Punkte der Tabelle (Dezember 2026)

- Die Spalte „Bearbeitungsgeschwindigkeit“ hat in der Tabelle die Einheit „mm“. Sie wird wie die anderen Geschwindigkeiten als **mm/s** gelesen.
- Styrodur: Die Tabelle gab **100** als Drehzahl der Schaumfräser R219-A und R220-A an. Der richtige Wert ist **9000 RPM** (korrigiert am 01.12.2026).
- R134-A und R220-A haben in der Tabelle Artikelnummern mit einer Ziffer zu viel (52211745, 52211735). Sie bleiben wie angegeben.
- Die Schneidenlänge von R133-A, R134-A, R136-A, R205-A, R219-A und R220-A ist nicht bekannt: Es gilt die Tiefe pro Durchgang
  ihres Durchmessers. Die Schaumfräser sind 85 und 90 mm lang und können vielleicht tiefer schneiden: Miss sie nach und füge
  unter `[depth per pass]` eine Zeile `R219-A = ...` hinzu.
- E6-A und R141-A (Gravieren, V-Nut) stehen in der Tabelle, werden aber nicht für Reliefs genutzt.
- Bisher hat nur der Zünd G3 L-2500 Schnittdaten zum Fräsen. Jede Datei nennt ihre `machine`. Andere HP-GL-Maschinen können später
  eigene Dateien bekommen.
