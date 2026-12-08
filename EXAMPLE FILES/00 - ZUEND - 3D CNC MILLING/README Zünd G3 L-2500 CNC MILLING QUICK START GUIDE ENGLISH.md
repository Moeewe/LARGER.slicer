# Zünd G3 L-2500 - 3D CNC Milling Quick Start Guide

**English** · [Deutsch](README%20Z%C3%BCnd%20G3%20L-2500%20CNC%20MILLING%20QUICK%20START%20GUIDE%20GERMAN.md)

## Machine Overview

**Zünd Digital Cutter G3 L-2500**  
3-Axis CNC milling and cutting system for large-format digital fabrication

### Technical Specifications

| Specification | Value |
|--------------|-------|
| **Model** | Zünd G3 L-2500 Digital Cutter |
| **Working Area** | Width: 1800 mm, Length: 2500 mm |
| **Working Height** | 50 mm (standard operation) |
| **Opening Height** | 60 mm (maximum material clearance) |
| **Module Configuration** | 3-fold module carrier with interchangeable tools |
| **Vision System** | Integrated compact color camera (ICC) |

### Milling Module Specifications

**Routing Module RM-A, 1kW with MQL (Minimum Quantity Lubrication)**

- **Spindle**: Air-cooled high-frequency spindle with pneumatic 6mm collet (QC quick-change)
- **Power**: 1 kW
- **Collet Size**: 6mm shaft diameter
- **Cooling**: Minimum Quantity Lubrication (MQL) system
- **Dust Extraction**: Powerful extraction with electronically controlled suction bell
- **Z-Compensation**: Material surface compensation for precise depth control
- **Tool Change**: Automatic Router Bit Changer (ARC) with configurable magazine
  - Capacity: Up to 6 standard + 2 special routers (total 8 tools)
  - Features: Automatic cleaning function, scan detection for magazine positions

### Tool Set

**Universal Router Bit Set (6mm shaft diameter)**

**Zünd Multipurpose (9 pieces):**
- 2× R202-A (Ø2.0mm / 6mm / 1 flute)
- 2× R204-A (Ø4.0mm / 14mm / 1 flute)
- 2× R206-A (Ø6.0mm / 22mm / 1 flute)
- 1× R141-A (V-groove 90°)
- 2× E6-A (Ø6mm / 92° / 1 flute)

**Zünd ACM (6 pieces):**
- 2× R207-A (Ø2.0mm / 6mm / 1 flute)
- 2× R208-A (Ø3.0mm / 8mm / 1 flute)
- 2× R209-A (Ø4.0mm / 8mm / 1 flute)

### Vacuum System

- **Adjustable Vacuum Area**: Configurable to material size
- **Material Support**: 4× Fräsunterlage Sealgrip (1m × 1.6m)
- **Cutting Surface**: PLP cutting mat (anthrazit), 2.5mm thick, 1880mm × 2884mm (4-piece)

### Dust Extraction

- **Dust Collector**: CLEANTEX CTM 48 E industrial vacuum
- **Application**: Extraction of milling chips
- **Included**: Compact cleaning set

### Additional Features

- **Laser Pointer**: Integrated for precise material positioning
- **Cable Management**: Gantry-mounted hose guide system (minimum room height: 3.0m)
- **Vision System**: ICC compact color camera with perfect registration mark recognition
  - Works with low color contrast and poor lighting conditions
  - Handles reflective materials
  - Includes 3 sockets for driven tool connection
- **Framegrabber Box**: For ICC camera control via Zünd Cut Center (V3.5.6+) or MIND Software (V6.1+), USB-C connection

## Important Usage Notes

⚠️ **CRITICAL OPERATION INFORMATION**

1. **Primary Operation**: Standard cutting and 2D operations should be performed through **Zünd Cut Center** software
2. **Grasshopper Usage**: the LARGER.slicer components on the **LARGER > CNC** tab (`CNC - Plate`, `CNC - Cutter`, `CNC - Tool Magazine`, `CNC - Rough and Finish`, or `Example 9 - Milling on the Zünd` in the Quick Start section) are made for **3D milling of height models** only. The example is `Zünd Rough and Finish (height model).gh` in this folder
3. **Material Limitations**: Maximum material thickness: 50mm working height, 60mm opening height
4. **Safety**: Always follow Zünd safety protocols and ensure proper dust extraction is active

## Prerequisites

- Rhino 8 or 9 with Grasshopper (Grasshopper 2 in Rhino 9 has the same CNC components)
- LARGER.slicer 2.0 or newer
- 3D geometry prepared in Rhino (mesh, surface, Brep or SubD), in millimetres

### The old workflow (CNC - Program, archived)

Up to 1.3 a single component, `CNC - Program` with `CNC - Cutter Selector`, made one zigzag (boustrophedon) pass and a PLT file. Its definition is now `../99 - ARCHIVE/Zünd HPGL PLT MSA (CNC - Program, old).gh`; `ZündHGPL PLT MSA.3dm` stays in this folder. From 2.0.5 both components are no longer on the toolbar (old files still open them): use `CNC - Rough and Finish` and `CNC - Cutter`, which rough in levels, finish with a ball, cut the part out and check the result before a file is written.

## Quick Start: mill a topography in three steps

Place **Example 9 - Milling on the Zünd** (LARGER > Quick Start) on the canvas, or open `Zünd Rough and Finish (height model).gh`: a topography
is roughed out of a plate, finished with a ball and cut out all round at the end.

| Step | Component | What you do |
|---|---|---|
| 1 | **CNC - Relief** or *Dein Modell* | choose one of 12 reliefs (site model, facade, scales, vaults ...), or disconnect the wire and right click *Dein Modell* > Set one Geometry: your mesh, surface or Brep, in millimetres, anywhere |
| 2 | **CNC - Plate** | measure the real plate and type in Length, Width, Thickness; choose Material. The model is put into the middle, its highest point half a millimetre below the top |
| 3 | **CNC - Tool Magazine**, **CNC - Cutter** (2x) | The magazine says which bit sits in which place of the machine (Example 9 has it; set it as the machine is loaded, the places can be changed at any time). One thick flat cutter (R206-A), one ball; with the magazine connected they find their place themselves. **Magazine** on the cutter = the place in which the cutter really sits, only needed without the magazine or for a bit changed by hand (1 to 10: the machine stops and asks for it). A cutter that is not in the list: from 2.0.5 **Cutter** 6 (own flat) or 7 (own ball) with the inputs Diameter, Cutting Length, Max Depth and Spindle Speed (the old CNC - Own Cutter still opens in old files). **Module**: 11, 21 or 31, the module the router sits in (FH Münster: 31) |
| 4 | **CNC - Rough and Finish** | the component shows READY or STOP with the reason (e.g. *STOP: plate too thick for the cutter*); the balloon above it says what to do. Nothing is written while it says STOP. With Rhino in German the messages are German and name the inputs as the German canvas does (Dicke, Halterung, Zustellung ...) |
| 5 | Rhino | orange = roughing, blue = finishing, red = cutting out, grey = ways with the cutter lifted, and the finished part |
| 6 | *Save PLT* | the file lands on the Desktop. Load it in Zünd Cut Center |

### The quickest way: CNC - Easy Mill (from 2.0.7)

1. Put **CNC - Easy Mill** (LARGER > CNC) on the canvas.
2. Connect your model to **Model** (mesh, surface, Brep or SubD, in millimetres).
3. Measure the plate and set **Length**, **Width**, **Thickness** and **Material**.
4. Read **Status**: *READY: about N min* → click **Save PLT** and load the file in Zünd Cut Center. *STOP: …* → the line says what to change.

Everything else is chosen as at the FH Münster machine: the R206-A roughs from its magazine place, a 6 mm ball finishes from place 1 of the magazine (it replaces the R202-A there: put it in before milling), the part is cut out with 4 tabs up to a 22 mm plate and stays in a thicker plate. For other cutters, finer finishing or other holding use `CNC - Rough and Finish` with `CNC - Plate` and `CNC - Cutter`.

### For students: three rules for the plate

The longest bit, the 6 mm R206-A, reaches only **22 mm** into the material (its cutting edge). So:

1. **Plate up to 22 mm thick:** the part is cut out (Hold *Cut out, tabs hold it*).
2. **Thicker plate:** Hold **Stays in the plate**, Height of `CNC - Plate` **Level with the top of the plate** (the default), and a model at most 22 mm high. The part stays in the plate; saw it out afterwards if needed.
3. **Frame:** the plate is at least 2 x (10 mm + 6 mm) larger than the model in X and in Y, so the rest of the plate stays stiff and holds the part.

How much a cutter takes in one pass is **Step Down** on `CNC - Cutter`; how far the paths lie apart is **Stepover**. 0 = from the cutting data of the material.

### Cutting data: the material sets speeds and levels

**Material** of `CNC - Plate` brings the router table of the Zünd (FH Münster, December 2026): for each cutter
spindle speed, feed, plunge, finishing feed, how deep one level goes and how far the roughing paths lie apart.
`CNC - Rough and Finish` takes them by itself and says in Info which line it took. Example MDF, R206-A:
20000 RPM, feed 62.5 mm/s (`VS6.25` in the PLT, cm/s), plunge 25 mm/s (`VW2.5`), 2.2 mm per level; the ball 6 mm
finishes at 50 mm/s. A 20 mm plate is cut out in 10 levels of 2 mm.

No cutter goes deeper in one pass than its cutting edge is long: **2 mm → 5 mm, 3 mm → 11 mm, 4 mm → 14 mm,
6 mm → 22 mm**. That is also how deep it reaches into the plate.

| Material | 2 mm (R202-A) | 3 mm (R208-A) | 4 mm (R204-A) | 5 mm (R205-A) | 6 mm (R206-A) |
|---|---|---|---|---|---|
| MDF | 35000 RPM, 25-33 mm/s, 0.8 mm | 30000, 33-47, 1.2 | 25000, 42-58, 1.5 | 23000, 44-66, 1.8 | 20000, 50-75, 2.2 |
| Plywood | 30000, 20-30, 0.8 | 25000, 30-42, 1.2 | 23000, 33-50, 1.5 | 22000, 38-58, 1.7 | 20000, 42-67, 2.2 |
| HDF | 27500, 20-28, 0.7 | 25000, 28-40, 0.85 | 23000, 30-45, 1.2 | 21000, 35-52, 1.4 | 17000, 35-58, 1.8 |
| Acrylic | 25000, 13-20, 0.4 | 21500, 17-25, 0.65 | 18500, 20-33, 0.9 | 18000, 25-40, 1.0 | 16000, 30-50, 1.2 |
| Foam (Styrodur) | | | | | R219-A / R220-A: 9000 RPM, 180 mm/s, 15 mm |

A range is used at its middle. Ball cutters take the line of their diameter with half the depth. Every value
can be set on `CNC - Cutter` (wins over the table). To change or add materials and cutters: `CNC - Cutting Data`
→ Copy, then edit the `.mill` file in `Documents/LARGER/Milling` - see [docs/MILLING_DATA.md](../../docs/MILLING_DATA.md).

### Your own paths: CNC - Own Path

For anything that is not a relief (grooves, pockets drawn line by line, engraving, a path you computed yourself), as
freely as G-code of your own for a printer. Example: `Example 10 - Own Paths on the Zünd` in the Quick Start section (the same as `Zünd Own Path (free paths).gh`).

- **Curves**: one path each, in the order of the list, in machine coordinates: X and Y on the table, Z 0 = table,
  the top of the plate = its thickness.
- **Depth** per curve: 0 = milled as drawn (Z = tip of the cutter). Above 0 = laid onto the top of the plate and cut
  that deep in even levels within the step down of the cutting data (closed curves go round, open ones back and forth).
- **Cutters** per curve (the last one counts for the rest). Grasshopper takes the same wire only once: for the same
  cutter on two curves use a second `CNC - Cutter`.
- **Feed** per curve in mm/s (0 = cutting data), **Finishing** = finishing feed, **Point Feeds** = one branch per
  curve, one value per point of its polyline: the PLT gets a `VW` wherever the feed changes.
- Stops when a path goes below the table, deeper than the plate, or deeper than the cutter reaches.

### Messages and what to do

| Message (English / German) | What to do |
|---|---|
| plate too thick for the cutter / Platte zu dick für den Fräser | thinner plate (at most 22 mm), or rule 2 above |
| plate too thick to cut through / Platte zu dick zum Durchschneiden | thinner plate, or Hold *Stays in the plate* |
| model higher than the plate / Modell höher als die Platte | thicker plate, or scale the model down |
| model below the table / Modell unter dem Tisch | Height of `CNC - Plate`: *Level with the top of the plate* |
| plate too small / Platte zu klein | larger plate (Length, Width), or smaller model |
| Frame too narrow / Rand zu schmal (yellow) | plate larger by the size the message gives, or Hold *Stays in the plate* |
| cut out without tabs / ohne Haltestege (yellow) | Tabs 4 on `CNC - Rough and Finish`, or Hold *Cut out, a thin skin holds it* |
| Step Down too deep / Step Down zu tief | Step Down on `CNC - Cutter` at most the cutting length, or 0 |
| two cutters on one place / zwei Fräser auf einem Platz | Magazine on each `CNC - Cutter`, or connect `CNC - Tool Magazine` |

Yellow messages are hints: the file is written anyway. Red ones stop it.

### Mill the landscape in foam first

Before the first own part, mill the example *Topography* of Example 9 in foam. Finishing moves X, Y and Z at the
same time (three axes simultaneously), so this one run shows whether the machine counts Z as the plug-in does: the landscape
stands as in the Rhino model (not mirrored, not upside down), its deepest place is as deep below the top of the plate as the
report says ("... mm deep at most"), and the cut around it ends at the table. If not, stop.

Z in the file: **0 = table, -thickness = top of the plate**, everything is milled in between. This needs a machine that is
initialised to the underlay (ITI), not by hand to the top of the plate.

What happens on the machine:

1. **Rough**: the thick cutter takes the bulk away in levels, in rings from the middle outwards, always in the same direction (climb). It sinks in along a ring, 3 degrees steep.
2. **Finish**: the machine changes the cutter (`XX351`), the ball goes round over the surface from the edge inwards. *Stepover* of the ball decides how smooth it gets (0.6 mm = ridges of 0.015 mm with a 6 mm ball). Rows instead of rings: *Finishing*.
3. **Cut out**: the thick cutter again, round and round, deeper every time, down to the table. *Hold* says what keeps the part in place: tabs (8 x 2 mm, 4 of them), a thin skin of 0.6 mm, or it stays in the plate (also with a sloped border). Cut tabs and skin with a knife. At least 10 mm of the plate should stay round the cut.

Good to know

- The R206-A cuts through 22 mm at most. For thicker plates choose *Stays in the plate* or use a longer cutter.
- *Step Down* 0: from the cutting data of the material (table above). Cutters not in the table: foam 1 x, PU board 0.7 x, MDF and plywood 0.5 x, HDF 0.3 x, hardwood 0.33 x, acrylic 0.2 x the diameter. Try them on a scrap.
- Loaded on 30.11.2026 (FH Münster): place 1 2 mm, 2 3 mm, 3 4 mm, 4 6 mm (R206-A), 5 engraving bit, 6 empty (10 mm holder), 7 V-groove bit, 8 empty (10 mm holder), 9 lock pin. This is the **template** of `CNC - Tool Magazine`; its *Template* button puts it back. Every place can be changed, also to the Zünd bits that come as files (R205-A, R219-A ...) and to cutters you saved with `CNC - Save Cutter`; a place chosen from the library keeps its cutter by name. Check before every job that the places are as in the machine.
- **Changing by hand is locked** (since 12.2026): on 04.12.2026 the machine put the bit away and went back to the plate without a new one. Every cutter has to sit in a magazine place 1 to 8 (`XX351,11` to `18`); a cutter with no place, or set to a change by hand (`XX351,1` to `10`, old files), stops `CNC - Rough and Finish` and `CNC - Own Path` with STOP. Example 9 and the example file have the 6 mm ball in place 1 instead of the R202-A: put it in there.
- A cutter set to a place that is empty on `CNC - Tool Magazine` is taken as loaded there (a warning says to enter it).
- **Camera, finding the corner of the plate:** the HP-GL manual of the G3 has no command for it, only the light of the camera (`XX191` to `XX197`), its offset (`XX992`) and the camera as tool (`SP 8`). The edge detection is a job of Zünd Cut Center (Register → Border). To build it in, export a ZCC job with a border registration from the machine first; until then place the plate at its corner by hand (CNC - Plate, Corner).
- Only the upper side of the model counts; undercuts cannot be milled.

⚠️ The change of the cutter (`XX351`) has not been run with this plug-in yet. First run: foam, nothing on the table that
must not be hit, hand on the emergency stop.

## File Structure

```
00 - ZUEND - 3D CNC MILLING/
├── README Zünd G3 L-2500 CNC MILLING QUICK START GUIDE ENGLISH.md  # This guide
├── Zünd Rough and Finish (height model).gh                  # roughing, finishing, cutting out (as Example 9)
├── Schalungen Skript.gh                                     # formwork script, native Grasshopper
└── ZündHGPL PLT MSA.3dm                                     # Rhino file of the old CNC - Program definition

99 - ARCHIVE/
└── Zünd HPGL PLT MSA (CNC - Program, old).gh                # the old one-pass zigzag definition (CNC - Program)
```

## Troubleshooting

| Problem | Solution |
|---------|----------|
| Toolpath exceeds working area | Scale geometry or reposition within 1800×2500mm bounds |
| Z-height error | Verify geometry Z-values are within 50mm limit |
| Tool not found | Check ARC magazine configuration and tool inventory |
| Poor surface finish | Reduce stepover, reduce the feed, increase spindle speed |
| Excessive chatter | Reduce spindle speed, increase feed rate, check tool sharpness |
| Vacuum insufficient | Clean cutting mat, verify material is flat, increase vacuum strength |

## Safety Guidelines

- Always wear safety glasses when operating CNC equipment
- Ensure dust extraction is running before starting milling operations
- Never reach into working area while machine is in operation
- Verify emergency stop button is accessible
- Check tool condition before each job
- Secure material properly with vacuum system
- Do not exceed maximum material thickness (50mm)

## References

- **LARGERslicer Plugin**: See the [main README](../../README.md) for the CNC components
- **Website (German)**: [Fräsen mit der Zünd](https://parametricsolutions.de/larger-slicer/zuend/)
- **Zünd Cut Center**: Refer to official Zünd software documentation for standard operations

---

**Machine Location**: FH Münster  
**Software**: Zünd Cut Center V3.5.6+ / MIND Software V6.1+  
**Last Updated**: November 2026
