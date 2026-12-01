---
title: Ginger One – Z-Achse warten, leveln und Temperaturen
subtitle: Fachbereich Architektur – FH Münster
last_updated: 2026-11-30
---

# Ginger One – Z-Achse warten, leveln und Temperaturen

Aus der Wartung am Ginger One (November 2026). Englische Fassung: `README GINGER 01 MAINTENANCE GUIDE ENGLISH.md`. Bedienung und Druck: `README GINGER 00 QUICK START GUIDE.md`.

## Problem

Die Z-Achse fährt nicht mehr nach oben, die Motoren brummen nur. X und Y laufen normal.
**Ursache:** Die Gewindestangen waren nicht geschmiert und dadurch zu schwergängig.

## 1. Vorab prüfen

- Die kleinen dreieckigen Aufnahmen auf den Gewindestangen müssen bündig auf den Taschen des Rahmens aufliegen.
- Ist der Extruder ins Bett gefahren, kann sich der Rahmen hochgedrückt haben und sitzt nicht mehr richtig in den Taschen. Dann erst das korrigieren.

## 2. Achsen ölen

- Alle Z-Gewindestangen ölen, bis sie wieder leichtgängig laufen.

## 3. Rahmen von Hand leveln

1. Alle Motoren stromlos schalten.
2. Mit einem Zollstock an allen vier Ecken von einem festen Punkt bis zur Oberkante des Rahmens messen.
3. An den silbernen Kupplungen unten an den Motoren drehen, um die einzelnen Ecken hoch oder runter zu bewegen.
4. Alle vier Ecken auf die gleiche Höhe bringen.

### Achsen über das Menü bewegen

- Die rote Bedientaste drücken, dann runter auf **Motion** und dort auf **Achsen bewegen**.
- X, Y, Z oder E auswählen.
- Bei X, Y und Z lässt sich der Wert mit dem Drehrad in bis zu 1000er-Schritten einstellen. Danach ist am Drehrad Schluss, die Achse fährt aber trotzdem weiter.
- **Nie ins Negative drehen:** Dann fährt die Achse theoretisch in die Bodenplatte.
- **Nicht über etwa 980 eindrehen**, lieber mit Abstand nach oben bleiben: Oben gibt es keinen Endanschlag, die Achse kann sonst oben herausfahren.

## 4. Erste Fahrt und Schmieren

1. Drucker einschalten. Noch nicht nach unten fahren und noch kein Homing machen.
2. Zuerst etwa 100 mm nach oben fahren und an allen vier Ecken nachmessen.
3. Wenn alles passt: Schmierfett oberhalb der Führung auf die Gewindestangen geben.
4. Fast bis ganz nach oben fahren, **aber nur fast** (kein oberer Endanschlag).
5. Wieder runterfahren, noch einmal hoch und noch einmal runter.

## 5. Homing

- Vorher kontrollieren, dass kein Materialrest an der Düse hängt und auch sonst alles in Ordnung ist.
- Danach ein Homing ausführen.

## 6. Bed Leveling

- Im Menü unter **Konfiguration → Bed Leveling** auf **Level Bed** gehen. Das dauert etwa 10 Minuten.
- Ist der Unterschied zwischen einzelnen Messpunkten zu groß, bricht das Leveling ab. Dann den Rahmen erneut von Hand leveln (Schritt 3) und das Leveling wiederholen.

### 6a. Z-Offset neu einstellen

- Nach dem Leveln und besonders nach dem Aus- und Einbau der Düse muss das Z-Offset neu eingestellt werden.
- Z-Offset zuerst etwas höher stellen, damit die Düse beim ersten Druck lieber etwas zu hoch druckt.
- Den Abstand beim Drucken beobachten und das Z-Offset dann schrittweise nach unten korrigieren.

## 7. Temperaturen beim Drucken

- Die **obere Heizzone** verliert viel Wärme. Sie muss auf etwa **240–250 °C** eingestellt werden, damit sie tatsächlich **205–210 °C** erreicht.
- Liegt die Temperatur dort unter 205 °C, verliert der Extrudermotor Schritte und klackert. Sauber drucken kann man erst oberhalb von 205 °C.
- Die anderen Heizzonen dürfen nicht zu heiß eingestellt sein, sonst wird das Material zu flüssig.

## Wichtig: Einstellungen speichern

- Auf dem Drucker läuft eine ältere Marlin-Version (Marlin 2.1.1, Stand Dezember 2023).
- Nach jeder Änderung (Leveling, Z-Offset usw.) unter **Configuration** ganz unten auf **Save** drücken. Nur dann sind die Einstellungen wirklich gespeichert, sonst gehen sie beim Ausschalten verloren.

## Material und Düsenwechsel

- PLA-Granulat vor dem Drucken am besten trocknen.
- Düsen beim Tauschen immer heiß machen, beim Heraus- und beim Wiedereindrehen.
- Nach einem Düsenwechsel das Z-Offset neu einstellen (6a) und speichern.

## Empfehlungen

- Feste Wartungsintervalle festlegen, zum Beispiel die Z-Spindeln einmal im Monat schmieren.
- Checkliste: Die Durchführungen der Spindeln im roten Druckteil auf Abrieb prüfen (schwarze Stellen) und die Madenschrauben an den Kupplungen kontrollieren.
- In Marlin eine maximale Z-Höhe als Software-Endanschlag hinterlegen, damit die Achse oben nicht herausfahren kann. Das geht nur mit einer neu gebauten Firmware: Auf dem Rechner liegen nur die fertigen `firmware.bin`-Dateien von Ginger, nicht ihre Konfiguration.
- Die echte Temperatur der oberen Heizzone ab und zu nachmessen, um nachlassende Heizung oder Isolierung früh zu erkennen.

## Offene Punkte

- Diese Anleitung mit dem Grasshopper-Workflow für die Studierenden verknüpfen, damit Slicing, Drucken und Wartung an einer Stelle stehen. Idee: eine Grasshopper-Komponente, die die Bedienung der Maschine mitliefert. Grundsatz: ganz einfach zu bedienen, aber nicht einschränkend, damit experimentelle Projekte weiter möglich sind.
- G-Code für die alte Marlin-Version: Die Werte dürfen nicht zu präzise sein. Die genaue Rundung (Anzahl der Nachkommastellen) wird noch nachgetragen. Zurzeit schreibt LARGER.slicer X, Y, Z mit 3 und E mit 5 Nachkommastellen.
- Alles später ins Wiki übernehmen.
