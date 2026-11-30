# Machine test Weber DXR25, 30.11.2026 – what we learned

**English** · [Deutsch](2026-11-30-weber-maschinentest.de.md)

First day with LARGER.slicer files on the Weber DXR25 (KUKA KR120, AE20 extruder) of the FH Münster. PETG
(recipe "PETG Ø3mm"), nozzle **D3mm_lang** (3 mm bore, 4 mm effective outer diameter), bed 80 °C, zones 230 °C,
part cooling 100 %. Printed: a dry run, three extrusion factor walls, the head.

Each point: **what happened → why → what the plug-in does now → what to watch yourself.**

1. **The control did not load the file.** "String too long (50 characters)", `GCode_ReadConfig` index error, robot stopped. Name of 76 characters with spaces and brackets, Mac line ends, an umlaut. *Now:* machine files at most 45 characters, `A-Z a-z 0-9 _ -`, one dot; .dxr and .src in ASCII with CR LF. DXR File Health Check and the DXR Viewer flag violations. *Watch:* a `.src` must be named as its `DEF …()`.
2. **The exit after the last bead was far too fast** (200 mm/s). It counted as travel. *Now:* everything after the last bead runs at print speed.
3. **Extrusion factor 1.0, not 1.128.** Of 1.000 / 1.128 / 1.258 the first wall was clean, the others bulged. 1.128 was an old Cura value. Material may also have been too hot or wet. *Now:* the DXR25 machine profile has factor 1.0. *Watch:* measure the 1.0 wall (target 5 mm): new factor = 5 / measured × 1.0; dry the material and repeat.
4. **Blob and strings where the first layer turns into the second.** The material dropped from a full bead to nothing and the speed from 20 to 5 mm/s at the same place. A pellet extruder keeps its pressure and cannot follow. *Now:* the first climbing loop starts at 40 % of the layer height, and speed changes are gradual (at most the print speed over ten bead widths); on the head the volume rate falls from 150 to 39 mm³/s over 50 mm instead of to almost 0 at once. *Rule:* with pellets, never let amount or speed jump.
5. **Too slow.** Min Layer Time 45 s ran the head at 5 mm/s; the hot nozzle sat long on the bead below, and with 11 % too much material the layers bulged from about layer 10. Slower is not cooler with pellets. *Now (head, `T6_Kopf_v3`):* Min Layer Time 20 s, short laps 30 s, never below 10 mm/s, fan 100 %: 55 instead of 115 minutes. *Watch:* for small parts cooling works better than crawling; the crown stays too short.
6. **Brim:** the step between brim rings laid the bead twice (two tight 90° turns). *Now:* rings are joined on a slant through their gap.
7. **Nozzles:** the Weber nozzle table (HMI) is in the plug-in: D1/D2/D3/D4/D6/D8mm_lang with effective outer diameters 2/3/4/5/7/9 mm. A 5 mm bead with the D3 (4 mm face) is at the upper limit.

**Compared with the good head from the Ginger (2024):** even beads, seam as a fine dotted line; Min Layer Time 35 s / short laps 40 s with a much smaller bead and a fast-reacting extruder. For the Weber: time per lap through cooling, not crawling; no jumps in amount or speed.

**Open:** measure the factor walls; dry the material; fan scale in the extended format; the crown of the head.

Points 1–4 and 6 are in the plug-in and apply to every file computed again. Point 5 is a per-part setting; the values above are in the example `Head (Robot, DXR25).gh`.
