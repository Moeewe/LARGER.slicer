# Fishnet auf dem Bambu Lab X1C, 01.12.2026 – was wir gelernt haben

[English](2026-12-01-bambu-fishnet.md) · **Deutsch**

Die ersten nicht-planaren Fishnet-Ringe aus LARGER.slicer liefen auf einem Bambu Lab X1C mit 0,8-mm-Düse (gehärteter Stahl). Material war PETG aus AMS-Slot 1, auf einer strukturierten PEI-Platte. Die ganze Logik steht in [docs/FISHNET.md](../FISHNET.md).

Jeder Punkt: **was passiert ist → warum → was das Plug-in jetzt macht → worauf du selbst achtest.**

1. **Der erste Test war viel zu schnell, die Bewegungen viel zu groß** (Video).
   - *Warum:* Amplitude 1,5 mm und 25 mm/s waren von der Ginger-Lampe herunterskaliert.
   - *Jetzt:* Amplitude 0,6–0,8 mm, alle 8–10 mm eine Welle, Netz 3–4 mm/s, Fuß 8 mm/s, erster Layer 6 mm/s, `Machine` → `Acceleration` 1000 mm/s² (Bambu startet mit 10 000).
   - *Achten:* Die Amplitude höchstens so groß wie die Linienbreite.
2. **Die zweite Datei hat kein Material gegeben.**
   - *Warum:* Mit AMS lädt eine reine `.gcode` nichts, wenn der Startcode keinen Slot lädt.
   - *Jetzt:*
     - `AMS Slot` 1–4 lädt einen festen Slot.
     - 5 schreibt eine `.gcode.3mf`, der Slot wird am Drucker gewählt.
     - `Machine` → `Material` setzt Temperaturen, Lüfter, Dichte und die AMS-Spülwerte (PLA, PETG, ABS, ASA, TPU, PC, PA).
3. **„The current model does not support … PLA“.**
   - *Vermutlich warum:* In der Datei stand PLA, im Slot lag PETG.
   - *Jetzt:* Das Material der Datei folgt `Material`. Die `.gcode.3mf` trägt Düsentyp, Düsendurchmesser und auf 5 aufgefüllte Filamentlisten, wie Bambu Studio sie schreibt.
   - *Achten:* `Material` auf das stellen, was im Slot liegt.
4. **Dünnes Netz, zu wenig Material.**
   - *Warum:* Ein frei hängender Faden braucht einen runden Querschnitt, keine flache Bahn.
   - *Jetzt:*
     - `Strand Flow` (automatisch π·w²/4 über der flachen Bahn; Tests: 2,2).
     - `Knot Flow` und `Knot Speed` für die Knoten.
     - Gleichmäßige Förderung: Wo mehr Material kommt, bremst die Düse.
   - Vorher hat die Mindestgeschwindigkeit (5 mm/s) das Bremsen verhindert, die Knoten bekamen 60 % mehr Menge pro Sekunde.
5. **Die Ringe haben sich von der Platte gelöst.** Vier Ursachen:
   - **Der kurze Start** suchte Z mit kalter, ungeputzter Düse. Ein Rest Filament hob den ersten Layer von 0,2 mm an. Er warnt jetzt.
   - **Der Ring stand auf einer einzigen Bahn von 0,82 mm.** `Machine G-code` warnt jetzt, wenn ein hohes Teil auf einem schmalen Streifen steht. Die Beispiele haben ein Brim mit 5 Bahnen auf beiden Seiten.
   - **Der Lüfter lief ab Layer 2 mit 90 %** und hob den Fuß an. Die Beispiele nutzen jetzt `Fan Schedule`: 3 Layer aus, voll erst ab dem Netz. `Fishnet` nennt diesen Layer.
   - **Alles lief zu schnell** (Punkt 1).
6. **Kein Bild am Drucker** bei nicht-planaren Dateien.
   - *Jetzt:* Das Bild wird aus dem G-code selbst gezeichnet:
     - in der `.gcode.3mf` (Platte, klein, von oben);
     - als Thumbnail-Block in der reinen G-code-Datei.

**Offen:** Erst den schnellen Haftungstest drucken (`Fishnet Test`, 15 min), dann V1, V5 und V6 nebeneinander. Falls die AMS-Meldung wiederkommt, ein Foto davon.
