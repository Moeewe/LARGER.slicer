# Examples

Every example file in the repository and every section of Quick Start: what it shows and for which
machine. Part of the [developer handbook](README.md).

Component lists below were read from the files themselves (Grasshopper archives) and from the
Quick Start code; files in `99 - ARCHIVE` are kept for reference and are not maintained.

---

## 0. Rules for every example

Set by the owner on 2026-12-06. They hold for every example (Quick Start, the builders in
`tests/ExampleBuilders/`, the files in `EXAMPLE FILES/`) and, where they make sense, for any
definition we ship.

1. **The tab follows the work, not the alphabet.** The panels of the LARGER tab stand in the order
   they are used: Quick Start, Slicer, Curves, Robot, DXR, CNC, Formwork,
   Export, Utilities, Research.
   Both Grasshoppers sort panels by name, and Grasshopper 1 puts names with more leading spaces
   first (McNeel RH-83156), so the names carry leading spaces for the order
   (`LARGERslicer/Text/PanelOrder.cs`, one list for both).
2. **The part is enough.** An example runs with one base geometry. Guide curves or guide surfaces
   are optional extras; where the method needs a direction (non-planar, multi-axis) the plug-in
   finds it in the part when Guide is empty. Slice: Guide Mode 2 and 3 follow the part's own wall
   or surface; **4 (Top follows the part)** takes the top of the part as the guide surface (the inside
   of a wall or a cup is spanned at the height of its rim); **5 (Multi-axis along the part)** traces
   the axis through the part's sections, from its foot on the bed to its end (`Toolpaths/AutoGuide.cs`);
   where the part ends in an open, flat edge, the axis ends in its middle, square to it, so the last
   layer lies on that edge instead of cutting part of the ring. A guide set by hand always wins. *Status: Quick Start 2 and 3 (GH1 and GH2) run with the part
   alone, their guide inputs stay empty and optional. Checked on the demo parts: mode 4 gives the
   46 layers of flat slicing on the demo wall with the top layer on its top edge, the top of a dome
   within 0.5 mm; mode 5 finds the drawn axis of the demo branch within 0.4 mm on average and, since
   08.12.2026, ends on its open end at 66 degrees like the drawn curve (168 layers, all closed rings,
   166 with the drawn curve; before 171 with 6 open arcs at the end), an upright cylinder gets a vertical axis.*
3. **Left to right.** Data flows from left to right: inputs in the first column, every component
   to the right of everything it reads, one row per chain, no component above, below or left of
   its source. Each step stands in a labelled group, numbered in reading order (`01. PART`, ...).
   The layout is made by a layered graph layout (column = longest path from the inputs, order in
   a column to keep wires from crossing), not by hand: `CanvasLayout` (`LARGERslicer/Components/CanvasLayout.cs`),
   which also spells out every input and output (full names) and keeps a caption above each object.
   `CanvasLayout.Tidy` lays out a whole definition by the same rules: groups keep title and colour
   and stand as bands in reading order, packed as high as the columns they use allow; a note without
   wires stays on top of the group it heads; an object that feeds several groups (one setting for
   every variant) stands in a block of its own before them.
   *Status: Example 0, Quick Start 1 to 8 (overview and single examples), 9 and 10 are built with
   it. 18 files in `EXAMPLE FILES/` and `SETUP/` are laid out with `Tidy` (no overlap, no wire going
   back to the left, full names; checked on every file). Not tidied: the two Zünd files (made by
   their builder, already clean) and `SETUP/LARGERslicer Weber Robot and Ginger V2.gh` (laid out by
   hand in three rows; Tidy would stack it). Grasshopper 2 places its examples by hand, left to
   right, not with CanvasLayout.*
4. **One machine, the one that moves.** Only the component that moves the machine draws it
   (`Robot Simulation`, `Printer Simulation`); `Machine`, `Machine G-code`, `Robot Cell`,
   `Robot Program`, `Non-Planar Check` and the like keep their preview of the machine off. One
   example shows one machine (`MachineView.OnlyTheMover`). *Status: done in Quick Start 0 to 10
   (GH1) and in the tidied files. A file without a simulation shows no machine (the Fishnet and
   Bambu files, Zünd). Quick Start 1 has two simulations (Ginger One and robot): the first in reading
   order stays visible.*

---

## 1. Quick Start (component on the Slicer tab)

Drop `Quick Start` on an empty canvas: it builds the examples, wired and ready, and then removes
itself. All examples stand side by side on one **1000 x 1000 mm print bed** (origin in the front left
corner) so their paths never touch. Code: `QuickStartComponent.BuildRows` in
`LARGERslicer/Components/Slicer/SlicerComponents.cs`, demo parts in `Toolpaths/DemoParts.cs`. Common
to all: a yellow INSTRUCTIONS panel, a yellow `Part name` panel that goes into every file name, and
"wireless" relays (`⇢ Settings`, `⇢ Robot Cell`) fed by hidden wires.

| Section | Shows | Machine / output |
|---|---|---|
| **00. Settings for all examples** | `Machine Profile` (Ginger One, factor 0.21) → `Print Settings` (first layer at 25 mm/s) → `Print Bed` (bed in the viewport, checks every path lies on it) | shared by all |
| **01. Flat layers - from the part to the file** | The normal chain on a curved hull, 60 mm: `Slice` → `Walls` → `Bottom Fill` → `Infill Ribs` (every 150 mm, meeting in the middle) → `Continuous Path` → `Round Corners` → `Start and End` → `Extrusion and Speed`, `Path Check`. Outputs: **A** `Machine` → `Machine G-code` (Save G-code; up to 2.0.4 `Ginger G-code`); **B** the FH Muenster robot cell (`Cell Geometry`, `Robot`, `Robot Tool`, `Robot Cell`, `Robot Program`, `Machine Settings`, `DXR Generator`, `Robot Simulation` with a slider and Play; from 2.0.5 `Robot Program` with the AE20 uses the Weber DXR25 profile (1.0 since 09.12.2026, before 1.128), so B writes correct DXR values instead of the Ginger factor 0.21); **C** `Desktop Test Print` | Ginger One (G-code), Weber DXR25 on the KUKA KR120 (DXR), a desktop printer |
| **02. Non-planar layers** | A round hull whose top follows a saddle surface; `Slice` with the guide surface, Guide Mode 0 (flat bottom, top follows the guide) | any machine; tool square to the layer by default |
| **03. Multi-axis layers** | A part that grows along a bent axis; `Slice` with a guide curve (layers square to it), plus `Robot Program` and `Robot Simulation` where the tool leans with the layers | robot |
| **04. Part with an opening** | `Infill Wave` (wavelength 60 mm) joins the wall of the opening and the outer wall into one line; try Shape 1 (Truss) or 2 (Meander) | any |
| **05. Angled layers** | A block leaning 55°, more than flat layers can overhang; `Slice` with Angle 45, every bead rests on the one below | robot or tilted bed |
| **06. Easy Slicer - one component** | A vase printed as a spiral by `Easy Slicer` alone (Ginger profile, nozzle preset "3 mm flat nozzle, wide bead (tested)"), then `Path Check` | any; connect Toolpath to an output |
| **07. Non-planar head - Ginger Additive · Ginger One (Klipper)** | The head printed in 2024 (UNIKAT HEAD V2, the model of that print, built into the plug-in) sliced along its own surface as it was printed then; every lap dips about 16 to 18 mm under the chin: own `Print Settings` as the head demo of LARGER.app (bead 4, layer 1.85, 25 mm/s, Overlap 0, Min Speed 0.2 mm/s, first layer 2 mm at 25 mm/s, Installed Nozzle 3 mm flat), `Slice` Guide Mode 3 "Follow the surface" with the nozzle vertical, `Walls`, `Continuous Path` Spiral (Min Layer Time 35 s, Short Lap Time 40 s, Max Volume Rate 330), `Start and End` (no skirt, brim 7 outside), `Path Check`, `Non-Planar Check`, `Machine` (Ginger One Klipper) → `Machine G-code` → `Printer Simulation` (Play). Extrusion by the shell law (vertical gap to the lap below, skin where the laps step sideways; `Skin Thickness` 0 = layer height) | Ginger One (Klipper) |
| **08. Surface pattern - a vase with waves** | `Surface Pattern` between `Continuous Path` and `Start and End`: Waves, amplitude 2.5 mm (half a bead), pitch 30 mm, phase shift 0.05 (slow diagonal) | any |
| **11. Infill without the wall - two paths** | A block with `Infill Cells` (honeycomb, 50 mm); `Split Infill` gives the layers back as `Infill` and as `Walls`. Row A: the infill alone through `Continuous Path` into its own file. Row B: the walls through their own `Continuous Path`, then `Join Paths` (wall first, then infill, in every layer) into one file. As a single component: `Example 11 - Infill without the Wall` (9 and 10 are the Zünd examples) | any; built, checked in Grasshopper 1 (Rhino 9), not printed |
| **12. Cavities in a curved part - no drawing** | A double-curved pebble (420 mm high). `Cavity Rooms` fills it with a staggered grid of diamond rooms (90 mm, pointed roofs); `Cavities` cuts them out of every layer between `Slice` and `Walls`, keeps a skin of two bead widths, raises every ceiling to a roof that carries itself and hollows out material thicker than 20 mm (`Max Wall`). Then Walls (3), Bottom Fill (5 bottom, 5 top), Continuous Path, Start and End, Path Check. No mid-surface and no offset surface is drawn. As a single component: `Example 12 - Cavities in a Curved Part` | any; built, checked in Grasshopper 1 without the canvas (Rhino 9), Path Check "Unusual" (21 crossings), not printed |

Grasshopper 2 has its own Quick Start (`LARGERslicer.GH2/QuickStart.cs`) with the same sections
00-08; values are set on the inputs (Grasshopper 2 has no rows on the components). Print Settings
reaches every example through a Shout "Settings" and a Listen of that name, and every finished path
goes back to Print Bed through a Shout "Finished path", so no wire crosses the canvas. From 2.0.5 every slicer
example has a `Control Panel` and a `Result` beside it in both versions, and Output A uses `Machine` + `Machine G-code`.

---

## 2. Example definitions (`EXAMPLE FILES/`)

### Current (made with the Slicer and Robot tabs, checked on the canvas)

| File | Shows | Machine |
|---|---|---|
| `LARGERslicer - Beispiele für Studierende.gh` | **Start here (German, for students)**: seven explained examples, each in its own group with a Control Panel (settings) and a Result (check, time, material, save): 01 a vase with `Easy Slicer` alone (spiral) → `Ginger G-code`; 02 a box with a closed top (`Easy Slicer` adds a grid below the top); 03 an ornament only where a closed curve is drawn in front of the wall (`Surface Pattern` Region with Falloff); 04 an ornament around an attractor point (Reach); 05 cooling by layer for the Weber DXR (`Machine Settings` → `Fan Schedule`); 06 a clay vase on the UR5 on the Robot chain (`Robot` UR5, `Robot Tool` clay extruder V2, `Robot Cell`, `Robot Program` → URScript, `Robot Simulation`; up to 2.0.3 `UR Cell`, `UR Program`, `UR Simulation`, which are hidden now); 07 milling on the Zünd (topography in a plate, rough, finish, cut out, PLT). Also in `SETUP`. Full names saved in the file | Ginger One, Weber DXR25, UR5, Zünd G3 |
| `LARGERslicer - Ginger One Printer Simulation.gh` | A planter: `Slice`, `Walls`, `Bottom Fill`, `Continuous Path`, `Start and End`, `Path Check`, `Machine` → `Machine G-code` → `Printer Simulation` with Play and the collision check | Ginger One (Marlin) |
| `LARGERslicer - Surface Patterns.gh` (+ `LARGERslicer - Surface Patterns lattice.png`) | Six vases on one bed: knit, ribs, diagonal waves, hanging loops, a lattice picture (the PNG next to the file), a region drawn on the part; each with `Start and End` and `Path Check` (0 crossings) | any |
| `LARGERslicer - Fishnet Variants (Bambu X1C, 0.8 mm, PETG).gh` | **Six ways to build a printed net** in PETG, each a ring 80 mm across, 5 to 6 mm/s, about 20 min, even extrusion (the nozzle slows where more material comes): 1 net (laps swing 0.6 mm up and down, open meshes 4 x 2.4 mm), 2 net with knot blobs (`Knot Flow` 1.6), 3 hooks like knitted stitches (`Curl` 0.9), 4 twill (sideways with `Drift` 0.15), 5 thin taut strings (`Strand Flow` 0.9, slow knots with `Knot Speed` 0.65, 240 degC), 6 full strands with slow knots (`Knot Speed` 0.55). Shared `Print Settings` and `Machine` (AMS slot chosen on the printer, short start) | Bambu Lab X1C |
| `LARGERslicer - Fishnet Test (Bambu X1C, 0.8 mm, PETG).gh` | **Print it first:** the quick adhesion test, a ring 60 mm across, 10 mm high, about 15 min: brim on both sides, foot, first meshes; full start, `Fan Schedule`, Acceleration 1000; `Machine G-code` (.gcode.3mf) and `Send to Printer` (Bambu LAN, AMS slot 1) | Bambu Lab X1C |
| `LARGERslicer - Woven Wall Test (Bambu X1C, 0.8 mm, PETG).gh` | `Fishnet` sideways, a closed woven wall: a ring 60 mm across, 12 mm high, 4 mm/s, about 25 min | Bambu Lab X1C |
| `LARGERslicer - Fishnet Lamp (Bambu X1C, 0.8 mm, PETG).gh` | A lamp shade 150 mm high as a net: amplitude 0.8 mm, wave 10 mm, drift 0.1, net 4 mm/s, about 3 h; brim, full start, fan schedule | Bambu Lab X1C |
| `00 - WEBER - GINGER [Robotic] 3D Printing/LARGERslicer - Fishnet Lamp (Ginger One Marlin, non-planar).gh` | A lamp shade 250 mm high as a net for the pellet printer (bead 4 mm, amplitude 3 mm, `Fan Schedule` 100 % from layer 2) | Ginger One (Marlin) |
| `00 - WEBER - GINGER [Robotic] 3D Printing/LARGERslicer - Head (Ginger One Marlin, non-planar).gh` | **The reference print rebuilt**: the 2024 head (`Head.3dm`) placed as printed, Guide Mode "Follow the surface", one wall centred, spiral, brim 7, `Path Check`, `Non-Planar Check`, G-code, `Material Factor` for calibration, `Printer Simulation`, panels "Where the numbers come from" (what was taken from the 2024 print, and why its extrusion was not: it over-extruded the leaning laps; since 1.3.1 the shell law). See [PRINTING_PRINCIPLES.md](PRINTING_PRINCIPLES.md) 9.3 and 9.8 | Ginger One (Marlin) |
| `00 - WEBER - GINGER [Robotic] 3D Printing/LARGERslicer - Head (Robot, DXR25).gh` | The same head on the robot: `Cell Geometry`, `Robot`, `Robot Tool`, `Robot Cell`, `Robot Program`, `Robot Simulation`, `Machine Settings`, `DXR Generator`, report panels | KUKA KR120 with Weber DXR25 (AE20 extruder), FH Muenster cell |
| `00 - WEBER - GINGER [Robotic] 3D Printing/LARGERslicer - Curved Wall, flat top (Robot, DXR25).gh` | **Pair for students, part 1**: a curved hollow wall element at 1:5 (760 x 610 x 846 mm, two skins 48 mm apart), flat layers, one spiral, bead 5 x 2 mm, 423 layers, about 8.9 kg and 7.2 h; `Path Check`, `Robot Program` (reach and collisions OK), `DXR Generator` | KUKA KR120 with Weber DXR25, FH Muenster cell |
| `00 - WEBER - GINGER [Robotic] 3D Printing/LARGERslicer - Curved Wall, sloped top, non-planar (Robot, DXR25).gh` | **Pair for students, part 2**: the same kind of wall with a sloped, wavy top (715 to 843 mm). A guide surface through the top (Patch, extended past the part), Guide Mode "Flat bottom, top follows guide", Tool Axis "Square to the layer": the layers fan out, the top layer spans 110 mm in height, the nozzle tilts up to 30 degrees; 426 layers, about 8.5 kg and 7.4 h, reach and collisions OK | KUKA KR120 with Weber DXR25, FH Muenster cell |
| `00 - WEBER - GINGER [Robotic] 3D Printing/LARGERslicer - Head (Ginger One Klipper, non-planar).gh` | The head of 2024 (UNIKAT HEAD V2) sliced along its surface (Follow the surface), one spiral, `Path Check`, `Non-Planar Check`, `Machine G-code`, `Printer Simulation`; like Quick Start 07 (bead 4, layer 1.85, 25 mm/s, 35/40 s layer time, as the LARGER.app head demo; about 70 % of the laps dip more than three layers within the lap) (up to 1.3.0 a placeholder part that bulged to one side, with "Follow the part": its laps were nearly flat) | Ginger One (Klipper) |
| `Machines/Template Gantry.machine` + `Template Gantry.3dm` | Template of an own machine: a 300 x 300 mm gantry with frame, bed, Z rails, beam and head on the layers Frame, Bed, Z, Y, X, TCP | own gantry |
| `Machines/Template Bed Slinger.machine` | Template of a bed slinger without a 3D model (220 x 220 x 250, filament 1.75) | own bed slinger |
| `Machines/Template Pellet Gantry.machine` | Template of a pellet gantry without a 3D model | own pellet gantry |
| `Machines/Template Robot Cell.machine`, `Template Tool.tool`, `AE20 Extruder.tool` | Templates of a robot cell and of a tool (TCP, weight, centre of mass, model); the AE20 file has the values of the FH Muenster extruder | own robot cell |
| `02 - STRUCTURE - Weave and Reshape/Weave (beads that interlock).gh`, `Reshape (print height where it is needed).gh` | `Weave Zones` → `Weave` (beads of neighbouring walls that grip into each other) and `Shape Field` → `Reshape Path` (more print height where the part needs it); guide next to them | any |
| `02 - STRUCTURE - Weave and Reshape/Test Series (plan, bed, results).gh` | `Test Matrix` (factors → variants) → own definition, one part per variant → `Test Bed` (beds, ids, protocol) → `Test Results` (evaluation of the filled-in protocol) | any |
| `00 - ZUEND - 3D CNC MILLING/Zünd Rough and Finish (height model).gh` | `CNC - Plate`, `CNC - Cutter` (2x) → `CNC - Rough and Finish` → PLT: topography roughed, finished, cut out; the canvas of `CNC - Quick Start`, built by `tests/ExampleBuilders/ZundRoughFinish.csx` | Zünd G3 L-2500 |
| `00 - ZUEND - 3D CNC MILLING/Zünd Own Path (free paths).gh` | `CNC - Own Path`: own curves milled as drawn, with `CNC - Plate` and the cutter values | Zünd G3 L-2500 |

Guide for own machines: [OWN_MACHINES.md](OWN_MACHINES.md).

### House definition of the FH Muenster and other files

| File | Shows | Machine |
|---|---|---|
| `SETUP/LARGERslicer Weber Robot and Ginger V2.gh` | **The house definition, version 2** (needs LARGER.slicer 2.0 or newer): the same three workflows with the current components and nothing but LARGER.slicer. 01 Easy Ginger and Robot Slicer (one set of sliders, row A with the Ginger profile to `Ginger G-code` (hidden from 2.0.5 but still in this file; `Machine` + `Machine G-code` does the same), row B with the DXR25 profile to the robot), 02 Advanced Multiaxial Robot Slicer (slice angle, optional guide; a multi-axis example part and guide curve lie ready), 03 Custom Robot Path Creator (own curves, lifted by the layer height, `Curves to Layers`). Each robot part: `Cell Geometry`, `Robot`, `Robot Tool` (AE20), `Robot Cell`, `Robot Program`, `Robot Simulation`, `Machine Settings`, `DXR Generator`, `DXR File Health Check` on the code. 0 errors and 0 warnings in Rhino 8 and 9; 94 KB instead of 17 MB | Weber DXR25 (KUKA), Ginger One |
| `SETUP/LARGERslicer Extrusion Factor Test.gh` | Calibration of the extrusion factor: test walls per factor, the measured widths into `Material Factor` | Ginger One, Weber DXR25 |
| `00 - WEBER - GINGER [Robotic] 3D Printing/LARGERslicer - Non Planar Head (Ginger) 2.gh` | An older head file (saved with 1.3.0, no Control Panel or Result); the current one is `Head (Ginger One Klipper, non-planar)` | Ginger One (Klipper) |

### Archive (`EXAMPLE FILES/99 - ARCHIVE/`, kept for reference, not maintained)

| File | Note |
|---|---|
| `LARGERslicer Weber Robot and Ginger V1 (Robots plug-in).gh` | The first house definition (was in `SETUP`): 01 Easy Ginger and Robot Slicer, the multiaxial path creator, 03 Custom Robot Path Creator; GCODE MAKER (Ginger), DXR Generator, Machine Settings, DXR File Health Check, DXR Variable Width; robot code from the Robots plug-in, needs Robots and Pufferfish |
| `UR5slicer (Robots plug-in, before 2.0.3).gh` | Robot clay printing and movement (Fabio Koczula, Torben Kurzhals, FH Muenster 2025), Robots plug-in. Today: the Robot chain, example 06 of the student file |
| `Zünd HPGL PLT MSA (CNC - Program, old).gh` | `CNC - Cutter Selector` → `CNC - Program` → PLT for the Zünd flatbed (both components hidden from 2.0.5); its `.3dm` stays in `00 - ZUEND - 3D CNC MILLING` |
| `LARGERslicer Multiaxial Weber Robot (1.0, old).gh` | Non-planar large-format algorithm (Claudio Schröder, Moritz Wesseler, 2025), superseded by Slice with a guide |
| `Weber and Ginger - old states of the house definition/` | `ARCHIV - LARGERslicer Weber Robot and Ginger.gh`, `... WIP.gh`, `... WIP CHAOS.gh` (3D print path maker, GCODE MAKER, DXR code maker, overhang analyser, robot previews) and `Bottom line Tests.gh` (Align Curves, Alternate Curves, Join Open Contours for bottom lines) |
| `Weber DXR20 robot system simulation (Robots plug-in)/` | The robot system of the cell as geometry, Klipper G-code panels (+ `.3dm`, `README_How_to_open.md`) |
| `LARGERSlicerDXRConverter (V1 surface slicer, 1.0.0).gh` (+ `.3dm`) | Was in `Plugin Installation Files` (archived 09.12.2026). Not a converter: the old V1 surface slicer (Path Creator: spiralize, skirt, non-planar end) on the canvas, a Robots-plug-in program for the KR120 with the AE20 and the old DXR Generator, whose GUID is today `G-code to DXR` (its wires do not fit any more); the save button has no input wired. Needs Robots, Pufferfish, Heteroptera, Weaverbird. Today: section 02 of the house definition V2 |
| `Schalungen Skript (Python, before Formwork Box).gh` | Was in `00 - ZUEND - 3D CNC MILLING` (archived 09.12.2026): an open formwork box of five boards as one Python script. Today: `Formwork - Box` |
| `Weber and Ginger - old states of the house definition/... - corrected (V1, 1.128).gh` | Not in the repository (17.8 MB, local only): the owner's corrected V1 file (factor 1.128, Nov. 2026). Superseded by V2 and factor 1.0; its ideas are in [FEATURES.md](FEATURES.md#wishes-from-the-old-house-definition) |
| `WIP scripts (no LARGER components)/` | Native-Grasshopper experiments with Ginger start/end code (Easy Spirals, Paper Walls, Non Planar) and `UR5slicer - 45 Degree.gh` (UR5 at 45°) |

### Machine guides next to the examples

- Weber DXR25: `00 - WEBER - DXR25 - README/README Weber DXR25 PRINTER QUICK START GUIDE ENGLISH.md` and `... GERMAN.md`
- Ginger One: `00 - GINGER - ONE - README/README GINGER 00 QUICK START GUIDE.md` (also the source of the
  Ginger start/end code, material tables and the E-value multipliers)
- UR5 and Zünd: the guides in their folders
- Manufacturer manuals were removed from the repository for copyright reasons ([DECISIONS.md](DECISIONS.md)).

---

## 3. Test files elsewhere in the repository

`LARGERslicer/examples/` holds older material: a sample DXR file
(`DXR_2512031344_Home_1.21kg_24min.dxr`), `dxr testcode.dxr`, `Example.gcode`, reference C# of the
first DXR postprocessor (excluded from the build) and screenshots.
