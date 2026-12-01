# Fishnet: printed nets from a shell

**English** · [Deutsch](FISHNET.de.md)

`Fishnet` turns an outer shell (a vase, a lamp shade, a ring) into one continuous spiral whose laps swing up and down and touch the lap below only at the knots. Between the knots the strand hangs free, so the wall becomes an open net. With `Direction` 1 the laps swing sideways instead: a closed, woven wall.

```
Shell + Print Settings → Fishnet → Start and End (brim) → Machine G-code / Send to Printer
                                   Machine → Fan Schedule ↗
```

Examples: `EXAMPLE FILES/LARGERslicer - Fishnet Test / Fishnet Variants / Woven Wall Test / Fishnet Lamp (Bambu X1C, 0.8 mm, PETG).gh`, and `00 - WEBER - GINGER …/LARGERslicer - Fishnet Lamp (Ginger One Marlin, non-planar).gh`.

## How the path is built

- **One spiral.** Every lap is a sine with half a wave more than the lap below, so a trough of lap *k* lies on a crest of lap *k − 1*. That point is a **knot**.
- **Knot height.** At the knot the nozzle runs one bead height (`Knot Height`, 0 = the layer height) above the crest below. Laps are `knot height + 2 × amplitude` apart. The open mesh between two knots is about `4 × amplitude` high and half a wave wide.
- **Foot and rim.** `Base Height` is a closed foot printed as a normal flat bead. Over `Fade` the amplitude grows from 0, then fades out again into a closed rim of `Top Height`.
- **No step at the seam.** The amplitude follows the lap count, not the height. The first climbing lap starts at 40 % of a bead.
- **Bead heights.** They come from the lap below (the bead-room cut does not trim a lap against the one it crosses on purpose).
- **Drift** moves the knots on per lap: diagonal rows. **Curl** also runs the lap back and forth along itself: hooks like knitted stitches (0.8–1), small loops above 1.

## Material and speed: the logic

| What | Input | Logic |
|---|---|---|
| Free strand | `Strand Flow` | A strand that hangs free needs a round, full section. 0 = automatic: π·w²/4 over the flat bead (1.8 for 0.82 × 0.4 mm). The X1C tests use 2.2 (0.65 mm², a strand about 0.9 mm thick). The extra material comes in with the square of the opening, so foot and rim stay normal. |
| Knots | `Knot Flow` | More material where the lap lies on the lap below: 1.3–1.6 welds the knot as a small blob. |
| Net speed | `Net Speed` | Sets Max Volume Rate = strand section × net speed. Every move that carries more material is slowed by that limit. |
| Even extrusion | (automatic) | Because of that limit the extruder pushes the same mm³/s everywhere. Where the section grows (net opening, knots) the nozzle slows instead. Fishnet lowers Min Speed to 1.5 mm/s so the knots may run slower than 5 mm/s. |
| Knot speed | `Knot Speed` | An extra factor at the knots (0.5 = half speed, time to weld); the free spans keep `Net Speed`. A per-point speed in the path, applied after the volume limit. |

Measured on the X1C variants (0.8 mm nozzle, PETG): net 0.65 mm² at 3 mm/s, knots of `Knot Flow` 1.6 at 2 mm/s, volume rate 1.9 mm³/s throughout the net.

## A first layer that holds (lessons of 01.12.2026)

The first X1C rings came loose. In order of weight:

1. **Short Start.** It homes Z with the cold, unwiped nozzle. Old filament on the tip lifts Z by its thickness, and a 0.2 mm first layer then barely touches the plate. → Use the full start (wipe, Z with a clean nozzle, bed mesh under the first layer). `Machine` warns when Short Start is on.
2. **A ring one bead wide** stands on 0.82 mm. → A brim on both sides (`Start and End`: Brim 3, Brim Loops 5): about ten times the area. `Machine G-code` warns when a tall part stands on a strip narrower than 2.5 bead widths.
3. **The fan from layer 2.** It cools the foot, which shrinks and lifts at the edge. → `Fan Schedule`: off for 3 layers, then rising to full by the layer where the net starts.
4. **Too fast.**
   - First layer 15 mm/s and Bambu's acceleration of 10 000 mm/s² on fine waves.
   - → First layer 6 mm/s, foot 8 mm/s, net 3–4 mm/s.
   - → `Machine` → `Acceleration` 1000 (M204 after the start code).

Plate: textured PEI, washed with dish soap. PETG on smooth PEI only with glue stick (it tears pieces out).

## Starting values

| | X1C, 0.8 mm, PETG | Ginger One, 4 mm pellets |
|---|---|---|
| Bead width × layer | 0.82 × 0.4 mm | 4 × 2 mm |
| First layer | 0.2 mm at 6 mm/s | at least 1.8 mm, best 2 mm |
| Amplitude / wave | 0.6–0.8 mm / 8–10 mm | 3 mm / 30 mm |
| Strand Flow | 2.2 | automatic |
| Net Speed | 3–4 mm/s | slow enough for the strand to set |
| Fan | off 3 layers, 90 % from the net | 100 % from layer 2 |
| Start and End | brim 3, 5 loops, no skirt | brim 4 |

## When it goes wrong

| You see | Likely cause | Change |
|---|---|---|
| The ring comes off the plate | Z homed with a dirty nozzle, narrow foot, early fan | full start, brim both sides, `Fan Schedule` |
| Strands sag between the knots | too hot, too slow to set, fan too weak | fan 90–100 % from the net on, lower `Nozzle Temperature` (PETG 240), smaller wave |
| Strands thin or broken | too little material | raise `Strand Flow` (2.2 → 2.5) or lower `Net Speed` |
| Knots do not hold | the lap barely touches the lap below | `Knot Flow` 1.3–1.6, `Knot Speed` 0.5–0.65 |
| Blobs at the knots | too much at the knots | lower `Knot Flow` |
| Moves look too big | amplitude too large for the bead | amplitude ≤ bead width; wave ≥ 10 × amplitude |
| Seam shows a step | an old version | compute again: the amplitude follows the lap count |
| The printer says the AMS does not support the filament | the file's material differs from the slot | set `Machine` → `Material` to what is in the slot |

`Path Check` calls the free strands NOT SUPPORTED: that is the net, on purpose. `Info` of `Fishnet` gives laps, knots, mesh size, the steepest climb, the material per mm, the speeds and the cooling advice.
