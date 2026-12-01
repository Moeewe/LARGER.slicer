# Fishnet on the Bambu Lab X1C, 01.12.2026 – what we learned

**English** · [Deutsch](2026-12-01-bambu-fishnet.de.md)

First non-planar fishnet rings from LARGER.slicer on a Bambu Lab X1C with a 0.8 mm nozzle (hardened steel), PETG from AMS slot 1, textured PEI plate. The guide with the whole logic is [docs/FISHNET.md](../FISHNET.md).

Each point: **what happened → why → what the plug-in does now → what to watch yourself.**

1. **The first test was far too fast, and the moves far too big** (video).
   - *Why:* amplitude 1.5 mm and 25 mm/s came from the Ginger lamp scaled down.
   - *Now:* amplitude 0.6–0.8 mm, a wave every 8–10 mm, net 3–4 mm/s, foot 8 mm/s, first layer 6 mm/s, `Machine` → `Acceleration` 1000 mm/s² (Bambu starts with 10 000).
   - *Watch:* the amplitude should stay at or under the bead width.
2. **The second file gave no material.**
   - *Why:* with an AMS a plain `.gcode` loads nothing unless the start code loads a slot.
   - *Now:*
     - `AMS Slot` 1–4 loads a fixed slot.
     - 5 writes a `.gcode.3mf` and the slot is chosen on the printer.
     - `Machine` → `Material` sets temperatures, fan, density and the AMS flush values (PLA, PETG, ABS, ASA, TPU, PC, PA).
3. **"The current model does not support … PLA".**
   - *Likely why:* the file said PLA, but PETG was in the slot.
   - *Now:* the material of the file follows `Material`. The `.gcode.3mf` carries nozzle type, nozzle diameter and filament lists padded to 5, like Bambu Studio writes them.
   - *Watch:* set `Material` to what is in the slot.
4. **Thin net, too little material.**
   - *Why:* a strand that hangs free needs a round section, not a flat bead.
   - *Now:*
     - `Strand Flow` (automatic: π·w²/4 over the flat bead; tests: 2.2).
     - `Knot Flow` and `Knot Speed` for the knots.
     - Even extrusion: where more material comes, the nozzle slows.
   - Before, Min Speed (5 mm/s) stopped the slowing, and the knots got 60 % more volume per second.
5. **The rings came loose from the plate.** Four causes:
   - **Short Start** homed Z with the cold, unwiped nozzle, so old filament lifted the 0.2 mm first layer. It now warns.
   - **The ring stood on one bead of 0.82 mm.** `Machine G-code` now warns when a tall part stands on a narrow strip. The examples use a brim of 5 on both sides.
   - **The fan ran 90 % from layer 2** and lifted the foot. The examples now use `Fan Schedule` (off 3 layers, full where the net starts), and `Fishnet` names the layer.
   - **Everything ran too fast** (point 1).
6. **No picture on the printer** for non-planar files.
   - *Now:* the picture is drawn from the G-code itself:
     - in the `.gcode.3mf` (plate and small picture, top view);
     - as a thumbnail block in plain G-code.

**Open:** print the quick adhesion test (`Fishnet Test`, 15 min), then V1, V5, V6 side by side; the photo of the AMS message if it comes again.
