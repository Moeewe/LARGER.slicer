# Changelog

All notable changes to LARGERslicer will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [2.0.23] - 2026-12-20

With everything of the local test build 2.0.22 below (Render Export, Mid Surfaces fix).

### Changed: the Ginger One melts 225 mm3/s, not 330 (20.12.2026)
- The Ginger One (Marlin and Klipper) now slows down at 225 mm3/s, about 1 kg/h of PLA (owner, 20.12.2026: the extruder gave about 1 kg/h; the maker names up to 2 kg/h). Before it was 330 mm3/s. A 5 x 2 mm bead now runs at 22 mm/s at most, an 8 x 2.5 mm bead at 11 mm/s. The help of Max Volume Rate, the README and Quick Start example 07 say the same value. LARGER.app has the same limit for its Ginger One.
- Why: a Ginger file of 14.05.2025 (5 x 2.5 mm at 58.5 mm/s, printed 8 mm wide) asked for about 1170 mm3/s and had to be slowed down by hand at the machine. The value is a memory, not a measurement: LargerCalibrate > Volume finds the real one.

## [2.0.22] - 2026-12-12 (local test build, not published)

### Fixed: Mid Surfaces smoothing (12.12.2026)
- The smoothing of the control net only takes rows for the free control points; before, two extra rows pulled the first and last free points towards twice the end point, so the fit depended on where the part lies.

### Added: Render Export, the printed lines as meshes and OBJ for rendering (10.12.2026)
Asked for: a way to export the 3D paths for rendering.
- `RenderExport` (Toolpaths): every printed run as a closed tube with the bead section of the viewport (`LineLook.BeadSection`: bead width x layer height, flat on top and below, round sides, the nozzle on top, the tool axis as up), with flat end caps; one mesh per layer and role. OBJ + MTL in mm, one object per layer (for build-up animations), one material per role; Y up by default (Blender, KeyShot, Cinema 4D), Z up as an option.
- Component `Render Export` (GH1 and GH2, Output): Meshes and Roles as a tree per layer, Sides (4-32), Save writes `<Name> render.obj` + `.mtl`. The same model as LARGER.app's "3D for rendering".
- **Checked 12.12. in Rhino 9:** core flat and with a 45° tool axis (79 meshes, all valid and closed), OBJ opened in Blender upright with its materials; the GH1 component in a private document (tree per layer, roles, Save wrote the OBJ). **Not checked:** the GH2 component on a canvas; Rhino 7/8 and Windows only built.

## [2.0.21] - 2026-12-10

### Added: heat check, Temperature Check and Temperature Control (09.12.2026)
Asked for: see where a print gets too hot to carry or too cold to bond, and let the fan (and only then the speed) follow by itself; the same rule as in LARGER.app.
- **Path Check** has two new outputs, Local Times and Hot Spots: how long each place had to cool before the next bead lies on it (`Toolpaths/LocalLayerTime.cs`).
- **Temperature Check** (new, Grasshopper 1 and 2): a heat network of bead nodes along the path (below, beside, above; the fan acts near the nozzle) gives each place its temperature and judges it against a window per material (`HeatModel.cs`, `ThermalMaterial.cs`). Fitted on the Weber DXR prints of 08./09.12. (Fan Cooling 80, Fan Reach 30): the head comes out hot exactly at the chin.
- **Temperature Control** (new, Grasshopper 1 and 2): fan per layer, switched ahead by the fan's lag and ramped out, also inside a layer near hot spots; only at full fan the speed per layer goes down. The path carries its own fan: Machine G-code and Ginger G-code write `M106`, robot lines carry " ; fan 80" and the DXR Generator turns it into `V.P.VAR_fan` + `L fan_sub.nc`. A path with its own fan switches it itself: the machine's fan lines after a layer and Overhang Control (R9) stay out then.
- Checked: compiled for all targets; CoreBench and RuleBench green. **Not checked:** HeatBench (needs a Rhino slot), the components on a Grasshopper canvas (1 and 2), the Weber dry run of the fan inside a layer (`Luefter_Trockenlauf.dxr`), anything printed.

### Added: support check for leaning layers, boat example and wedge test (09.12.2026)
Asked for: check a whole 5.8 m boat on 45° layers very fast for beads that hang, and turn the result into instructions for modelling.
- `SupportCheck` (Toolpaths): every layer as a pixel mask, a distance field of the layer below, a point is carried when the layer below lies within half a bead of where it would fall. `Gravity` (0..1) sets how far a fresh bead on a leaning layer is pulled downhill; findings come in clusters with area, overhang, layers and whether the form or the path is the cause. The boat (about 1 100 layers) takes 1 to 2.5 s.
- Infill cells on leaning layers are turned away from the axis the layers lean about (honeycomb 30°, grid 45°), so no cell edge comes into the part all at once.
- Example `03 - BOAT - 45 Degree Printing`: the boat as one solid, and the wedge test (9 blocks, DXR for the Weber DXR25) that settles the gravity factor. Upside down is worse than upright (README there).
- `tests/BoatBench`: the parametric boat, the optimisation loop (check → levers → change the model) and the wedge test. **Not checked:** printed; the gravity factor is still a guess.

### New: print rules R8 to R10 from the Weber head (side step, steep overhangs, short laps) (09.12.2026)
Asked for: the rules LARGER.app got from the head printed on the Weber DXR25 on 08. and 09.12.2026 (it sagged at the chin and fell in at the crown), in the plug-in too.
- **Overhang Control** (R9, new in Print Tuning, Grasshopper 1 and 2): every wall move is measured against what the layer below printed. From 45 degrees it runs slower, down to 60 % of its layer's speed at 65 degrees and more, and the fan rises per layer in quarters from the machine's own value to full power. Written by Machine G-code and Ginger G-code (`M106`) and by the DXR Generator (`V.P.VAR_fan`, `L fan_sub.nc`). On by itself for pellet machines (Weber DXR25, Ginger One), off for filament printers; choose By the machine, On or Off. The reports say what was changed.
- **Short layers keep their layer time** (R10): a layer that gets short may run below Min Speed, down to 3 mm/s (not the first layer). A layer slowed that far is not slowed again for an overhang. Layers that even so take less than three quarters of their minimum layer time are named in a warning (outputs and Path Check).
- **Follow the surface lays the laps closer where the surface is flat** (R8): no lap steps more than 0.3 x bead width beside the lap below, never closer than half a layer, not on the last small rings of a crown. The part gets more laps there; the amount follows the step (shell law, as before).
- The side step is measured between two neighbouring laps as they lie on the wall, by the flattest tenth of the ring's length. Found on the real head (Rhino 9 slot, new `tests/HeadBench`): the first version worked the step out from the lean of the wall and left the jaw at up to 1.47 mm; now 1.20 to 1.21 mm there seen from above (119 → 131 laps; it measures again on the laps it moved). Beside the closest point in space, as LARGER.app measures, ten laps are still 2 to 5 % over 1.2 mm, and single places at the front of the face step up to 3.6 mm (the field lays two laps a double gap apart there): open.
- `docs/PRINTING_PRINCIPLES.md` section 10 has the rules, with what the plug-in has of R11 (no jumps) and that R12 (the nozzle leaning on a robot) is not built.
- Changed for existing files: on Weber and Ginger a path with steep overhangs or short layers now gets other speeds and fan lines than before; Overhang Control = Off gives the old speeds on overhangs. The new input is the last one of Print Tuning, so saved definitions keep their wires.
- Checked without Rhino by the new `tests/RuleBench` (73 checks: rings that step out, a cone that gets short, a dome; the same cases as LARGER.app's tests). The real head, on the path LARGER.app lays for it: both programs print it at the same speeds (0.4 % apart) and lap times (0.2 s apart); the fan differs at the chin (plug-in 75 %, app 100 % of the way to full, laps 23 to 32), see PRINTING_PRINCIPLES 10.6. **Not checked:** on a Grasshopper canvas (Grasshopper 1 and 2, the new row on Print Tuning, old files), the benches that need a Rhino slot (PathBench, ExportBench), anything printed.

### Added: bevelled nozzles, 45 degrees on a gantry without a robot (09.12.2026)
Asked for: for 45 degree and other angled prints, gantries can also carry a nozzle with a face cut at 45 degrees; then the set-up differs (the head stays vertical) and angled printing works without a robot. It belongs to the nozzle, not the machine.
- **Installed Nozzle** (Print Settings, Grasshopper 1 and 2, the settings table) has new choices at the end of the list: every flat size "bevelled 45 / 30 / 15 / 60 degrees". Old files keep their choice (new entries are appended). The face looks towards -Y, the way Slice leans its layers with `Angle` (Plane unturned).
- The machine's standard nozzle can be bevelled in its `.machine` file: `nozzle tip = 45`, and where its face looks: `nozzle tip direction = -Y` (or `+X`, `+Y`, `-X`, or degrees about Z). An Installed Nozzle chosen in Print Settings wins. New example `EXAMPLE FILES/Machines/Demo Gantry Bevelled Nozzle.machine` (test set-up, no such nozzle printed yet).
- Installed Nozzle offers 45, 30, 15 and 60 degrees for testing; any angle under 90 goes through `nozzle tip`.
- The bevel is stored with the nozzle (`PrintSettings.NozzleTip`, -1 = not chosen, then the machine's nozzle counts). For another direction than -Y the warning says how far to turn the Slice Plane about Z. Machine G-code then expects layers that lean by the bevel (plus a `nozzle angle` of the machine, if it has one: a tilted nozzle with a bevelled face adds up) and gives UNUSUAL for others, with the angle to slice at. The collision zone round the tip still runs along the nozzle body (vertical on a gantry), as the head really stands.
- On a robot a bevelled nozzle gives a warning: Robot Program holds the tool square to the layer and does not yet turn it back by the bevel.
- **Not checked:** Grasshopper on a canvas, LARGER.app (has no bevel yet and refuses the two new keys), anything printed. The bead on a bevelled face (width, how it presses) is unmeasured; the bead range is that of a flat nozzle (decided 09.12.).

### Added: Demo Portal 45, a large portal with its nozzle fixed at 45 degrees (09.12.2026)
Asked for: the portal from the photos (floor rails, two double towers with blue plates, a print beam, a head), rebuilt as a large demo gantry with a 45 degree nozzle, to try the 5.8 m boat. It should match the style of the existing models, and Printer Simulation and the animation should work.
- New example machine `EXAMPLE FILES/Machines/Demo Portal 45.machine` with its model `Demo Portal 45.3dm` (made by `tools/portal45_model.csx`; README next to it). The print floor is 4500 x 10000 mm and the build height 2800 mm. All sizes are estimates.
- `axes` takes a portal on floor rails: `X head, Y gantry, Z beam` (or `X gantry, Y head, Z beam`). The whole portal travels on its rails, the print beam rides up it in Z, and the head runs along the beam. The Printer Simulation poses need no change.
- New key `nozzle angle` (degrees from vertical). Machine G-code expects layers that lean by that angle (Slice Angle the same) and gives UNUSUAL for others. The collision check measures the zone round the tip along the leaning nozzle.
- LARGER.app (branch `portal-demo`): Demo Portal 45 built in, with its model moving in its groups, the same axes and key, and the same checks.
- Checked in a Rhino 8 slot (build loaded beside the installed package): see the README. **Not checked:** Grasshopper on a canvas (the core was called directly), Grasshopper 2, anything printed.

### One .machine file for the plug-in and LARGER.app (09.12.2026)
- The keys of LARGER.app (`elephant foot`, `elephant foot layers`, `stop time`, `tools`) are no longer an error in the plug-in: they are kept and written back unchanged. A key nobody knows stays an error (a typo must not drop a value without a word).

### Changed: the seam goes to the best place by itself (09.12.2026)
Asked for: the seam and the start point can be set by hand; automatically the best place is chosen.
- **Continuous Path** has a new Seam Mode **3 = Automatic (best)**, now the default on new components (Grasshopper 1 and 2) and in the Quick Start: a `Seam` point or curve wins; without one the seam goes into an inner corner of the outer wall, where it shows least (else the sharpest outer corner), followed from layer to layer without a travel move; a part without corners keeps the seam where the first layer starts. Saved definitions keep the mode they were saved with.
- The same choice in LARGER.app (branch naht-steuern): a visible Seam field with Automatic, own point and "Pick on the part".

### New: Formwork - Box (09.12.2026)
Asked for: the Python script "Schalungen Skript" of the Zünd folder as a module; archive the old outlier files.
- **Formwork - Box** (Formwork tab, Grasshopper 1 and 2): an open formwork box of five boards from its inner size (Length, Width, Height) and board Thickness. The bottom lies under everything, the two long sides run over the full length, front and back stand between them (as the script). Gives the boards built and laid flat (largest first, with room for the dimensions), dimension lines and texts, a bill of materials and CSV rows that fit `Formwork - Export`. With Export: a folder of its own with the cut sheet (PDF, page 1 the flat layout to scale with dimensions, page 2 the bill of materials) and the CSV. The PDF is written without a library, as by the script. Logic in `Toolpaths/FormworkBox.cs`, checked by CoreBench.
- Changed from the script: Length and Width were wired the wrong way round in the file; the list's fourth column repeated the thickness as "height"; no school footer; one PDF with two pages instead of two files; the files go next to the Rhino file when Folder is empty (as Formwork - Export).
- Archived (`EXAMPLE FILES/99 - ARCHIVE`): `LARGERSlicerDXRConverter.gh` (+ `.3dm`, was in `Plugin Installation Files`: the old V1 surface slicer, broken wires) and `Schalungen Skript.gh`. The owner's corrected V1 file is moved there locally (not in the repository). Its ideas are a wish list in FEATURES.md.
- House definition V2 builder: the Information panel of 03 says factor 1.0 (it said 1.128 while the slider stood on 1.0); the .gh follows at the next build of the examples.

### Changed: the machines of the house are data (audit step 2, 09.12.2026)
Asked for: Weber factor 1.0; Ginger and Weber as .machine files.
- **Weber DXR25: factor 1.0** everywhere (decided 09.12.2026 from the print of 30.11.2026: 1.0 gave the cleanest wall, 1.128 and 1.258 bulged). DECISIONS, the robot cell template, docs, the factor fields on the start pages and Reshape Code's fallback said 1.128.
- **Ginger One (Marlin), Ginger One (Klipper) and the plain G-code machine are built-in `.machine` files** (`Resources/Machines/00`–`02`) instead of C# code; their values and comments moved into the files unchanged. New keys for it: `first layer min` (the same name and meaning as in LARGER.app; `min first layer`, the name for a few hours, is still read) (Path Check warns below it; was "is it the Ginger"), `extrusion unit`, `built-in model`, `thumbnail = no`.
- **New built-in robot cell `Weber DXR25 (FH Muenster)`** (`24 …machine`, last so that Machine's choice numbers stay): KR120 R2700-2, cell FH Muenster, AE20, factor 1.0, stop and go 0.3 s / 200 mm³. Robot Cell > Machine takes its name.
- The Machine Profile presets Weber DXR25 and Ginger One read their values from these files (one place for each number).
- **The extrusion values of a robot cell's `.machine` now reach Robot Program** (audit finding 4): the cell carries the profile, Robot Program writes XE with it and says so in its report.
- `tool = AE20 Extruder` in a `.machine` works without a `.tool` file next to it (the AE20 is built in).
- Docs: EXAMPLES says what `LARGERSlicerDXRConverter.gh` and `Schalungen Skript.gh` really are.

### Changed: no silent defaults on a wrong or empty input (audit 09.12.2026)
- A component that gets something of another type at an input (a Toolpath at Settings, for example) now warns: "… got …, which it does not take. It is ignored and the defaults are used." Before, it quietly worked with the defaults (5 mm / 2 mm). Grasshopper 1 and 2; inputs that take several types on purpose (Robot Cell, Robot Program, DXR Generator) stay quiet.
- Machine G-code, Export, Plate Layout, Plate Sequence and Printer Simulation say which machine they use when Machine is empty: "No Machine connected: Ginger One (Marlin) is used."
- Removed seven helper classes no component used (`Utils/` ArcWelder, EulerPath, EulerTransformation, Graph, SelfIntersection; ContourZigzag and FermatSpiral moved to `tests/PathBench/Helpers`, the only place that measured them).
- New `tests/CoreBench`: checks of the core that run without Rhino (machine and tool files read and write back the same, every .machine key documented, house values agree, German texts). It found that `[start short]` gained an empty line every time a machine was saved (Bambu P1S, P1P, X1C): fixed.
- `AE20 Extruder.tool`: its comment named a Preset input that Robot Tool does not have.
- Docs brought up to date: ARCHITECTURE (tab and group order, the second exception to "no Grasshopper types in the core"), FEATURES (released = 2.0.20), OWN_MACHINES (keys extruder lag, screw pull, max screw pull, clearance radius/height, head, [start short]; the list of templates), EXAMPLES (files that were missing; which files are not built from LARGER components). Audit: `docs/AUDIT-2026-12-09-MODULARITAET.md`.
### Changed: Material explains what it sets; nozzle warnings give their reason (09.12.2026)
Asked for: say on the canvas what the material choice is for (temperature, maybe an extrusion value) and that it can still be changed on the machine; give the nozzle warnings a real reason; warn in orange, never lock, because people want to try unusual things.
- Checked: the **Material** component sets start temperatures, drying and density (weight only). It does **not** change the extrusion: its `Factor` is only kept with the material and goes nowhere by itself (the extrusion takes the factor of Machine Profile, Machine or the Weber DXR P1). The filament `Material` on **Machine** sets nozzle and bed temperature, fan, density and AMS flush values, also no extrusion value.
- **Material** (GH1 and GH2): the description, the `Factor` input and the `Temperatures` output now say this; `Temperatures` ends with four lines (`TemperatureControl.WhatTheMaterialSets`, one source for both plug-ins): what the material sets, temperatures are start values that can be changed on the machine at any time (also during the print, with what to look for), where the factor has to go, what density is for. **Machine**: the `Material` tooltip says the printer can still change the temperatures and that the amount of material is Extrusion Factor.
- **Nozzle warnings** (`Nozzles.Check`: Print Settings, Slice, the settings table; GH1 and GH2) now give the reason: layer above 80 % of the nozzle (the strand is laid on instead of pressed: narrow contact, weak bond, grooves, rolls off in curves, real width differs), below a quarter (pressure rises, screw can stall or slip, the nozzle scrapes the layer below), bead too wide (only the flat face shapes the bead; beyond it the melt runs free) or too narrow (strand pulled thin, tears, the face drags over the neighbours). Each ends with "Only a warning: nothing is locked. To try it on purpose, print a test piece first." The same reasons in short in the machine nozzle check (`UNUSUAL on …`), Design Rules and the desktop G-code scale check. All stay warnings (orange); nothing became an error.
- **One rule table for every nozzle** (`Toolpaths/BeadRules.cs`, asked for: "allgemeingültig, als System"): the five rules between nozzle, bead width and layer height (BR-01 layer ≤ 80 % of the nozzle, BR-02 ≥ a quarter, BR-03/04 bead range by nozzle shape, BR-05 layer ≤ 60 % of the bead, also without a nozzle) with their limits, reasons and advice in one place. `Nozzles.Check`, the settings table (Print Settings), Machine G-code, Design Rules and the desktop G-code check take them from there instead of keeping their own texts and limits. Each warning has one line per part (found, why, what instead, only a warning). New nozzle shape `Filament` (lines up to 2 x the nozzle, as Bambu Studio): the desktop check used its own 0.9-2.0 x range before, now the table's 0.7-2.0 x. Limits otherwise unchanged; SettingsBench records the new BR-05 text as a deliberate change. Table in `docs/PRINTING_PRINCIPLES.md` section 5.
- **Design Rules**: its warning bubble showed only "See Report." since its lines start with "CHECK THE"; it now shows the line itself.
- German in `Text/de.tsv`; the German bead warnings no longer show the English "a flat"/"a pointed" in the middle of the sentence.

### Changed: Infill Sketch is its own component again (08.12.2026)
Asked for: drawing the infill by hand is an important feature of its own and should not be hidden in a row of Infill Ribs.
- **Infill Sketch** is back on the Slicer tab (Walls group, next to Infill Ribs; Grasshopper 1 and 2), with the same GUID, inputs and results as before, so files from before 2.0.5 and from 2.0.5 to 2.0.20 open unchanged. Draw curves over the part in top view and connect them to `Sketch`: every curve that runs from wall to wall becomes a rib that follows it, two fused beads in the one wall line; `Meet` makes two ribs, one from each wall, that meet on the curve with the joint changing sides every layer (`Stagger`). Curves that cross an earlier one are left out with a warning.
- `Infill Ribs` still takes drawn curves at `Locations` (for evenly spaced ribs and drawn ones together).
- LARGER.app gets the same as *Drawn infill* (branch `infill-zeichnen` there): the same rib rules, drawn in the top view of the app.
- Checked in a Rhino 9 slot (fresh build loaded beside the installed 2.0.20, Grasshopper 1, document in memory): Infill Sketch is on the tab (quarternary, next to Infill Ribs); Slice → Walls → Infill Sketch on a box 200 x 120 x 20 mm with two lines and Meet on gives 40 ribs in 10 layers (two per line and layer); a third line that crosses the first is left out with the warning. **Not checked:** Grasshopper 2 (built only), the visible canvas.
### Added: cavities without drawing walls or mid-surfaces (Cavity Rooms, Cavities, Quick Start example 12; 08.12.2026)
Asked for: students find it very hard to model a correct file with cavities in a double-curved part, because the mid-surfaces of the walls are hard to draw there. The parts should not have to be drawn by hand.
- New component **Cavity Rooms** (Slicer tab): makes the rooms (closed meshes) for a part, no drawing needed. `Layout` = Grid (a 3D grid of rooms filling the part, `Staggered` moves every second level by half a step), Along curves, At points, Channels (round tubes along curves). `Shape` = Diamond (pointed roof and floor, 50° faces), Drop (round with a pointed roof), Sphere, Box. `Size`, `Rib` (empty = two bead widths, the space between two rooms, measured at the closest point of any two shapes, not only along the grid), `Skin` (how deep inside the part a room must lie), `Whole Rooms` (only rooms that lie whole inside).
- New component **Cavities** (Slicer tab, between Slice and Walls): cuts the rooms out of every layer, as flat 2D sections: no mid-surfaces, no offset surfaces. It keeps the outside skin `Min Wall` thick (empty = two bead widths) to the side and to the bottom and top. With `Self-Supporting` every ceiling is raised to a pointed roof no flatter than `Overhang` (45°); where the minimum wall stops it, the cavity below is filled from below so that every layer stands on the one below. `Max Wall` hollows out material thicker than that as well, so the part is a shell with ribs everywhere. Holes narrower than a bead, hairlines of material and islands smaller than three beads (needles under the tip of a roof) are closed. Gives the layers on (Walls puts its walls round every cavity), the cavity outlines and a report in plain sentences.
- **Continuous Path** now also joins contours that lie side by side inside a common contour (two cavities next to each other), with the same bridge of two lines one bead spacing apart that it used for a contour inside another. Before, every second cavity in a layer cost a travel move.
- New **Quick Start example 12 "Cavities in a Curved Part"**: a double-curved pebble 420 mm high (`DemoParts.Pebble`), Cavity Rooms (diamond grid, 90 mm), Slice, Cavities (Max Wall 20), Walls (3), Bottom Fill (5 bottom, 5 top), Continuous Path, Start and End, Path Check, all wired.
- Core: `Toolpaths/Cavities.cs` (`Cavities.Apply`, `CavityRooms`), `SliceEngine.Sections` (sections of any mesh at given heights in the flat space of the layers), `PathEngine.Bridge`. German texts in `Text/de.tsv`. Docs: `docs/MODELLING.md` / `.de.md` section 3, `docs/FEATURES.md`. Bench: `tests/CavityBench`.
- Checked in a Rhino 9 slot (build loaded beside the installed package): the core on the pebble with diamond rooms, a self-supporting box grid, a free blob and a pure shell (Max Wall only), layers and a section drawn and looked at. Diamond grid: 70 rooms, 200 of 210 layers with a cavity, 54 % of the material out, cavities in 10 s; the section shows a diamond lattice under an even skin. Example 12 as real GH1 components in a Grasshopper document (solved without the canvas): every component without an error, Path Check "Unusual" with 21 crossings.
- Known, not solved: the diamond example still has about 17 travel moves per layer (contours between rooms that have no free way to the next one) and Path Check reports double material where the walls of two rooms meet in a thin rib and long unsupported stretches at the roofs; Cavities on a part of 210 layers takes about 10 s. Not checked: the canvas (icons are still missing: the default icon shows), Grasshopper 2 (no components yet), a print.
### Added: Reshape Path bends surfaces too (input and output Surfaces; 08.12.2026)
Asked for: from a mid surface model, quickly get the non-planar model that belongs to a reshaped path, for the next analysis (planar against non-planar with the same part).
- **Reshape Path** (GH1 and GH2) has a new input `Surfaces` (surfaces or Breps, optional) and a new output `Surfaces`. Every face is bent with the same height map as the path (`ShapeMap.Z`, the same material scaling and limits), one surface per face in the order given, so the part ids of a shell model stay. The control points are moved so the surface follows the map at their Greville points; only if the surface is more than 1 mm off does it get more knots (a knot in the middle of every span, up to three times), and the report says how many. Trimmed faces come out as their whole untrimmed surface (report line).
- Core: `ShapeMap.Bend`, `ShapeMap.BendFaces` in `Toolpaths/PathReshape.cs`. German texts in `Text/de.tsv`.
- Checked in a Rhino 9 slot (build loaded beside the installed package) with a mid surface model of 19 untrimmed faces, 1000 x 260 x 58 mm, 8 mm bead, 2 mm layers, Shape Field mode 3 (factor 1.5 at one end, 1.0 at the other), variant 0: 19 surfaces out in the same order and at the same places in plan, heights 58 mm to 70 mm and 47 mm like the path; no knots added, largest distance to the bent part 0.99 mm (at the foot, where the first layer stays flat). The reshaped wall path lies on the bent surfaces as the flat path lies on the flat ones (median 0.2 mm, 99 % 3.7 mm, at most 6.2 mm on the two inclined walls; travel and skirt left out). With 0.1 mm instead of 1 mm the same model got 1106 more knots (walls from 4 x 43 to 11 x 190 control points), so 1 mm is the limit.
- Not checked: the Grasshopper 2 component on a canvas (it compiles); the German texts on the canvas; the bent surfaces in a structural analysis.
### Added: Mid Surfaces, a print path back to NURBS mid surfaces with thickness (08.12.2026)
Asked for: the infill (and walls) as NURBS mid surfaces, to do the structural calculation on them.
- New component **Mid Surfaces** (Slicer tab; Grasshopper 1 next to Continuous Model, Grasshopper 2 in the Layers group). Inputs: `Toolpath`, `Tolerance` (0.5 mm), `Corner Angle` (35 degrees), `Webs`, `Touch` (1.25 bead widths), `Thickness From` (bead width / same volume / narrowest place), `Print Plane`, `Use Plane`. Outputs: `Surfaces`, `Thickness` (mm per surface), `Kind` (wall or web), `Joints`, `Touch A`, `Touch B`, `Bodies` (each surface thickened to both sides), `Info`. Runs in the background.
- How: the walls of every layer are joined to loops and followed from layer to layer (a spiral is levelled), split at corners and where infill webs touch them; free pieces of infill between two touching places become webs. Every piece is fitted as one B-spline surface with the fewest control points within Tolerance; all surfaces share the same knots over the height, so common edges are the same curve.
- Core: `LARGERslicer/Toolpaths/MidSurfaces.cs` (the model) and `MidSurfacesMake.cs` (outputs and texts for both components); components `Components/Slicer/MidSurfacesComponent.cs` and `LARGERslicer.GH2/MidSurfacesComponent.cs`; icon `SlicerMidSurfacesIcon`; German texts in de.tsv.
- Checked in a Rhino 9 slot: a 200 x 120 mm box path with one infill web (30 layers, 6 mm bead) gives 6 wall surfaces and 1 web, 8 joints, thickness 6 mm, bodies 273 cm3 (= area x thickness); the use plane stands it upright. An oval path with a wavy outline: 4 surfaces, fit 0.41 mm. Grasshopper 1 component in an in-memory document, English and German messages.
- Not checked: the canvas by hand, Grasshopper 2 (built, not run), real paths from Slice and Continuous Path with dense infill.

### Added: Continuous Model, separate surfaces joined into one Continuous Toolpath Model (08.12.2026)
Asked for: a component that joins different surfaces (skin, inner walls, also SubDs) into a model that one continuous toolpath can follow.
- New component **Continuous Model** (Slicer tab; Grasshopper 1 next to Offset Along Normals, Grasshopper 2 in the Layers group beside Model Check). Inputs: `Skin` (closed tube open at top and bottom, or an open facade; surfaces, Breps, SubDs), `Ribs` (inner walls as centre surfaces), `Bead Width` (0 = Settings), `Fold` (0.85 bead widths), `End Gap` (1 bead width), `Round` (0.3 bead widths). Outputs: `Model` (one polysurface for Slice), `Rib Bodies`, `Section` (the middle layer), `Problems`, `Info`.
- How: the room on the rib side of the skin becomes a body (the capped inside of a closed skin, the outside around it, or a slab beside an open skin); every rib is extended through the skin and the caps and thickened along its normals to the fold width (`NormalOffset.Thicken`), then taken out of that body. The faces that lie on the skin or on a rib body are the new centre surface. Which rib end touches the skin or another rib is a small graph: an end that would close a loop (rib from skin to skin, a cell) is pulled back by End Gap (plus half a fold when it meets a rib), so the model stays one line. Crossing ribs are split at the crossing; a rib drawn through the skin counts as touching it. Corners of the folds are filleted where Rhino can; else they stay sharp and Round Corners rounds the path later. Finally the model is cut at 7 heights and the pieces per layer are counted.
- Core: `LARGERslicer/Toolpaths/ContinuousModel.cs` (texts of both components as constants there); components `Components/Slicer/ContinuousModelComponent.cs` and `LARGERslicer.GH2/ContinuousModelComponent.cs`; icon `SlicerContinuousModelIcon`; German texts in `Text/de.tsv`; `docs/MODELLING(.de).md` has a section on it.
- Checked in a Rhino 9 slot (build loaded beside the installed package) on 9 test models, 5 mm bead: a box with two ribs from the front wall, plus a rib from wall to wall (pulled back at the back), a rib on a rib (tree), a ring of three ribs (cell, opened), an open curved facade with three ribs behind it, a SubD tube with three radial ribs drawn through it, a leaning curved (lofted) rib, two crossing ribs (X) and a 2 x 3 grid of ribs (6 crossings, 11 ends pulled back): every model is one line in all 7 tested layers; the middle sections drawn and looked at. A rib that touches nothing is left out with a warning. The Grasshopper 1 component in a Grasshopper document in memory (Brep and SubD skin, Bead Width from Settings, no ribs). German texts through `Lang.Msg`.
- Also fixed in Offset Along Normals (not released): a single trimmed Brep face lost its trims (it was taken as a plain surface).
- Not checked: the model sliced with Slice and Model Check in Grasshopper (only Rhino's own sections), a print, the canvas by hand, Grasshopper 2 (built, not run); ribs on both sides of one skin (only the side with more ribs is folded, with a warning); polysurface ribs are used as drawn (not extended or pulled back).

### Added: Offset Along Normals (08.12.2026)
Asked for: an offset of surfaces in every direction, square to the surface (along its normals), not only in X, Y or Z, for modelling.
- New component **Offset Along Normals** (Slicer tab; Grasshopper 1 next to Fit to Machine, Grasshopper 2 in the Layers group). Inputs: `Geometry` (surfaces, Breps, SubDs, meshes, open or closed), `Distance` (one or several values, plus = along the normals, minus = against them), `Side` (along the normals / against the normals / both sides), `Solid` (the room between surface and offset becomes a closed body; Both sides: between the two offsets, the surface in the middle), `Corners` (sharp: Brep faces are extended until they meet, a box stays a box; round: rolled around the edge as Rhino's plain offset). Outputs: `Offset` (one branch per part, one item per distance), `Normals` (short lines that show which way "along the normals" points), `Info`.
- Surfaces and Breps stay NURBS (`Brep.CreateOffsetBrep`, face by face as a fallback), SubDs stay SubDs (`SubD.Offset`), meshes stay meshes (`Mesh.Offset`). A closed part with Solid becomes a hollow shell built from the two sharp offsets (Rhino's own solid offset rounds every edge of a closed part). Every surface offset is measured afterwards (points on it must lie the distance away, on the asked side); one that folds through a bend tighter than the distance is left out with a warning instead of coming back wrong.
- Core: `LARGERslicer/Toolpaths/NormalOffset.cs`; components `Components/Slicer/NormalOffsetComponent.cs` (GH1) and `LARGERslicer.GH2/NormalOffsetComponent.cs` (GH2); icon `SlicerNormalOffsetIcon` (generate_icons.py); German texts in `Text/de.tsv`.
- Checked in a Rhino 9 slot (build loaded beside the installed package): a doubly curved surface offset by 10 mm lies 9.997 to 10.001 mm from it, on the normal side at 81 of 81 points; against, two distances, both sides; Solid volume = area x thickness (1.001, both sides 1.0000); a box +5 / -5 with sharp corners stays 6 faces (round: 26), its hollow shells 331 000 / 271 000 / 602 000 mm3 as calculated; an open box, a plate with a hole (trimmed), a capped cylinder (volume within 2 mm3), a sphere (-20: radius 80, shell volume exact), a mesh (closed, volume ratio 1.02 to 1.03 on a coarse mesh), a SubD; a cylinder of radius 5 offset by -10 is refused with a warning (before the check it came back as a wrong surface); 0 and text inputs give plain warnings. The Grasshopper 1 component in a Grasshopper document in memory with a Brep, a surface and a mesh and two distances, all Side, Solid and Corners settings: one branch per part, the right counts and types, no warnings.
- Not checked: the component on a real canvas (value lists, the drawn Normals), Grasshopper 2 (built, not run), the German texts on the canvas (only the table), variable distances (one distance per point) are not offered yet.

## [2.0.20] - 2026-12-08

### Added: print the infill without the wall (Split Infill, Join Paths, Quick Start example 11; 08.12.2026)
Asked for: the infill is always spliced into the wall line; it should also be possible to print the infill alone, and to print wall and infill as two separate paths.
- New component **Split Infill** (Slicer tab, Walls group; GH1 and GH2): takes the Layers of an infill component (Infill Ribs, Cells, Wave, Chambers) and gives them back twice: `Infill` holds only the infill, `Walls` only the plain walls (with bottom and top fill). Each goes into its own `Continuous Path`. What is wall and what is infill is told from the plain walls Slice and Walls keep with every layer (`SliceLayer.Reference`), the same test Continuous Path uses.
- Every infill piece has two open ends where it met the wall. `Wall Gap` sets how far before the wall line they stop: empty = one bead spacing (the infill lies beside the wall bead), 0 = up to the wall line. `Ends` = Closed joins the two ends by a short link along the wall, where they lie no more than 2.5 bead spacings apart; pieces that stay open are counted in `Info`.
- New component **Join Paths** (Slicer tab, Toolpaths group; GH1 and GH2): several toolpaths become one, layer by layer in the order of the list (wall first, then infill), with a lifted travel at every change (`Lift`, 0 = one layer height). It uses the code of Plate Sequence "together" (`PlateSequence.JoinTogether`).
- New **Quick Start example 11 "Infill without the Wall"** (GH1 and GH2): a block 200 x 140 x 30 mm with honeycomb cells, Split Infill, then two rows: the infill alone as its own file, and wall and infill joined by Join Paths as one file.
- Core: `LARGERslicer/Toolpaths/InfillSplit.cs` (`PathEngine.SplitInfill`, `PathEngine.JoinPaths`); `PathEngine` is now a partial class. German texts in `Text/de.tsv`, three new icons.
- Checked in a Rhino 9 slot (build loaded beside the installed package): the core on a hull and on a plate with an opening with ribs, cells, grid, wave, truss and chambers, open and closed: cells, grid, wave, truss and chambers give one piece per layer on the hull (two on the plate), 0 travels inside a layer, Path Check without crossings; ribs give one piece per rib with a travel between them. Example 11 on real GH1 components in a Grasshopper document: 15 infill pieces in 15 layers, infill path 31.3 m with 0 travels, both Path Checks OK, both Machine G-code components give a file; the joined path has 28 changes between wall and infill (30 travels, 3.1 m). Layout of the single example and of the overview drawn and looked at.
- Not checked: the Grasshopper 2 components and the Grasshopper 2 example on a canvas (they compile); the German texts on the canvas (only the table: every new text has its row); nothing printed. Known: every change between wall and infill is a travel of about 100 mm in the example, the two seams are not placed next to each other yet.

### Fixed: multi-axis layers end flat on the open end of the part (Guide Mode 5, 08.12.2026)
Seen in Quick Start example 3 (the bent tube on the robot): at the top end the path showed small teeth on the back. The last 6 layers were not rings but open arcs, each shorter than the one before (341, 281, 232, 184, 132, 54 mm), printed back and forth; their turns stacked up into the teeth. Cause: the axis Slice finds in the part (Guide Mode 5, `AutoGuide.Trace`) swings slowly on purpose, so that one rough section does not throw it off. In a bend it therefore runs a little behind, and it stops when its plane runs out of the part. On the demo tube it ended 8 mm before the end, tilted 62 to 64 degrees where the tube ends at 66 degrees. The layers beyond were not parallel to the end edge and cut only part of the ring.
- **The axis now ends on an open, flat end of the part** (`AutoGuide.ToOpenEnd`): a closed loop of open edges that is flat, roughly square to the axis end (within 30 degrees) and near it. The axis ends in the middle of that edge, square to it, joined by one smooth bend (a cubic Bezier over about one tube radius), so that its tightest bend stays as before (207 instead of 212 mm on the demo tube; the layer step follows the tightest bend). The edge the part stands on is never chosen. Slice says so: "... it ends square to the open end of the part (66° tilted), so the last layer lies on that edge." (German in `de.tsv`). A guide drawn by hand is not touched.
- Checked in a Rhino 8 slot with the demo tube of example 3 (build loaded beside the installed package, Slice, Walls, Continuous Path, Round Corners, Start and End, Path Check in a Grasshopper document, 5 mm bead, 2 mm layers): before 171 layers with 6 open, now 168 layers, all closed rings of 440 mm, Path Check OK; the end drawn and looked at. Side effect: with no open contour left, Walls no longer takes the tube for a surface and puts the bead inside it (Position *Inside*, as on any open straight tube) instead of centred; *Centred* at Position gives the old place. - **Quick Start example 3** (GH1 and GH2) sets Walls *Position* to *Centred on the geometry*: the demo tube is a surface without thickness, and before this fix only its broken end layers (open contours) made Walls centre the bead on it; with all rings closed it would lie inside. Now the switch says it. Checked in Rhino 9: GH1 (all of Quick Start built, example 3 solved: 168 layers, "1 wall, centred", Path Check OK, no warning) and GH2 (example 3: Position 1, "1 wall, centred", Path Check and Robot Program OK). The other examples keep their Position.
- **Quick Start example 3** (GH1 and GH2) says it in its "How it works" note: Slice ends the axis square on the open end of the part, so the last layer lies flat on that edge. `docs/EXAMPLES.md` likewise. No example file uses Guide Mode 5 (all files in EXAMPLE FILES and SETUP read, the archive left out), so none needed a change. LARGER.app has no automatic axis: its branch demo brings the drawn axis, which ends on the open end at 66 degrees (CLI `larger demo:branch`: 166 layers, no travel inside the print, printable), so nothing changes there.
- Grasshopper 2, checked in Rhino 9: Quick Start example 3 of the new build (in a Grasshopper 2 document without the editor) solves without an error: Slice 168 layers, 0 open, with the new remark; Walls "1 wall, inside"; Start and End 27378 points; Path Check OK with the same report as in Grasshopper 1; Robot Program reaches every point. Not checked: parts with a closed (capped) end (unchanged: no open edge), a part whose end is not flat (unchanged), the robot program, a print.

### Added: Model Check for surfaces modelled as the middle of the bead (08.12.2026)
Asked for a student facade module (ModellV3) that could not be sliced as one line: students should see quickly what they modelled wrong.
- New component **Model Check** (Slicer tab, beside Slice; GH1 and GH2): takes the Layers (or Contours) of Slice of an open surface and says what keeps the bead from being one continuous line, the same rules as the LARGER app: surfaces that cross (X), a surface that ends on another without a gap (T), surfaces closer than 0.8 bead widths centre to centre (two beads that fuse side by side lie 0.8 to 0.9 apart), more than one piece in a layer, and small holes. Each finding with its places (X Y Z range) and the fix in plain words, red marks with labels in the viewport, the points per kind as outputs.
- **Close Holes** bridges holes up to Hole Size in the Curves output with a dent of 0.4 bead widths towards the inside, the mark to drill at afterwards.
- The report and the new guide [docs/MODELLING.md](../docs/MODELLING.md) (German: MODELLING.de.md) explain the two ways to model: outer skin model (closed solid, Walls lays the beads inside) and centre surface model (the surface is the toolpath), offset by 0.8 to 0.9 bead widths for two walls (from 2 bead widths the beads stay separate), and the `_Cap` test.
- Student module (500 x 245 x 800 mm, 400 layers): 2 T places, up to 9 pieces in 10 layers, 12 small holes; the LARGER app finds the same pieces and T places on it.

### Added: PLA pellets from NatureWorks as a built-in material (08.12.2026)
- **Material** (GH1 and GH2) has a fourth built-in material, "PLA pellets (NatureWorks)", with the start values of the Ginger One handbook: zone 1 220, zone 2 210, zone 3 205 °C, zone 3 is the nozzle. Its note gives the rest of the handbook recipe: mixer 93/7 % with a lubricant (Gleitmittel), no drying, fans on after the first 4 layers at 60-100 %, heated bed (no temperature given). The density is the typical value for PLA. Not printed with these values yet.
- Your own materials from Documents/LARGER/Materials now start at number 4 instead of 3 in the Material input.

### Changed: the path keeps its way at every hand-over (bottom fill, brim → wall) (08.12.2026)
Asked on the vase: after the bottom fill the nozzle turned straight back at the edge, ran over the line it had just laid and then started the wall the other way round.
- **A wall reached from a bottom or top fill now runs round the way the fill ended** (a fill that ends clockwise goes on into a clockwise wall), and the wall layers after it and the spiral keep that way, so no layer change turns back. Until now every wall was laid counter-clockwise, whatever came before.
- **After a solid fill that ends at the wall, the next layer starts with its wall** and lays its own fill after the lap: before, it climbed onto the end of the fill and ran the last line straight back, onto beads still soft. A contour (spiral) fill that ends inside goes on into the next fill as before.
- Skirt and brim already ran the way the part starts; with the turned walls they follow too.
- Layers with infill or support keep the sliced way. Rule written down in docs/DECISIONS.md ("keep the way").
- Checked in a console bench with hand-made layers (36 cases: vase, cylinder, box, L-shape; auto, zigzag, contour and growth bottoms; 1-3 bottom layers, top layers with grid, brim, spiral): turns of more than 120 degrees at hand-overs 198 → 163, the bottom-to-wall reversal gone everywhere, no new crossings, Path Check unchanged, travels the same or fewer. Not checked: Grasshopper canvas (the Rhino 9 test slot was blocked), a real print.

### Added: Fit to Machine finds the placement for angled (45 degree) printing (08.12.2026)
Asked with the UNIKAT railing parts (complex panels, to be printed at 45 degrees on a robot): the software should find by itself how a part must lie on the plate.
- **Fit to Machine** has two new inputs at the end, **Plane** and **Angle**, meaning the same as on Slice (old files keep working: Angle 0 = flat as before). With an angle, *Stand On = Auto* picks the face the part stands on AND its turn about Z, since leaning layers lean one way only: every face it can stand on is tried in 5 degree steps (`PlacementEngine.Angled`). Ranked by the share of the surface that hangs over the leaning layer before it by more than 45 degrees, then a footing (counted only up to 2 % of the surface: the first leaning layers are strips anyway), then how far the down-facing faces lean, then the fewest layers. With a given scale the best way that fits the bed is taken; with Auto scale, of the nearly equal ways the one that fits largest. A turn given by hand is kept (only the face is chosen), a face chosen by hand gets the best turn. Info says what was taken, how much would hang over with flat layers, and lists up to five clearly different next best ways; a warning when even the best way leaves more than 2 % hanging over.
- **The placement remembers its layers:** the record on the geometry (`LARGER.placement`) carries the build direction, the file header says "for layers leaning 45 deg", and **Slice and Easy Slicer warn** when they cut other layers than the part was placed for (more than 1 degree apart).
- **Quick Start example 9** (45 degree fixed-axis robot print) puts Fit to Machine with the same Plane and Angle before Slice, in a Build Volume around the spot of the example at 1:1: the demo block stays where it was (it is modelled for these layers), and a part of one's own may lie any way.
- **tests/OrientBench**: reads a folder of STL / 3MF (files of several GB thinned while reading), places every part for 45 degree layers and checks it by really slicing at 45 degrees. Checked in a Rhino 9 slot (build loaded beside the installed package): the demo block (also thrown on its side and turned 37 degrees) and the closed UNIKAT elements come out with 0.0 % of layer area hanging; the railings stand on a long edge with about 0.1 % overhang over the leaning layers (up to 3.4 % with flat layers). Not checked: the railings by slicing (their STLs are open, 60 496 open edges in UNIKATrailings_4), a robot reach check of the chosen way, Grasshopper 2 (no Fit to Machine there yet), a real print.

## [2.0.19] - 2026-12-08

Release check (Rhino 9, Grasshopper 1, the rh9 package installed as the Package Manager does): the LARGER tab shows its ten panels in the order of the work; all 24 example files (EXAMPLE FILES and SETUP, without the archive) open and solve without an error and without a missing component (warnings only where an example shows a check on purpose, and in Weber Robot and Ginger V2 the Ginger output says the part stands beyond its bed). Not checked with this package: Grasshopper 2 at runtime, Rhino 8 and 7, Windows.

### Added: the plug-in says what you see (questions of a student, 08.12.2026)
A student slicing a facade module drawn as one surface asked six questions: why the path starts above the bottom and ends at the top, what the red crosses, the grey and the blue lines are, how the nozzle follows the shape (after removing the guide curve of Example 3), and why Bambu Studio and OrcaSlicer find no layers in a surface. Each answer is now said where the question comes up, in Grasshopper 1 and 2 (shared texts in `Toolpaths/Explain.cs`, German in `de.tsv`).
- **Legend of the viewport** in every "How it works" note of Quick Start (one line: beads terracotta to night blue = path, orange bead = seam, thin orange lines = travel and exit, cross = start, red points = Path Check) and in full in the INSTRUCTIONS note (taller: 880 instead of 640).
- **Path Check labels its points:** red points with a few labels "in the air" or "crossing" (at most six per kind, at least 60 mm or 15 bead widths apart) instead of plain red crosses; selected, they take Grasshopper's selection colour. In Grasshopper 2 Crossings and Unsupported are drawn this way instead of the plain points.
- **Slice says flat or angled:** the text under it reads "N layers / flat" (or "angled") when no guide is used, Info "flat (no guide)". A remark says that Guide Mode 0/1 and Tool Axis only act with a guide when one of them was set without a guide, and which Guide Modes follow the part without one.
- **Slice says where the paths lie:** a remark "Heights: 30 layers; the first path runs 2 mm above the bottom of the part (the nozzle runs on top of each layer, never on the bed); the last path runs 0.7 mm above the top ..." for flat and angled layers. The last path can lie up to half a layer above the top, since the layer count is rounded (unchanged; now said).
- **Walls on a surface without thickness:** a remark that open contours get a bead centred on the surface whatever Position says, and the text under Walls reads "centred (surface)" (it read "inside").
- **Fixed: a part drawn as a surface no longer jumps half a bead in and out.** Where a layer cut the surface all the way round (a ring without the window or a bolt hole) the contour was closed, and Position *Inside* (the default) put the bead half a bead width inside it, while the layers with an opening stayed centred: the wall jumped half a bead width at every change, and Path Check marked the first layers after each jump as in the air (the student's module showed it at the bottom and the top). Now, when open contours stand in at least two layers and 2 % of them (`FillEngine.IsSurfacePart`), the closed loops of the part are centred too, with a remark; *Outside the geometry* still applies to them. Easy Slicer and the Rhino plug-in go through the same Walls. Checked in Rhino 9 on a module like the student's (an S-curved tube 400 x 160 x 1200 mm open at top and bottom, a lens window from 300 to 900 mm, two bolt holes at each end, walls leaning up to 38 degrees, bead 5 mm, layers 2 mm): with 2.0.17 and Inside the path in the closed rings lay 2.33 mm inside the surface and Path Check found 262 points in the air, mostly where the layers change between ring and hole; now 0.26 mm and 56 (the real overhangs at the window and the holes), the same as Centred.
- **Guide input:** "the curve may be any curve in space, bent in any direction: draw the spine of your part from its foot to its top" (Slice and Quick Start example 3, both languages).
- **Path Check, what to try:** after the overhang line a line with the next steps, simplest first: a lower layer or a wider bead (with the layer height that would carry the steepest wall, when it is at least half the set one), tilted layers (Example 5), layers that follow the part (Guide Mode 2 on any printer; with a robot Guide Mode 5, a guide curve or a guide surface). Paths that follow a guide get their own, shorter line.
- **The version is visible:** under the Quick Start title ("Version 2.0.18. Name it when you ask for help"), at the end of the INSTRUCTIONS note and as the last line of every Path Check report.
- **Solid for Slicer** (new, Grasshopper 1 and 2, Slicer tab, Output): a surface without thickness becomes a closed body (Thickness, 0 = two bead widths; Side: centred, side of the normals, other side) and is saved as an ASCII STL (`SOLID_<date>_<name>.stl`, Save STL button). Info says what to do in Bambu Studio, OrcaSlicer, Cura or PrusaSlicer (print normally, not in vase mode) and that the thickness shrinks with a scaled model; when the body stands on a line only (bottom edge leaning or curved) it says to cut it flat about 1 mm up or lay it on its side, since desktop slicers report an empty first layer. A closed body is passed on unchanged. Icon: the one of Desktop Test Print for now.
- **FAQ** `docs/FAQ.md` and `docs/FAQ.de.md`, linked from both READMEs and the handbook.
- Checked in Rhino 9 (Grasshopper 1, documents in memory, the new build loaded beside the installed 2.0.18): an upright doubly curved surface 400 x 599.3 mm, flat layers: 300 layers, first path 2 mm above the bottom, last 0.7 mm above the top (as the remark says), the printed path lies on the surface (mean 0.08 mm, at most 0.7 mm off). A strongly bulging one (300 mm high, 75 degrees): Path Check gives the next steps, 4885 points in the air get 6 labels. Solid for Slicer: closed bodies on all three sides, volume = area x thickness within 0.1 % (centred), STL with 4352 facets; a closed box passes unchanged. Quick Start (all eight and Example 3 alone): legend and version in the notes, no note overlaps anything. German texts checked through `Lang.Msg`. OrcaSlicer 2.5.3 (command line, 0.4 mm nozzle, 0.2 mm layers) slices the STL of the facade at 1:2 to 1003 layers once its foot is flat; as it comes (centred, leaning bottom edge) it stops with "empty first layer", which is why Info now says so. **Not checked:** the labels drawn in a real viewport, Grasshopper 2 (built, not run), Bambu Studio itself.

### Added: 3D cells (Infill Cells: Lean and Zigzag)
- **Infill Cells** (Grasshopper 1 and 2) has two new inputs: **Lean** (degrees, 0 = upright as before) and **Zigzag** (mm, 0 = half the cell size). With Lean the cell walls lean through the part and change their lean every Zigzag height, so the cells brace the part against shear in all directions, still as part of the one continuous wall line. The component reads "Honeycomb 3D" / "Grid 3D".
- Why not gyroid or cubic as on small printers: with 5 mm beads a cell that is born between two layers has no bead below it (about 4 mm beside the nearest one; the limit is half a bead width). Here the pattern bends instead: it stands still at the walls and moves inside, at most 0.45 bead widths per layer (Lean is capped, about 48° for 5 mm beads and 2 mm layers; a remark says so). Every piece must lie on what the layer below printed, otherwise it is left out.
- Checked in Rhino 9 with Slice → Walls → Infill Cells → Continuous Path → Path Check (box 300 × 200 × 60, cylinder Ø 240): Path Check OK, no crossings, no travel, at most a few points 2.6–2.8 mm beside the layer below. At 20° the cells keep almost all their length up to the top; at 35° 5–18 % less cell wall at the top than at the bottom (part cells in the corners drop out); at the 48° cap 25–35 % less. Not yet printed. Upright cells (Lean 0) are unchanged.

### Added: Screen Pattern
- **Screen Pattern** (Grasshopper 1 and 2, Slicer tab): a flat lattice for facade screens, room dividers and wall panels, printed lying, one continuous line per layer. Eight patterns (Lenses, Brick cells, Diamonds graded, Organic ovals, Triangle truss, Leaf relief, Growing cells, Closing relief); every pattern input you connect changes that value. Out come layer curves and planes for Curves to Layers, the walls as surfaces, overlap points and an Info text.
- Every row is a fixed function of its own, nothing is added up from row to row, so the cells keep an even rhythm. Neighbouring rows touch at exactly one bead spacing and never cross. Variation and Pulse are slow waves over the whole panel, not random values per cell; whole cells are fitted across the width.
- Info and warnings name the closest approach, the smallest radius and the steepest lean of a wall (warning above 40 degrees).
- Checked in Rhino 9: all eight patterns keep 4.5 mm closest approach at 5 mm bead and 10 % overlap, no overlaps; in Grasshopper 1 each gives one path of 20 layers without travel. Not yet printed, G-code not checked.
- Four more patterns that work with height: Louvre lenses (rows lean), Twisted fins (the lean turns across the panel), Pillow cells (openings breathe, widest at mid height) and Leaning diamonds. New inputs **Lean** (degrees the rows lean sideways with height), **Twist** (how far the lean turns from the middle to the ends) and **Breathe** (how much the openings swell towards mid height).
- With **Border** on, every layer is one closed line, all layers alike, starting at the lower left: ready for vase mode.
- New output **Body**: a closed solid per run of equal layers, made so that any slicer in vase mode (spiral) prints exactly the computed line. The loop is offset by half of (bead spacing minus a 0.1 mm slit), so lines lying side by side stay apart in the body and fuse in print. Info gives the line width, layer height and flow ratio to set in the slicer; output **Slits** marks the places where lines lie side by side. If the loop comes closer to itself than the bead spacing, the line width is reduced and a warning says so.
- Checked: all twelve patterns sliced from the Body in Bambu Studio, OrcaSlicer and CuraEngine in vase mode: one spiral each, the printed line lies on average 0.002 to 0.009 mm from the computed one (at 1:10 scale), 99 % within 0.1 mm. Grasshopper 1 in Rhino 9: all twelve give closed solids without warnings. Not yet printed.

### Fixed: "Could not load file or assembly 'Clipper2Lib' … Operation is not supported"
- **The plug-in binds its own Clipper2Lib while it loads** (Grasshopper 1 and 2, Rhino commands). Before, the first slice asked the runtime for Clipper2Lib and could be handed any copy already loaded in Rhino; a copy in an unloadable load context (a test bench run in the same Rhino) made every slice fail with "Operation is not supported (0x80131515)" until Rhino was restarted. A Rhino that shows the message now needs one restart.

### Changed: Design Rules accept a bead narrower than 1.5 x the nozzle
- **Design Rules** no longer flags a bead narrower than 1.5 x the nozzle (3 mm nozzle, 4 mm bead was "CHECK THE BEAD WIDTH"). 1.5 x is how CEAD and the Ginger handbook set up their machines; Weber lays 0.7 to 1.3 x with a pointed nozzle and 1.0 to 1.8 x with a flat one (its profiles: 1.2 x). Below 1.5 x is now a note, between 0.7 and 1.0 x a note that it needs a pointed nozzle; only below 0.7 x is it unusual.

### Added: Min Layer Time for the Desktop Test Print
- **Desktop Test Print slows short layers down** (Grasshopper 1 and 2): new inputs **Min Layer Time** (s, default 10, 0 = off) and **Min Speed** (mm/s, default 4). A layer, or one lap of a spiral or non-planar path, that would take less is printed slower, but never below Min Speed. Scaled down, the laps get very short: the Ginger head at 1:4 on an X1C took about 6 s per lap at 12 mm/s and would land on soft plastic. The first layer is left as it is.
- If a layer stays too short even at Min Speed, a warning says how many and suggests copies or a larger scale. The G-code header and Info say how many layers were slowed.
- **Changed for existing definitions:** they get the default of 10 s, so small test prints with short layers now print slower than before. Set Min Layer Time to 0 for the old speed.

### Fixed: skirt and brim run at the speed of the part
- **Skirt and brim now slow down with their layer** when Min Layer Time slows the first layer, like every other line. Before they kept the full print speed while the part beside them crawled. Test (60 mm ring, 30 mm/s, Min Layer Time 45 s): before, the skirt ran at 30 mm/s; now skirt and first layer both at 13.6 mm/s. A pellet screw leaves a blob at every such jump in flow (Weber DXR, 30.11.2026).
- Their time now counts as printing time of the first layer, so Min Layer Time knows that it scales with the speed.
- Skirt Speed in Print Tuning: 0 now reads "first layer speed", which is what it already was (the first layer speed, or the print speed when that is 0). A Skirt Speed set by hand is still used, and is now also slowed with its layer.
- **A First Layer Speed faster than Speed is now said** in Print Settings (a note, not a warning): skirt, brim and first layer then run faster than the rest. It stays allowed, because the Ginger lays its first layer at about 25 mm/s and prints the part slower; set by mistake on a filament printer it would cost adhesion.

### Changed: printers move as they really do
- **New line `axes = X head, Y beam, Z bed`** in a `.machine` file: which part each axis moves (head, beam, bed, or the gantry frame that carries the beam up). Printer Simulation (Grasshopper 1 and 2, LargerSimulate), the collision check and Plate Sequence move the machine by it. Without the line a machine moves as before (bed slinger: bed in Y; gantry: frame up in Z, beam in Y).
- **The Bambu Lab printers are sorted by their real mechanics** (Bambu wiki, reviews): X1, P1S, P1P, P2S, H2S, H2D, H2D Pro, H2C, X2D, H3C, P3C are CoreXY boxes whose bed goes down in Z; A1, A1 mini and A2L are bed slingers. H3C and P3C: CoreXY confirmed, the moving bed assumed from the family.
- **The Ginger One's beam now lies along Y and travels in X**, the extruder runs along it in Y, as on the machine (`axes = X beam, Y head, Z gantry`); the built-in model (`GingerOne.3dm`, and the shared `GingerOne.obj` of LARGER.app) has its moving parts turned by 90 degrees about the middle of the bed. Frame, bed and the nozzle tip stay where they were.
- **Printers without a 3D model get a stand-in** in Printer Simulation, made of boxes from the bed size and the axes (frame, bed, beam, head), so you see what moves: on an X1C the bed with the part sinks, on an A1 it runs along Y. Only for looking at: the collision check of such a printer stays as before. A moving bed now also carries the printed path in LargerSimulate.

### Added: three more KUKA arms built in
- **KUKA KR6 R900 sixx, KR10 R1100 sixx (KR AGILUS) and KR150-2** with kinematics and 3D model, chosen at Robot (Grasshopper 1 and 2), in the robot setup of the Rhino commands, or as `arm = KR6-R900` in a `.machine` file. They are arms that are also in the libraries of the Robots plug-in; kinematics and visual meshes come from ROS-Industrial `kuka_experimental` (Apache-2.0, see THIRD-PARTY-NOTICES), since the Robots libraries carry no licence.
- Checked: the URDF and the arm model of LARGER.slicer move every link the same way (200 random poses, 0.000 mm), and in Rhino 9 the new KR6 and KR10 models lie within 0.1 to 0.5 mm (mean) of those of the Robots libraries (Bartlett, Taiwan), at HOME and in a turned pose. The KR150-2 has no exact counterpart there (IAAC has the long-arm KR150-2 110 kg); its base, A1 and A2 match it.
- The number of the choice at Robot only grows at its end (`RobotChoice`): 0 = KR120, 1 to 9 = the UR arms as before, 10 to 12 = the new KUKA arms, so saved definitions keep their robot. With Robots libraries installed, a library model of the same arm still wins over the built-in one, as for the KR120.

### Changed: print paths in the viewport look like the studio
- **Every print path is drawn as beads**, in Grasshopper 1 and 2 and in the Preview of LargerSlice: each printed run is a shaded tube with the section of the bead (bead width x layer height, flat on top and below, round at the sides, as high as it extrudes; tilted with the tool axis on non-planar paths), from terracotta at the bottom to night blue at the top, the studio's colours. The seam is an orange bead, moves without material stay thin orange lines, the start a cross. Before, the paths were thin grey lines (Grasshopper) or coloured hairlines (Rhino Preview).
- In a wireframe viewport, or with Grasshopper's preview set to wireframe, the beads are their centre lines in the same colours (lighter on a dark viewport). A selected component draws its beads in Grasshopper's selection colour.
- The beads are made once per path and shared by every component that shows the same path; large prints get fewer sides, as in the studio. Measured in a Rhino 8 slot: 631 500 points take 0.5 s to build (1.8 M vertices) and about 37 ms per frame to draw.
- Slicer components that put out a path (Easy Slicer and the like) no longer draw their Path and Layers curves on top of the beads; the other outputs still show. Before, the red curves covered the beads. Tested on the canvas in Rhino 9 (Grasshopper 1).
- One place for it: `Toolpaths/LineLook.cs` (`PathConduit` of the Rhino commands now uses it too).

### Added: the settings table, one source for every setting (step 2 of the consolidation)
- **`Toolpaths/SettingTable.cs`**: each setting once, with a fixed ID (`bead_width`, `wall_speed` ...), input name, nickname, description, default, range, unit, round values to pick, the row label and the step of the chain it changes. **Print Settings and Print Tuning** (Grasshopper 1 and 2) take their inputs, their rows and what they do with the values from it; until now the same 17 settings were written out twice, with texts, quick picks and checks that had drifted apart. Names, nicknames, defaults and the order of the inputs are the released ones, so saved definitions keep their wires. The other components follow step by step.
- **`docs/SETTINGS.md`** is made from the table (every setting with ID, default, range, step and description).
- **`tests/SettingsBench`** (95 checks, runs as a console program without Rhino): inputs and rows as released, the table's defaults = those of `PrintSettings`, the same values give the same Print Settings and Print Tuning as the old code of both plug-ins (13 + 16 + 11 cases; Print Tuning also with Extruder Lag, alone and with the Weber DXR25 and Ginger One profiles), a German text for every text of the table, `SETTINGS.md` current. Tested in Grasshopper 1 and 2 (Rhino 9) side by side with the components before the table (2.0.18 and, with Extruder Lag, 271f20a): the same inputs and rows, the same settings for the same values; a component saved with 2.0.18 reads its values back by position, an old definition in mm/min still reads Speed 3000 as 50 mm/s.
- The Info of Print Tuning is translated item by item ("Druckabstimmung: Extruder Lag 0,3 s (Maschinenprofil), Schneckenrückzug 200 mm3 (Maschinenprofil)"); before, only its first words were German.
- A description with a list of choices after it is translated line by line when the whole text is not in `de.tsv`, so a list that grows (machines, nozzles) needs no new key.

### Changed: Grasshopper 1 and 2 agree on Print Settings
- **Flow 0 or less** is 1 with a warning (Grasshopper 1 printed nothing; Grasshopper 2 took 1 silently). **Min Speed 0 / Max Speed 0** mean 5 / 200 mm/s in both (Grasshopper 1 took 1 mm/min). A negative speed on Print Tuning warns in Grasshopper 2 too.
- Descriptions of Print Settings and Print Tuning are the same in both plug-ins; the choice lists come with them (Profile Preset, Nozzle Preset, Installed Nozzle). Grasshopper 2 offers the round values of the rows of Grasshopper 1 for Filament Diameter too (0, 1.75, 2.85).

### Added: Export, one component from the path to the file (step 1 of the consolidation)
- **`Export`** (Slicer tab, group 7 Output; Grasshopper 1 and 2) writes the file for whatever is connected: Toolpath + `Machine` = G-code (a `.gcode.3mf` for a Bambu Lab printer with AMS Slot 5); Program of `Robot Program` = KRL (KUKA) or URScript (Universal Robots); Program + `Machine Settings` at Machine = a Weber DXR file; Format "Desktop test print" = the path scaled down, written by a connected filament Machine (Bambu Lab ...) with its own start and end code, or by a desktop preset as `Desktop Test Print`. Nothing at Machine = the Ginger One. Outputs: Code, Info, File Name, Kind, Simulation (for Printer Simulation or Robot Simulation), OK. It calls the same writers as `Machine G-code`, `Desktop Test Print`, `DXR Generator` and `Robot Program`; those stay as they are. Checked on a bench in Rhino 9 (40 checks): the G-code of all 19 built-in machines, the desktop preset G-code, KRL and DXR are line for line the same as from the old components; a scaled X1C test print lies in the middle of its 256 x 256 mm bed with a 0.48 mm bead; wrong combinations are refused with a message. Not yet placed on a Grasshopper canvas.
- **Unlike `Machine G-code`**, Export does not save a file that the machine cannot print (`NOT PRINTABLE`, e.g. a 5 mm bead on a Bambu Lab printer, angled layers on a gantry): the lines are shown, Save says why it writes nothing.
- **`Print Settings` takes a `Machine`** at its Machine Profile input and uses the machine's own extrusion profile, so one Machine goes to Print Settings and to Export (Grasshopper 1 and 2).

### Changed
- **`DXR Generator`** builds its file through `DXRHelper.BuildFile`, shared with Export; the lines it writes are unchanged.

### Added: Universal Robots UR15, UR20 and UR30
- `Robot` and `UR Cell` offer the UR15 (15 kg, reach 1300 mm), UR20 (20 kg, 1750 mm) and UR30 (30 kg, 1300 mm): their kinematics, joint speeds (UR20/UR30 120 °/s on the big axes) and the 3D models of Universal Robots' ur_description. They come after the UR3e in the choice, so saved files keep their arm.
- These three models are Graphical Documentation of Universal Robots, not BSD-3: their terms are copied in full into THIRD-PARTY-NOTICES.md and `Resources/UR/TERMS-Graphical-Documentation.txt`, and Robot, Robot Cell, UR Cell and the program report show the notice UR asks for (© 2023 Universal Robots A/S ...).
- Checked in a Rhino 9 slot with the built plug-in (without the canvas): the models load and lie on their joint chain (flange 0.0000 mm from our kinematics over 300 random poses each); UR20 and UR30 agree with the Robots plug-in 2.4.6 to 0.0000 mm over 50 poses (UR15 is not in its library). The converter gives our existing UR5 file again to 0.001 mm. The UR5 with the clay extruder also agrees with Robots: TCP, `set_tcp` and `movel` poses identical, arm models within 0.5 mm on average. Not checked: the Grasshopper canvas, a run on one of these robots.

### Added: home, start configuration and mounting of a robot in its .machine file
- A robot `.machine` file can say how the robot stands and moves, in words: `mounted = floor | ceiling | wall`, `base turn` (where its front points), `base tilt`, `home = 0 -90 90 0 0 0` (the axis angles of HOME on the pendant) and `start config = wrist` (the flags of the Robots plug-in: none, shoulder, elbow, wrist, or 0 ... 7).
- With `home` the print starts in the pose nearest to it, and the KRL program drives to HOME first and last. With `start config` the first pose takes that configuration. Robot Program reports the configuration the print starts in.
- Info of Robot Cell (Grasshopper 1 and 2) says where the robot's front and top point, gives the turned base as a `base = ...` line, and with `home` where the tool tip is at HOME (robot coordinates), to compare with the pendant.
- Without these lines nothing changes: the FH Muenster DXR runs as before. `Template Robot Cell.machine` shows `home` and `start config` as comments only.
- **Robot Cell draws how the robot stands** (Grasshopper 1 and 2): the arm with its tool at home, see-through (at `home` of the machine file, else the KUKA home A2 -90, A3 90), an axis cross at the robot's foot and a smaller one at the work base (X red, Y green, Z blue), an arrow from the tool tip the way the tool points, and the cell around it. Without a 3D model of the arm it is a line through its joints; a UR is drawn at its start pose. So whoever sets up an own cell sees at once whether it stands, turns and points as the real one.
- Guide: `docs/OWN_MACHINES.md`, 4, "Setting up a robot so it fits, step by step".
- Checked against the Robots plug-in 2.4.6 (FH Muenster KR120, AE20 with TCP -460 3 108, the tool mesh of the old Weber V1 file): the tool sits on the flange exactly as in Robots (0.001 mm at HOME and at a print point), the axis values with Wrist agree to 0.01°, and the KRL carries the same $TOOL, $LOAD, $BASE, home move and LIN lines. Robots writes the first move as a Cartesian PTP with S and T, LARGER.slicer in axis angles (the same pose).
- Checked in a Rhino 9 slot with the built plug-in (without the canvas): the file is read, a home outside an axis range is refused with its reason, ceiling + turn 90 gives front +Y and top -Z, the flange of the KR120 at HOME is at X 1765 Z 1910, and the KRL starts and ends with the home move. Not checked: the Grasshopper canvas, a run on the robot.

### Changed: the clay extruder of the UR5 is drawn as it is and weighs where it should
- The UR5's clay extruder (`Lehmextruder_V2`) is drawn with its own model instead of two rods: the solid of the UR5 slicer of 2025 (Fabio Koczula, Torben Kurzhals, FH Münster), meshed and turned into the UR flange frame (`Resources/Lehmextruder_V2.3dm`). It shows in the UR preview and simulation of Grasshopper 1 and 2 and in the Rhino simulation. Pen holder, wool spinner and own tools are still drawn as rods.
- `set_payload` gets the centre of gravity of that model: (2.49, 0.42, 50.9) mm on the flange instead of the estimate (2.5, 25, 55). It is the model's volume centroid, which the 2025 slicer also gave the robot; not weighed.
- The TCP stays where the 2025 slicer had it (2.478, 171, 54.5), the way the robot ran. The model's flat nozzle face lies 10 mm further out (y = 181), so in the preview the nozzle reaches 10 mm past the path. Which is right has to be measured on the robot.
- Checked in a Rhino 9 slot with the built plug-in (without the canvas): the model loads (9044 vertices) and sits on the flange of the UR5 at a test pose; the centre of the nozzle face is 10 mm out from the TCP along the tool axis. Not checked: the Grasshopper canvas, a run on the robot.

### Changed: "unusual, take extra care" instead of "not printable"
- With custom machines and custom paths rules get stretched on purpose, and nothing is impossible: the checks no longer call a path **not printable** but **unusual**, with what to watch and the safer ways round it.
- `Machine G-code`: angled layers on a gantry, non-planar layers on a belt printer and a bead far from every nozzle of the machine are `UNUSUAL on ...`, a yellow warning instead of a red error. Only the head hitting the part stays NOT PRINTABLE. The Rhino command `LargerSlice` says "unusual on this machine: take extra care".
- `Path Check`, `Self Support Check`, `Design Rules`, `Non-Planar Check`: `CHECK THE SUPPORT`, `CHECK THE OVERHANG`, `CHECK THE BEAD WIDTH`, `CHECK THE LAYER HEIGHT`, `CHECK THE CROSSINGS`, `CHECK THE START`, `CHECK THE BEAD HEIGHT`, `CHECK THE EXTRUSION`, `CHECK THE SLOPE` (before: NOT SUPPORTED, NOT SELF-SUPPORTING, BEAD TOO WIDE/NARROW, LAYER TOO HIGH, CROSSES ITSELF, STARTS IN THE AIR, BEAD HEIGHT OUT OF RANGE, EXTRUSION DOES NOT FIT, TOO STEEP). What really stops the machine or hits something keeps its hard words: INTO THE BED, INVALID NUMBERS, HEAD COLLISION, NOT REACHABLE, NOT RUNNABLE.
- The label on Path Check, Non-Planar Check and Reshape reads **Unusual** instead of "Check!"; Easy Slicer shows "Printable" or **Unusual**.
- Grasshopper 2: message headings are no longer cut off after 50 or 60 characters with "…"; the heading is the part before the first colon or full stop, the message carries the whole text.
- Non-Planar Check (Grasshopper 1) no longer fails when its report has no line with a known prefix.
- Tested in Rhino 9 with the Grasshopper 1 components in a document in memory: Path Check (overhang), Machine G-code (45 degree layers on the Ginger One), Non-Planar Check, Design Rules (12 mm bead on a 3 mm nozzle).

### Changed: the head examples have the settings of the LARGER.app head demo
- Quick Start 07 (Grasshopper 1 and 2) and the example files `Head (Ginger One Klipper, non-planar)` and `Head (Ginger One Marlin, non-planar)`: layer 1.85 mm (about 120 laps, as the printed head of 2024), 25 mm/s, Installed Nozzle 3 mm flat, Min Layer Time 35 s and Short Lap Time 40 s (the short laps at the neck and the crown); Quick Start 07 now also has no skirt, a brim of 7 beads outside and the wall centred on the surface, as the files had. The panels of the files say so.
- Measured on the G-code (Rhino 9, Grasshopper 1, without the canvas): 118 laps, 72 % of them rise and fall by more than three layers within the lap (median 18.4 mm under the chin), no lap lies on the one below (the 3D gap of three quarters of every lap's points is more than half a layer), Path Check and Non-Planar Check pass, no messages. The LARGER.app head demo had laps 2 to 4 within 2.3 mm (fixed there); the plug-in's own Follow the surface never had that. Grasshopper 2's Quick Start was built, not opened on its canvas.

### Added: Fit to Machine, the part stood on a face and scaled to a model scale that stays known
- **Fit to Machine** (Slicer, Grasshopper 1): before Slice. Stands the part on a face, as in the "lay on face" of OrcaSlicer: click **Pick face** and then the face in Rhino (the click lands on the part even when it is only a Grasshopper preview), or choose *Auto* (the face with the least overhang and a broad footing), *As modelled* or one of the faces listed in Info (contact area, overhang share, size). Then it turns the part about Z (automatic: square to the bed first, slanted only where that gives a larger scale) and scales it: the largest architecture scale that fits (1:1, 1:2, 1:5, 1:10, 1:20, 1:50, 1:100, 1:200, 1:500, 1:1000, and 2:1, 5:1, 10:1), the largest that fits, one of the list, or any scale typed as text (1:25, 1:33, 1:75, 2:1, 0.03, 3%). The bed, its height and the kept-free areas come from the Machine, or from a Build Volume box (robot cells).
- It shows what a bead of the given width can no longer draw at that scale: red outlines where the part is thinner than one bead, blue where gaps are narrower than one bead, and the smallest scale that keeps every thin part. Sharp corners that only round off do not count.
- **The scale stays known:** Fit to Machine writes the placement onto the geometry (user text `LARGER.placement`). Slice and Easy Slicer (GH1 and GH2) take it into the layers, the path keeps it, and Machine G-code, the Ginger G-code, the KRL and URScript programs write a header line (`; model scale 1:50 (largest standard scale that fits, factor 0.02), Haus Nord, real size 6000 x 4000 x 3000 mm, stood on face 1 (auto), ...`). File names made from the path get the scale (`..._Haus_Nord_M1-50_12g_40min.gcode`); DXR files get it in the name only (their header stays as Weber writes it).
- **Desktop Test Print:** the automatic scale is now a standard scale whose bead is 1 to 1.6 x the nozzle (5 mm bead: 1:5 for a 0.8 nozzle, 1:10 for a 0.4 nozzle) instead of 1 : 5.2. The scale is written as 1:5 in the message, the header and the file name; for a part placed by Fit to Machine it names the scale of the real part too (1:4 x 1:2 = 1:8).
- Checked in a Rhino 9 slot: the demo head finds its cut base as face 1 (4497 mm2, 2 % overhang) also when it lies on its side; a 6 x 4 m floor plan fits the X1C at 1:25, its 2 cm glass wall is reported lost below 1:22.2 (= 0.9 / 20), 6 cm mullions below 1:66.7, 11.5 cm walls at 1:200; the whole chain head -> Fit (1:4) -> Slice -> Easy Slicer -> Machine G-code (X1C) writes the header line and `BBLX1C_..._Kopf_M1-4_6g_5min.gcode`. Not yet: Pick face by hand on the canvas, a Grasshopper 2 version of the component, a print.

### Added: copies on the plate, printed one after the other or together (Plate Layout, Plate Sequence)
- **Plate Layout** (Slicer, Grasshopper 1 and 2): copies, scales, turns and lays parts out on the plate and checks the plate. Parts are finished Toolpaths, G-code (text or a file, read as G-code Import does, without the purge line of the start code) or geometry. Geometry is scaled before slicing; a finished path is only moved and turned (its bead width and layer height would change with a scale, the report says so). Arrange: centred on the bed, from the corner, or keep in place (copies in a row beside each part). The kept-free areas of the machine are left out. Outputs: the placed parts, their transforms, outlines, the room every copy needs (two rooms that overlap are too close), the Mode used, OK and a report.
- **Plate Sequence** has two new inputs, added at the end: **Mode** (Auto, one after the other, together) and **Robot Tool**.
  - *One after the other* (as before): one start and one end per part, vases work. Gantry: the free circle round the head and only the last part above the bar over the nozzle; every order also goes through the collision check of the machine.
  - *Together, layer by layer* (new): after each part's layer the nozzle rises above everything printed, moves over and comes down where the next part stopped. The stop and the start land on the part's own seam, where its layer changes anyway, and the next bead is printed with the move it had in its own path. The parts follow one fixed round (nearest next), so each part waits the same time between its layers. Vases are refused (they would stop on every turn). The exit move after a part's last bead goes straight up first when it would pass over a neighbour that stands higher.
  - *Auto*: one after the other when that is free (and always for vases), else together; the report says why.
  - *Robot*: no beam sweeps the plate, the tool comes down from above beside the finished parts. The room it needs is measured on the tool's 3D model, by height above the nozzle (AE20: 5 mm round the nozzle up to 20 mm, 92 mm at 100 mm, 107 mm at 300 mm): low parts may stand closer than tall ones. The whole robot is still checked with Robot Program.
- Free circle and bar height of a machine without values in its file are now measured on its 3D model (head below the beam, beam above the nozzle): Ginger One 77 mm and 187 mm instead of the guess of 60 and 30 mm.
- `G-code Import` (core): `PartOnly` leaves out the beads of the start code before the first marked layer (purge and prime lines).
- Checked in a Rhino 9 slot on sliced parts (`tests/PlateBench`): P1S six low and four tall cylinders, Ginger One three vases, a KUKA cell with the AE20 four cylinders 300 mm high, scaled and turned geometry, nine copies of a G-code, five parts with different layer heights together. An own check of every joined path: every bead of every part once and in its order, no layer going back, no extruding move that was not in a part, no travel lower than 0.5 mm over another part (it found the exit move over a higher neighbour, fixed). Not yet printed; not yet checked on the canvas of Grasshopper 2.

### Added: clean stops and starts for extruders that lag (Extruder Lag)
- **Print Tuning** (Grasshopper 1 and 2) has two new last inputs. **Extruder Lag** (seconds, 0 = off): how far the flow of a pellet extruder lags behind its screw. With it every stop and start is planned from a model of the extruder (flow follows the screw with a delay of the first order): before a travel move the screw stops early and the nozzle slows down with the falling flow, so the bead keeps its width to its end; then the nozzle wipes two bead widths back over its bead before it lifts; after the travel the screw pushes ahead (at most twice the amount, never more than Max Volume Rate) and the nozzle follows the rising flow. Coasting and Prime are then not used. Machine G-code, the Ginger G-code, Robot Path (DXR) and Robot Program follow it.
- **Screw Pull** (mm3): the screw turns back a little before a travel move. Limited, because melt pulled up into the feed zone breaks the extruder: never more than the limit of the machine profile (Weber DXR25 200 mm3, others the material of two line widths of line), pushed forward again in full before the next line so pulls never add up, none at the end of the print.
- **Which steps are allowed:** four switches in Print Tuning, all on by default: **Slow Stop** (screw off early, nozzle slows into the stop), **Wipe** (back over the bead before lifting), **Push Ahead** (screw up to twice the amount while the flow rises), **Slow Start** (nozzle follows the rising flow). Screw Pull 0 switches the pull off. The notes of the outputs say which steps are off.
- **Extruder Lag Test** (new component, Grasshopper 1 and 2): a comb of single lines, three at the print speed and three at half of it, with a wait beside every line end. Measure where each line reaches half its width; the component gives the lag (length / (0.69 x speed)). With Check on it prints the same lines with the lag, to see the result.
- Checked so far only in the G-code, with a simulated lagging extruder (lag 1 s, 5 x 2 mm bead, two islands, three layers, 30 mm/s): bead with less than 80 % of its material 238 mm > 8 mm, material lost during travel moves 1355 > 166 mm3 (today's Coasting 10 mm + Prime 10 mm: 200 mm, 1189 mm3). **Not printed yet**, and not yet opened on a Grasshopper canvas. Not in yet: starts and ends moved onto inner lines, and travel moves routed over the inside of the part. `docs/PRINTING_PRINCIPLES.md` section 6.

- **Without anything to set (Weber DXR25, Ginger One):** the machine profile now carries the values, so stops and starts are planned as soon as the profile is connected. Print Tuning: Extruder Lag and Screw Pull 0 = as the machine profile, -1 = off, a value of your own replaces it. Coasting or Prime set by hand switch the values of the profile off (files that use them print as before). `.machine` files take `extruder lag`, `screw pull` and `max screw pull`.
  - **Weber DXR25:** as Weber's own start package prints (Cura profiles and `DXR_3DBenchy.dxr`, read 07.12.2026): 200 mm3 back before every travel move and 200 mm3 forward before the next line, the limit is 200 mm3. Where the pull takes all the screw holds, the line runs to its end at its speed and Slow Stop is not used. Extruder Lag 0.3 s is a careful starting value until the Extruder Lag Test is printed.
  - **Ginger One:** Extruder Lag 0.2 s as a careful starting value and a small pull of 50 mm3 (limit 100 mm3; less than the Weber, no value of the maker known). A lag set too short only helps less; one set too long makes thin ends and fat starts.
  - A travel move shorter than 10 mm (or three line widths, when that is more) is no stop: no pull, no wipe (Weber's profiles: 10 mm).
- **Screw Pull in the DXR:** `Toolpath to Robot Lines` and `Robot Program` write the pull and its push as lines of their own at the place of the line before; the DXR Generator writes them as Weber's own files do, without coordinates: `G1 F18000.000 G91 XE=[-200.000*P1] G90`. `Ginger G-code` and `Machine G-code` write `G1 E-..` and `G1 E..` as lines of their own, the screw alone in 0.3 s (Machine G-code no longer puts the pull on the first wipe move, where it asked the screw for several times its printing speed). Not with a turntable that is not coupled (the moves are split there).
- Checked in the written DXR and G-code with a simulated lagging extruder, two islands, three layers, 5 x 2 mm, at 30 and 60 mm/s and real lags of 0.15, 0.3, 0.6 and 1.5 s against the starting values: Weber at 30 mm/s line with less than 80 % of its material 42 / 87 / 162 / 305 mm without > 1 / 1 / 16 / 197 mm; Ginger 42 / 87 / 162 / 305 > 14 / 16 / 130 / 312 mm (with 10 to 29 mm too fat). **Not printed yet**; the starting values and the 200 mm3 on the extruder of the FH (an AE20 with two heating zones and a heated nozzle) and the 50 mm3 on the Ginger are to be confirmed on the machine.

### Added: slicing logic of your own (Path from Planes, Deconstruct Toolpath)
- **Path from Planes** (Slicer, GH1 and GH2): points or target planes from a script, in print order, become a Toolpath that Path Check, Machine G-code, Robot Program, the DXR components and the simulations take like a sliced path. Only the targets are needed. Widths, Heights, Flows, Roles, Layers and Speeds (mm/s) are one value for all or one per point; what is left out is filled in by a rule the Report names: width from the Print Settings, flow 1, Wall (Travel at flow 0), a new layer where the path rises 0.9 layer heights, heights from the layer below along the tool axis (first layer from the Print Settings). Planes whose Z mostly points down (Z out of the nozzle, as in KUKA|prc) are turned over, and the Report says so.
- **Deconstruct Toolpath**: the other way, a toolpath as plain lists (planes, points, tool axes, widths, heights, flows, roles, layers, speeds in mm/s). Through both, a path comes back unchanged (checked in the console bench).
- Step 3 of `docs/MACHINE_SYSTEM.de.md`.

### Added: robot tools as .tool files
- **Robot Tool** (Grasshopper 1 and 2) has a new last input **File**: a `.tool` text file (`name`, `kind`, `weight`, `centroid`, `tcp = x y z a b c`, `model`, and `[start]`/`[on]`/`[off]` for a UR), by path or by name in `Documents/LARGER/Tools`. A connected Name, TCP, Weight, Centroid or Mesh wins over the file. Without `tcp` the point on layer TCP of the model is the tip; with both, a warning names the distance when they are more than 0.5 mm apart.
- A robot `.machine` file can name its tool (`tool = AE20 Extruder`); Robot Cell then needs no Robot Tool. A connected Tool wins.
- The AE20 Preset comes from one place (`RobotToolFile.Ae20`). **Grasshopper 1 now also writes its centroid** (-61, -28, 113 mm), as Grasshopper 2 did already; before, the GH1 Preset left it at the flange.
- Templates: `EXAMPLE FILES/Machines/Template Tool.tool`, `AE20 Extruder.tool`; `Template Robot Cell.machine` names the AE20. Step 2 of `docs/MACHINE_SYSTEM.de.md`.

### Added: a robot cell in one .machine file
- **Robot Cell** (Grasshopper 1 and 2) has a new last input **Machine**: the path or name of a `.machine` file with `kind = robot`, or Machine with such a file. The file gives the arm (`arm = library.xml : cell`, empty = KUKA KR120 R2700-2), its 3D model (`arm model`), the cell around it (`cell = My cell.3dm` or the name of a cell of Cell Geometry), where the robot stands (`base = x y z a b c`), the work base (`work base`, `base name`) and rail and turntable (`axis E1 = rail dir 1 0 0 range 0 6000 speed 1000`, `axis E2 = turntable at ... range ... speed ...`). Robot, Cell Geometry, External Axis and Robot Cell no longer have to be wired together for a known cell; a connected Robot, Work Base, Environment or External Axes still wins over the file. Info says where each part came from. Template: `EXAMPLE FILES/Machines/Template Robot Cell.machine`; guide: `docs/OWN_MACHINES.md`, 4. Step 1 of `docs/MACHINE_SYSTEM.de.md`.
- `.machine` files keep these lines when they are read and saved; Machine and Machine G-code no longer stop at them. Files saved before open with the new input empty.

### Changed: paths drawn as lines, the machine shown is named
- **Line look:** every toolpath in the viewport is drawn as thin lines: printed lines in grey, lighter towards the top on a dark viewport and darker towards the top on a light one (infill and bottoms fainter than the walls); moves without material and the seam in orange, the start of the path as a cross. Before, walls were blue, infill orange, bottoms teal. Checked in a Rhino 8 slot on a light and a dark viewport. Grasshopper 2 keeps its own preview.
- **Which machine is in the viewport:** where an example has a robot and a printer (Quick Start 1), the group titles now say which one is drawn: the robot simulation "SHOWN IN RHINO: the robot of this cell", Output A (Ginger One) and Output C (desktop test print) "this printer is not drawn (the robot is): right-click > Preview". In German too.
- German for the messages of the automatic guide (Guide Mode 4 and 5) and for the Ginger One volume limit.

### Fixed: the Ginger One prints no faster than its extruder melts
- The Ginger One (Marlin and Klipper) now knows its pellet extruder melts about 330 mm3/s (the value the plug-in's own help and the Ginger examples used by hand). Machine G-code and the simple Ginger G-code both slow the moves that would ask for more. Before, Ginger G-code of the student examples wrote 50 mm/s for a 5 x 2 mm bead, about 500 mm3/s; now 36 mm/s. A smaller Max Volume Rate on Print Settings or Continuous Path still wins. Checked in a Rhino 8 slot with a 5 x 2 mm test ring.
- **Zünd Own Path (free paths)**: the output block (report, colours, previews) stood about 1300 px right of the rest of the definition; Quick Start 9 and 10 and the file close such empty columns now (`CanvasLayout.CloseGaps`). Width 3097 > 1944 px.

### Changed: the LARGER tab in the order of the work
- The panels of the LARGER tab no longer stand in the order of the alphabet (CNC, Curves, DXR, … Slicer, Utilities) but in the order they are used: Quick Start, Slicer, Curves, Robot, DXR, CNC, Formwork, Export, Utilities, Research. Grasshopper 1 and 2 sort panels by name; the names now carry leading spaces for the order, which Grasshopper 1 sorts first on purpose (McNeel RH-83156). One list for both: `Text/PanelOrder.cs`. Files keep opening: a component is found by its id, not by its panel.
- **Example 0 (How Grasshopper Works)** is laid out from left to right and shows full names: part and slider, then Easy Slicer, then the report; below, in its own group, Machine, then Machine G-code. Before, the inputs showed short names (G, W, H …), Machine stood under Easy Slicer and the two groups overlapped. Every piece has its numbered note above it, in English and German. The layout comes from the new `CanvasLayout` (columns by the longest path of wires, one band per group, notes kept above their object), which the other examples will use next.
- Rules for every example written down (`docs/EXAMPLES.md`, section 0): the tab follows the work, the part is enough (guides optional), left to right, one machine and the one that moves.
- Checked in a Rhino 8 slot (the panel names of the loaded components set the same way, the tab built again): the ten panels stand in this order, the spaces do not show. Grasshopper 2 not yet looked at in Rhino 9.
- **Quick Start 1 to 10** are laid out from left to right with `CanvasLayout` too (overview and single examples): every component right of what it reads, no group over another, full names. The Control Panel and Result of an example stand in one frame round it instead of in every group.
- **The example files** (`EXAMPLE FILES/`, `SETUP/`, 18 files) are laid out anew with the new `CanvasLayout.Tidy`: groups stay as they were (title, colour, members) and stand as bands in reading order; headings and notes stay on top of their group; a setting that feeds every variant stands before them. Before, 10 of them had objects on top of each other (up to 29) and 11 had wires going back to the left; now none. Objects, wires and internalised geometry are unchanged (counted before and after). Not tidied: the Zünd files and Weber V2 (laid out by hand).
- **One machine, the one that moves:** in every example only Robot Simulation or Printer Simulation draws the machine; Machine, Machine G-code, Robot Program, Robot Cell, Non-Planar Check and the like keep their machine preview off (`MachineView`). Switch it on again with right-click > Preview.

### Added: Slice finds the guide in the part
- **Guide Mode 4, Top follows the part (no guide):** leave Guide empty and the top of the part is the guide surface: the first layer lies flat on the bed, the last one follows the top. The inside of a thin wall or of a cup is spanned at the height of its rim, so the layers do not dip to the floor inside.
- **Guide Mode 5, Multi-axis along the part (no guide):** leave Guide empty and Slice traces the part's axis: from the middle of its foot, the plane square to the way so far cuts the part and the middle of that section is the next point. An upright part keeps flat layers.
- A guide set by hand still wins; with a drawn surface mode 4 works as mode 0.
- Quick Start 3 (Grasshopper 1 and 2) now needs only the part: its guide curve stays empty and optional (Guide Mode 5), as clean as with the drawn curve. Quick Start 2 keeps its demo guide surface: with Guide Mode 4 the demo part printed with a head collision at layer 46, beads without support and 36 s instead of 2 s; with the surface it is clean. Its note says how to empty the surface and let Slice find the top itself. Checked in Grasshopper 1 (Rhino 8) and Grasshopper 2 (Rhino 9): Quick Start 1 to 8 solve without errors, Quick Start 2 and 3 without warnings.
- Grasshopper 2 shows paths and machines as Grasshopper 1 does. Every print path now draws itself in the line look, through a type assistant for Toolpath: grey by height, travels and seam in orange, a cross at the start. Components that also output the path as a polyline (Continuous Path, Round and Lead, Path from Planes, Import G-code, Easy Slicer, Path Planner) no longer draw it a second time in plain grey. Quick Start keeps one machine per example in the viewport, the one that moves, and in Quick Start 1 the group titles say which machine is shown ("SHOWN IN RHINO" / "IN RHINO ZU SEHEN"). The colour rules are now in one shared file (LineLook) for both. Checked in Rhino 9: Quick Start 1 solves with 23 components, no warnings, the same labels and hidden machines as in Grasshopper 1. Quick Start 2 without its guide surface (Guide Mode 4) solves without warnings. The path draws in the line look.
- Guide Mode 4 ("Top follows the part") finds a smoother top. The top edge of a wall is now measured all along its faces, not only at the corners of the mesh, and small gaps along it are closed. The inside of a rim, or a hollow, is no longer filled flat up to the lowest point of the rim. Instead it is spanned smoothly from the rim, so a rim that rises and falls gives a smooth saddle, not a flat lid with a step. Quick Start 2 without its guide surface (Guide Mode 4) now prints without warnings in 2.7 s; before, it had a head collision at layer 46, travels through the print and 36 s. Checked against the exact surfaces (mean deviation): saddle-rim tube 0.1 mm (before about 24 mm), dome 0.3 mm, cup, frame and sloped wall 0.0 mm.
- Checked in a Rhino 8 slot: demo wall (mode 4) 46 layers as flat, top layer on the top edge of the wall; top of a dome within 0.5 mm; cup spanned at its rim; demo branch (mode 5) within 0.4 mm on average of the drawn axis, 171 layers (166 with the drawn curve), 1.5 s; upright cylinder: vertical axis. Grasshopper 2 builds, not run in Rhino 9.

## [2.0.18] - 2026-12-07

### Fixed: the AE20 extruder model sits on its TCP
- The 3D model of the AE20 extruder (FH Muenster cell, `Robot Tool` name `AE20_Extruder`) showed its nozzle 26.6 mm behind and 18.5 mm too close to the flange: the tip shown was not the TCP (-460, 3, 108) the robot moves. A scan and photos of 4.12.2026 show why: the model lay 18.5 mm too deep on the flange (its flange face is the r 70 face of the disc, not the plate above it) and the real nozzle is longer. The model keeps all its detail (fan ring with six fans, slotted housing, drive, pellet line with filter, switch box) and is moved onto the flange; the nozzle is drawn anew after the photo (heater band, hex, shaft, nozzle with a flat 6 mm end face) so the centre of its end face is exactly the TCP. Checked in Grasshopper (Rhino 9, Head (Robot, DXR25)): along the whole path the nozzle sits on the path. How it is built: `tools/ae20_extruder.csx`.

## [2.0.17] - 2026-12-05

### Changed: one name for one thing, every example in both languages
- Inputs and outputs have one name for one thing on every component: G-code (not GCode), Save (not Write, Start Export, Export), File and Folder (not File Path, Folder Path, Export Folder), Name, Colour, … Temperature; Machine File and Cell File where a file is read, not written. Common inputs and outputs have fixed nicknames (Toolpath T, Settings S, Machine M, Info I, Report R, Material Mat, Bed Temperature Tb, Nozzle Temperature Tn). Files saved before show the new names (Grasshopper 1). The rules are in `Text/GLOSSAR.md`.
- 131 short descriptions of inputs and outputs ("Statistics", "Print path", "Print Settings") now say what they are, where they come from and their units, in English and German.
- The examples are in one language: Examples 1 to 8 were partly English in German (section titles, notes), Examples 9 and 10 were German in English; now all eleven follow the language. Example 0 has a machine and Save G-code like the others (Grasshopper 1). Example 7 starts with a 2 mm first layer (it was 0.9 mm and warned on the Ginger, which needs at least 1.8 mm).
- Lists in descriptions (the machines on Machine, the printers on Send to Printer) and the last labels without German are translated.

## [2.0.16] - 2026-12-04

### Changed: Zünd: changing by hand is locked, CNC - Tool Magazine with the template and your own cutters
- At the machine on 04.12.2026 the Zünd put the bit away and went back to the plate without a new one. Changing a cutter by hand (`XX351,1` to `10`) is now locked: `CNC - Cutter`, `CNC - Cutter Library` and `CNC - Tool Magazine` no longer offer it, and every cutter has to sit in a magazine place 1 to 8 (`XX351,11` to `18`). A cutter without a place, or set to a change by hand (older files), stops `CNC - Rough and Finish`, `CNC - Easy Mill` and `CNC - Own Path` with STOP and says what to do; before, it was milled as one file per cutter without a change.
- A cutter set to a place that is empty on `CNC - Tool Magazine` is taken as loaded there, with a warning to enter it (the case of the file `Fräsertest.ghx`: R220-A on place 1 while place 1 was empty).
- `CNC - Tool Magazine`: the places start with the template of the system (the FH Münster Zünd as on 30.11.2026) and the new **Template** button puts it back. Every place can take the cutters of the list, the Zünd bits that come as files (R205-A, R133-A, R134-A, R136-A, R219-A, R220-A) and the cutters saved with `CNC - Save Cutter`; a cutter saved later shows at once, and a place chosen from the library keeps its cutter by name when the list moves (GH1 and GH2).
- Example 9, its file and `CNC - Easy Mill` finish with the 6 mm ball from place 1 (instead of the R202-A) instead of a change by hand; Easy Mill's status says to put it in.
- Camera to find the corner of the plate: the HP-GL manual has no such command (only light, offset and the camera as tool `SP 8`); the edge detection belongs to Zünd Cut Center. Waits for a ZCC job with a border registration exported at the machine (Zünd quick start guide).
- Checked in a Rhino 9 slot: Example 9 READY, about 17 min, `XX351,14` then `XX351,11` (ball from place 1); a CNC - Cutter on hand change 1 gives the error; a ball without place stops with STOP; a saved cutter appears in the place list (number 18), keeps its place by name when another one is saved before it, Template sets the places back.

### Added: test series for any part (Research)
- **Test Matrix** (core `TestPlan`): factors and their levels, one line each (`Gap [w]: 0.8, 0.9!, 1.0`, ranges `20 .. 60 / 3`), become variants: every combination, one factor at a time from a base (`!`), or levels paired. Replicates, random print order (seed); a factor marked `*` (material, temperature) gets a bed per level and is random only within it. Outputs A to D give the level of the first four factors per variant, so any own definition makes one part per variant.
- **Test Bed** (core `TestBedLayout`): the specimens in print order in rows on the beds (margin, gap, a new bed per level of the `*` factor), with ids, frames, label points and the protocol: one CSV line per specimen with its levels, place and empty columns for the results.
- **Test Results** (core `TestResults`): reads filled-in protocols of Test Bed and Weave Test (`,` or `;`, decimal commas) and gives per group n, mean, standard deviation, characteristic value (5 % fractile, EN 1990 Annex D, scatter unknown) and outliers; from joint tests the strength of the joint (for Joint Data), its stiffness per mm and the modulus of an equally stiff link patch for a shell analysis.
- Example: `EXAMPLE FILES/02 - STRUCTURE - Weave and Reshape/Test Series (plan, bed, results).gh` (contact specimens: 3 factors, 12 variants, 60 specimens on 2 beds).
- Checked in Rhino 9 (Grasshopper 1, in-memory document): 12 variants through Easy Slicer to 60 specimens on two 1000 x 700 mm beds, one per material, no overlap; Test Results met the strengths built into example data (both formats). Grasshopper 2 builds, not run yet.

### Added: more robots, tools and external axes in LargerRobot
- **Robots:** the KUKA KR120 of the Weber DXR25, Universal Robots UR3, UR5, UR10 and their e-Series (URScript, simulation, and on request sent to the robot after a question), and every robot of the Robots library (Documents/RobotSystems, read with its 3D model).
- **Placement and tools:** from a cell or free (foot X, Y, Z and turn); AE20, straight or own TCP (X, Y, Z, A, B, C, weight; C 180 = straight down); UR tools of the FH Muenster UR5 with length, plate and IP.
- **External axes:** a rail along the robot's X or Y with its length, an endless turntable (under the part unless placed). With a rail or turntable the KRL program carries the axes (the DXR lines do not).
- Checked in Rhino 8: KUKA in the FH cell with a rail (the rail moves 589 to 733 mm, no collision), with a turntable under the part (reach OK, no collision), a UR5 with the clay extruder (the wrist singularity is reported with what to change).

### Added: robot and simulation in the Rhino commands
- **LargerRobot**: the sliced path as a program for the FH Muenster cell (Weber DXR on the KUKA KR120 with the AE20 extruder) or an own cell from Documents/LARGER/Cells, as Robot Cell, Robot Program and DXR Generator do in Grasshopper. Reach, axis ranges, axis speed and collisions (robot against itself, tool, cell, printed part, bed) are checked; places that do not work are red points on the layer *LARGER Robot*; DXR and KRL files go to the Desktop with names the Weber control takes.
- **LargerSimulate** and the simulation window (Mac style, next to the viewports): the robot with its tool, or a G-code machine with head and beam, at every moment of the print; timeline, Play, film length, jump to the previous or next problem, the cell on or off (bed, pedestal, fence, glass; the walls are checked but not drawn). What collides turns red, the window says what and with what.
- **LargerSlice**: *Lean* (degrees, robot only) and *Sacrificial layers* before and after the part.
- Checked in Rhino 8 with the FH Muenster cell: a cylinder in the middle of the bed reaches everything and touches nothing; leaning -45 degrees, A5 would have to turn too fast; a part right at the robot's foot gives axes beyond their range and the arm running into itself, as the window shows.

### Added: calibration tests for filament printers
- **LargerCalibrate** (core `Calibration`): test prints with LARGER's own paths. *Flow*: single-wall boxes with brim, each with its own extrusion factor (0.90 to 1.10 by default), printed one after the other on one plate (Plate Sequence keeps the head clear; 5 fit on a P1S, 4 on an A1 mini, the rest is named). *Volume*: a single-wall tower that runs faster every 5 mm (4 to 24 mm3/s, the volume cap off for this file only). *Temperature*: a single-wall tower, cooler every 6 mm (M104 after the layer where each segment starts). Values as dots in Rhino, a sheet to fill in on the Desktop; LargerSaveGcode and LargerSendToPrinter write each test with its own machine variant.
- **LargerCalibrateSave**: new factor = machine factor x box factor x target / measured wall, max volume rate = 85 % of the last good rate, nozzle temperature; saved as a machine of its own ("P1S · PLA calibrated") that every LARGER command and component lists.
- Checked in the G-code (Rhino 8, P1S and A1): factors 0.90 to 1.10 per box, speeds 48 to 238 mm/s for 4 to 20 mm3/s at the right heights, temperature changes at 6, 12 and 18 mm; Save gives 0.98 for box 1.05 measured 0.45 mm against 0.42. Not printed yet.

### Added: several parts on one plate, eject and print queue
- **Plate Sequence** (core `PlateSequence`, Rhino LargerSlice box "one after the other", Grasshopper 1 and 2 component): several parts on one plate printed one after the other as one file. Parts keep the free circle round the nozzle apart and only the last part may be taller than the bar over the nozzle (values from the Bambu Studio printer profiles: 57/34 mm X1, P1S; 57/25 mm A1; 49/47.4 mm H2D ...; `.machine` files take `clearance radius` and `clearance height`); every order is also run through the collision check of the machine, tall parts last, the nozzle rises above everything printed between parts. Tested in Rhino 8: three parts on a P1S in order 2 > 1 > 3, four on an A1; too close (4 mm, needs 57) and two parts above the bar are reported. The collision check alone missed the thin desktop walls (it samples the head about every 6 mm): that is why the clearance rule comes first.
- **Eject** (core `Eject`, LargerSendToPrinter box): cool down (Marlin/Prusa/Klipper `M190 R28`, Bambu a 20 min wait), then three slow strokes at Z 0.6 mm push the part off the front. Only for bed slingers and open filament printers; enclosed printers, pellet machines, robots get none, with the reason. Not run on a printer yet.
- **Print queue** (core `PrintFarm`, `PrinterLink.Status`): reads Moonraker, OctoPrint, PrusaLink and Bambu LAN (MQTT) states as Idle/Busy/Finished/Failed/Attention, spreads the copies of a job over the free printers of its machine, holds a printer after a failure (never restarts it), counts the bed as clear only after an eject, else waits for a confirmation. Tested against four simulated printers (`tools/printfarm-test`, all checks pass); no window yet. Research and sources: `docs/PRINT_FARM.md`.

### Added: Rhino commands, without Grasshopper
- New plug-in **LARGERslicerRhino.rhp** (folder `LARGERslicer.Rhino`, the same slicer core compiled in), not in the public packages yet: `build-package.sh` puts it in only with `WITH_RHINO=1` (a private test package). Four commands: **LargerSlice** (select a part, choose machine, nozzle, bead, walls, bottom, top, infill, brim, spiral in one window; the path lands as a curve on the layer *LARGER Toolpath*, time, weight and the check on the command line; slicing the same part again replaces its path), **LargerSaveGcode** (G-code for the machine, Bambu as .gcode.3mf, named with weight and time), **LargerStudio** (the path or a G-code, DXR or PLT in the Studio window) and **LargerSendToPrinter** (Bambu LAN or Bambu Connect, Klipper/Moonraker, PrusaLink, OctoPrint, Creality, Elegoo; the access code is asked each time and not stored). With a dash (-LargerSlice ...) every setting is a command-line option, for scripts. The window remembers the last choice; a desktop printer picks its 0.4 mm nozzle by itself.
- Mac design and Rhino integration: the windows follow the Mac form (captions right-aligned with colons on one line, groups set apart by space, secondary help text, Cancel and the default button at the bottom right, Preview at the bottom left, system colours for light and dark mode), open semi-modal like Rhino's own dialogs, and speak Rhino's language (German texts when Rhino is German). **Preview** slices and draws the path in the viewports (terracotta to night blue, the studio colours) with a summary line (layers, time, weight, check) before anything is added; Slice reuses it. A **LARGER toolbar** (LARGERslicerRhino.rui, four buttons with the component icons) loads with the plug-in, and the plug-in has its icon in the Plug-in Manager.
- The Studio window and its data moved out of the Studio component into `Utils/StudioPage.cs`, so component and command share it.
- Checked in Rhino 8 on the Mac: the dialog, a cylinder sliced for the Ginger One (ribs, bottom, brim) and the Bambu P1S, G-code and .gcode.3mf written, the Studio window opened from the command, sending to Moonraker answered with the expected error of an address without a printer.

### Changed: Studio pictures like product photos; icons in one line
- Studio: a backdrop lighter in the middle, a contact shadow under the part, every shot framed by the real corners of the part (a wide plate fits a tall picture), landscape cells in a collection for flat pieces.
- Icons redrawn in the house style (white shapes, dark outline, one blue accent): Studio, DXR variable width, Euler infill.

### Changed: Studio, collection, reel and scenes
- **Collection**: the piece in six colourways (a milled part in six materials) on one page, as a shop shows a collection. **Reel**: a video to share, the piece grows layer by layer and turns once (4:5 feed, 9:16 story or 1:1; MP4 where the system can, else WebM), saved to Desktop/LARGER Studio like the shots. **Scene**: Studio, Warm, Concrete or Night (light and backdrop). A new colour now recolours the beads at once instead of building them again. The panel has an export bar on top and sections that fold. Checked in a browser (collection of a vase, reels 4:5 and 9:16) and in the Studio window of Rhino 8 on the Mac: the reel as H.264 MP4, 1080 x 1350, 8.9 s, and a collection in the Night scene, both on the Desktop.

### Added: Studio in the examples
- Quick Start Examples 1 to 8: a Studio in the output (wired to the finished path, named after the example); Examples 9 and 10: a Studio wired to the PLT, in the frame FRÄSDATEI, so the milled part can be seen in oak, MDF or Styrodur. The example files `Zünd Rough and Finish (height model).gh` and `Zünd Own Path (free paths).gh` are built again from them.
- The Fishnet examples (Fishnet Lamp, Fishnet Variants, Woven Wall Test, Fishnet Test for the X1C, Fishnet Lamp for the Ginger One) have a Studio on the path that goes to the machine. Checked in Rhino 8: Examples 1, 3, 6, 7, 9 and 10 placed with no errors and nothing on top of anything; the files open with all their objects.

## [2.0.10] - 2026-12-01

### Added: Studio, the renderer, in Grasshopper
- New component **Studio** (Slicer tab, after Printer Simulation): connect a Toolpath, or the text or path of a G-code, DXR or PLT (Machine G-code, DXR Generator, CNC Rough and Finish), click **Open Studio**. A window inside Rhino shows the print built from its beads in one colour or a gradient (Colour A to Colour B, eight presets of the Monoprint kind), or a PLT of the Zünd milled out of a plate of oak, birch, MDF, Styrodur, foam, walnut or acrylic. **Take shots** and **Overview sheet** save four pictures (1600 x 2000) and a page with the name, the numbers and a text written from the file (German or English) to the Desktop, folder LARGER Studio. The same studio as in LARGER.app; it loads three.js from cdn.jsdelivr.net (needs the internet). Checked in Rhino 8 on the Mac: window, numbers, four pictures on the Desktop.

### Added: Path Planner shows a chosen variant with its card
- **Show** (new input, 0 = the recommended one): which variant goes out at Toolpath, Path and OK. **Card** (new output): the variant as the LARGER.app window shows it: recommended or variant n, what it is best at, its choices, badges (passes the check, left open in solid layers, laid twice) and time, weight, layers and path length. Variants now defaults to 8 on a new Path Planner (the planner builds them all anyway). The planner meshes the part at a twentieth of the bead width (finer added triangles, not path). Checked in Rhino 8 and 9: the hull of Quick Start, 8 variants in 12 to 16 s, Show 2 gives the seam variant.

## [2.0.9] - 2026-12-01

### Changed: Example 9 and 10 laid out as Moritz sorted them
- Example 9 (Milling on the Zünd) is placed exactly as in Moritz' sorted canvas (01.12.2026): help and the machine test on the left; the steps 1 MODELL, 2 PLATTE and 3 FRÄSER (magazine, thick cutter, ball) with big titles in a column; SCHNITTDATEN ÜBERPRÜFEN in the middle; FRÄSDATEI (Rough and Finish, report, colours) in a light frame on the right. Example 10 (Own Paths) follows the same layout: 1 PLATTE, 2 KURVEN, 3 FRÄSER, FRÄSDATEI. The Cutting Data block of Example 9 shows Styrodur too. The example files `Zünd Rough and Finish (height model).gh` and `Zünd Own Path (free paths).gh` are built again from them.

### Changed: Examples 1 to 8 laid out like the milling example
- Placed one at a time (Example 1 to 8, GH1 and GH2), every example now reads like Example 9: title and line under it, HOW IT WORKS as a narrow column on the left with the Control Panel under it, then numbered steps in coloured groups with a big title each (1 SETTINGS, 2 PART, 3 SLICER, 4 CHECK; German: EINSTELLUNGEN, BAUTEIL, SLICER, PRÜFEN), Result next to the checks, and the outputs (G-code, robot cell and program, DXR, desktop test print, simulations) in a light frame on the right, each in its own group. Nothing stands on top of anything; the wiring is unchanged. Control Panel and Result stand in no group, so they see the whole example. "Quick Start - All Examples" keeps its layout.
- Checked by placing each example in a Rhino 9 slot (GH1: canvas images, no errors; GH2: positions of every object, no overlaps).

### Fixed: Grasshopper 2, Example 1 to 8 placed one at a time
- They stopped while sorting the canvas (the object list of the document could not be read as a list in the current Grasshopper 2) and left the whole Quick Start of all eight examples behind. Also an example now keeps what stands in its own groups: the Machine of Example 1 (above its title) was dropped, the slider of the robot simulation of Example 3 went to Example 4, the printer simulation of Examples 2 and 4 to the next one.

### Fixed: Rhino 7 build
- Example 9 and 10 did not compile for Rhino 7 (a lambda parameter named like a local variable).

### Changed: the Control Panel sign is a tiny status LED (GH1)
- Left of every input a Control Panel can set sits a status LED, 3 px like one on a circuit board (was a 6 px green dot, only on inputs a panel set): grey = no Control Panel sets this input, green = a Control Panel sets it (its row on the component is hidden then). The tooltip on a grey LED says how to make it green. Checked on Example 6 (all green) and a single Slice (grey on Angle, Guide Mode, Tool Axis, Sacrificial Layers).

## [2.0.8] - 2026-12-01

### Added: messages and reports in German
- With Rhino in German, the messages, reports and Info outputs of the print chain come in German, numbers with a decimal comma; machine files (G-code, DXR, robot programs, PLT) always keep the point. (Commit 4f00c9a; the other tabs follow.)

### Changed: the milling examples are on Styrodur and write their PLT right away
- Example 9 (Milling on the Zünd) and Example 10 (Own Paths) use Styrodur (Foam XPS, the router table of the FH Münster: 9000 RPM, 180 mm/s, plunge 40 mm/s) and write their PLT to the desktop once, as soon as they are placed and computed (GH1: as a click on Save PLT; GH2: Save goes back to false). Later changes do not write files by themselves. Checked in Rhino 8 by placing both on the canvas: Relief_….plt (XX150,9000, VS18, VW4, finishing VS8, Z down to 20.2 mm) and OwnPath_….plt appeared on the desktop, once each.

### Changed: every cutter cuts through; thin cutters get a widened slot
- Built-in reach 50 mm (the thickest plate of CNC - Plate) for the 2, 3, 4 and 6 mm cutters (Moritz, 01.12.2026: every cutter has to cut a part out), instead of their cutting edge. Deeper than the cutting edge the cutter goes level by level, and the report says how far it must stick out of the holder (cut + 3.3 mm for the suction bell). Not yet measured at the machine.
- Cutting out with a cutter thinner than its 6 mm shank (2, 3, 4 mm) deeper than its cutting edge: the slot is first widened outwards, into the waste, to shank + 1 mm, down to where the shank goes. Measured on a 45 mm MDF plate: R206-A 21 levels of 2.14 mm without widening; R204-A 1 extra loop to 31.5 mm, 30 levels of 1.5 mm; R202-A 4 extra loops, 57 levels of 0.79 mm; R204-A on a 12 mm plate: no widening.

### Added: reach of a cutter apart from its depth per pass
- The depth file has a new block `[reach]`: how deep a cutter goes into the plate at all, level after level, before the holder or the suction bell is in the way. Until now the depth per pass (as long as the cutting edge) was also the whole reach. `[depth per pass]` still caps every level; within it Step Down of the material sets the levels (a 45 mm block taken down by 40 mm: MDF 18 levels of 2.16 mm, foam 3 levels of 12.95 mm). A cut deeper than the reach is refused with a message that says where to change it. Built-in reach for now = depth per pass (22 / 14 / 11 / 5 mm) until it is measured at the machine; an own cutter with Max Depth keeps its own value.
- `CNC - Cutting Data` → Depth lists both (per pass, in all). Checked in Rhino: with `[reach] 6 = 45` the 45 x 40 mm case of Example 9 is roughed and cut out to the table (Z down to the table, 0.2 mm into the underlay); with the built-in 22 mm it is refused; the R204-A with reach 30 is refused for 40 mm. docs/MILLING_DATA.md and `.de.md` explain it.

### Added: removing one's own cutting data, and safe copies
- `CNC - Cutting Data` → **Remove** (GH1 and GH2): your own `.mill` file of the chosen material moves to `Documents/LARGER/Milling/Removed` (date and time in its name; nothing is deleted for good). A built-in material has its built-in values again, your own new material leaves the list. Copy with Overwrite first moves the old file there too. The Info says when your own file replaces the built-in values (updates of the plug-in never change files in Documents/LARGER/Milling).
- Checked in Rhino: an own MDF file with feed 99 mm/s gives `VS9.9` in the PLT of Example 9; after Remove the built-in 62.5 mm/s (`VS6.25`) again; two backups in the same second get their own names. docs/MILLING_DATA.md and `.de.md`: section "Updates, removing, going back".

### Added: the guides in German and English
- German versions: the Zünd G3 L-2500 quick start guide (`README Zünd G3 L-2500 CNC MILLING QUICK START GUIDE GERMAN.md`; the English one is now `… ENGLISH.md`, as for the Weber DXR25), `docs/MILLING_DATA.de.md`, `docs/FISHNET.de.md`, `docs/SEND_TO_PRINTER.de.md`, `docs/BAMBU_AMS.de.md`. Every guide links to its other language at the top; README, README.de.md and the doc indexes link both.

### Added: Bambu Lab multi-nozzle printers on one nozzle (H2D, H2D Pro, H2C, X2D, H3C, P3C)
- Machine lists `H2D (right nozzle)`, `H2D Pro (right nozzle)`, `H2C (left nozzle)`, `X2D (main nozzle)`, `H3C`, `P3C`. Start and end are Bambu Studio's 2026 templates filled in as for a one-filament print (filament 0, hotend -1, nozzle by `filament_map`), offset calibration off; the part of the bed the nozzle cannot reach and the load line are kept free. No start code for these printers outside Bambu Studio was found; whether they start a plain `.gcode` is not confirmed (other tools wrap it in a `.gcode.3mf`). Checked on the console bench (a generated vase, nozzles 0.4 / 0.6 / 0.8, flat, gently and steeply non-planar, 54 files: no NaN or F0, inside the reachable area and out of the kept-free strips, E per mm as the bead section; the steep wave is NOT PRINTABLE); the Rhino 9 test of the head example stopped early. Not yet on a printer.
- The Bambu print file (`.gcode.3mf`, `AMS Slot` 5) follows the machine's nozzle: `set filament map = 2` writes `filament_maps` 2 (right nozzle, H2D) in slice info, model and project settings and the plate, `set nozzle count = 2` lists nozzle diameter and type for both nozzles. Printers without these values get the same file as before (checked: P1S unchanged).

### Fixed: Surface Pattern skipped a Region curve drawn a little in front of the wall, without a word
- A closed curve drawn in front of a wall only counted if it lay within max(1/4 of the wall radius, 6 bead widths + amplitude) of the bead centre line; the soft edge (Falloff) was not counted. The curve of student example 03 lay about 33 mm in front (limit 32.5 mm), so the wall stayed smooth and Info said "0 of 11545 wall points moved". The limit now includes Falloff, and a Region curve that never comes close enough to any wall gives a warning with its distance and the limit ("Region: a closed curve lies 58 mm in front of the wall, too far to count (at most 48 mm) ...").
- Student example 03 (`LARGERslicer - Beispiele für Studierende.gh`, in EXAMPLE FILES and SETUP): the Bereich curve moved 15 mm closer to the cylinder (y 90 -> 105). Checked in a Rhino 8 slot: with 2.0.6 it now moves 1285 of 11545 wall points; with the new build the old curve moves 1169, a curve 25 mm further out gives the warning, and without a region nothing changes (8401 points, Knit everywhere).

## [2.0.7] - 2026-12-01

### Added: CNC - Own Path: paths of one's own for the Zünd, with cutter, feed and depth per path and feed per point
- `CNC - Own Path` (GH1 and GH2): every curve is one path in machine coordinates (X, Y on the table, Z 0 = table). Per curve its cutter, feed (mm/s; 0 = cutting data of the material), Depth (0 = as drawn; above 0 = laid onto the top of the plate and cut in even levels within the step down, closed curves round, open ones back and forth) and Finishing (finishing feed); `Point Feeds` gives a feed for every point of a polyline (one branch per curve). Writes the same PLT as Rough and Finish: `SP`, `XX351` tool change, `XX150`, `VS`/`VW` in cm/s, a `VW` wherever the feed changes, one file per cutter when the magazine places are not set. Stops for paths below the table, deeper than the plate or than the cutter reaches.
- `Example 10 - Own Paths on the Zünd` in the Quick Start section (GH1 and GH2, icon) places the demo; the same as `EXAMPLE FILES/00 - ZUEND - 3D CNC MILLING/Zünd Own Path (free paths).gh` (builder `tests/ExampleBuilders/ZundOwnPath.csx`): MDF 19 mm, a groove 4 mm deep (R204-A, 3 levels), a wave drawn in 3D with 12 mm/s in its middle, the outline cut through in 9 levels (R206-A). Checked in a Rhino 9 slot: READY, about 7 min, `VW1.2` in the middle of the wave, the outline down to Z 0.

### Added: cutting data for milling as data files (Zünd router table), CNC - Cutting Data
- The router table of the Zünd G3 L-2500 (1 kW router, FH Münster, December 2026) is in the plug-in as `.mill` data files (`LARGERslicer/Resources/Milling`, G-04): for MDF, plywood, HDF, acrylic (PMMA) and foam (Styrodur), per cutter spindle speed, feed, step down, stepover, plunge and finishing feed. Your own files in `Documents/LARGER/Milling` replace a material of the same name or add one. Guide: docs/MILLING_DATA.md.
- Depth per pass by diameter: 2 mm → 5 mm, 3 mm → 11 mm, 4 mm → 14 mm, 6 mm → 22 mm (between two: the smaller). No level goes deeper, and the cutter reaches no deeper into the plate.
- `CNC - Plate` → Material (now also 5 HDF, 6 acrylic, then your own) sets the values; `CNC - Rough and Finish` and `CNC - Easy Mill` fill them in where the cutter sets none: `XX150` from the RPM, `VS` from the feed (in cm/s), `VW` from the plunge, the finishing passes at the finishing feed, the levels from Step Down. Ball cutters take the flat line of their diameter at half the depth. Feed, Step Down and Stepover on `CNC - Cutter`, and values in a `.cutter` file, still win. Info says for each cutter which line it took.
- New component `CNC - Cutting Data` (GH1 and GH2): the table of a material, the depth per pass, what a connected cutter gets; Copy puts the file into the folder to change it.
- Cutters of the table that were missing (R205-A, R133-A, R134-A, R136-A, foam bits R219-A, R220-A) come as `.cutter` files (`Resources/Cutters`) and are in `CNC - Cutter Library`. Saved cutters write feed and RPM 0 unless set, so they follow the table.
- Checked in a Rhino 8 slot (net7.0 build): MDF with R206-A and ball 6 gives `XX150,20000`, `VS6.25` (62.5 mm/s), plunge `VW2.5`, finishing `VS5`; roughing 3 levels of 1.53 mm, a 20 mm plate cut out in 10 levels of 2 mm; R202-A stops at 5 mm depth; a user file replaces MDF and the depth per pass. Not yet milled. The foam bits turn at 9000 RPM (the table said 100; corrected 01.12.2026). Open point: two article numbers with a digit too many (docs/MILLING_DATA.md).

### Fixed: the weight follows the material of the machine
- With `Machine` → `Material` the weight in the file head, the `.gcode.3mf` and the Info uses the density of that filament (PETG 1.27) unless Print Settings has its own density. The X1C fishnet examples and their print files are computed again with the final build.

### Added: docs/FISHNET.md and the lesson of 01.12.2026; Fishnet gives the fan and first-layer advice
- docs/FISHNET.md: how the spiral is built (knots, pitch, foot and rim, seam), the logic of material and speed (Strand Flow, Knot Flow, Net Speed, even extrusion, Knot Speed), a first layer that holds, starting values for the X1C (0.8 mm, PETG) and the Ginger One, and a table of what to change when it goes wrong. Linked from the README.
- docs/lessons/2026-12-01-bambu-fishnet.md (and `.de.md`): what happened with the X1C rings, why, what the plug-in does now.
- `Fishnet` Info: COOLING names the layer where the net starts and says to keep the fan off for the first 3 layers (Fan Schedule: Off For 3, Full After that layer) instead of "full fan from layer 2"; FIRST LAYER: brim on both sides, slow first layer, full start.

### Added: foot check in Machine G-code; the X1C fishnet examples on the new concept
- `Machine G-code` checks whether the part stands firmly on the bed: the first layer (with brim) spread over its outline gives the strip the part stands on. A part taller than 8 bead widths on a strip narrower than 2.5 bead widths gets a warning (filament printers; a remark on pellet printers) with what to do (brim on both sides, slow first layer, full start), and names a part fan of 50 % or more from layer 2. Checked: the 60 mm fishnet ring without brim warns (strip 1.6 mm, fan 60 % from layer 2); with a brim of 5 on both sides it does not.
- `Fishnet Test`, `Woven Wall Test` and `Fishnet Lamp (Bambu X1C, 0.8 mm, PETG).gh` rebuilt like the variants: brim 5 on both sides, full start, first layer 0.2 mm at 6 mm/s, speed 8 mm/s, Acceleration 1000, `Fan Schedule` (off 3 layers, 90 % by layer 9), PETG. Fishnet Test is now the quick adhesion test (ring 60 x 10 mm, about 15 min, Send to Printer on AMS slot 1); Woven Wall a ring 60 x 12 mm; the lamp keeps its shell with smaller, slower waves (amplitude 0.8 mm, wave 10 mm, net 4 mm/s, about 3 h). Path tests (1443 cases) unchanged by the speed factor and Min Speed changes.

### Changed: X1C fishnet tests reworked after loose rings; Machine Acceleration
- Logic analysis of the rings that came loose on the X1C: (1) Short Start homes Z with the cold, unwiped nozzle, so old filament on the tip lifts the 0.2 mm first layer; (2) a ring one bead wide stands on 0.82 mm; (3) 90 % fan from layer 2 cools the foot and lifts it; (4) too fast (first layer 15 mm/s, Bambu acceleration 10000 mm/s2 on fine waves).
- `Machine` → `Acceleration` (mm/s2, GH1 and GH2): M204 S after the start code for the whole print. Short Start now warns (not just a remark) that it homes Z with the cold nozzle.
- `Fishnet Variants (Bambu X1C, 0.8 mm, PETG).gh`: six rings 60 mm across, 20 mm high; full start, brim 5 beads on both sides, no skirt, first layer 0.2 mm at 6 mm/s, foot 8 mm/s, net 3 mm/s (4 mm/s for 4-6), Acceleration 1000, `Fan Schedule` off for 3 layers then rising to 90 % by layer 9. Measured: layer 1 2134 mm of brim and ring at 6 mm/s, net 0.65 mm2 at 3 mm/s, about 22 min per ring.

### Added: Fishnet Knot Speed and even extrusion; X1C variants 5 (taut string) and 6 (full, slow knots)
- `Fishnet` → `Knot Speed`: the speed at the knots as a factor (0.5 = half speed to weld onto the lap below), the free spans at `Net Speed`. A path can now carry a speed factor per point (`Toolpath.SpeedFactors`, kept through Start and End and the output steps); Machine G-code applies it after the volume cap.
- Even extrusion: the net laps carry varying material (the net opening, Knot Flow); Fishnet lowers Min Speed to 1.5 mm/s, so the volume limit slows every move that carries more and the extruder pushes an even amount per second. Before, Min Speed (5 mm/s) stopped it and the knots of variant 2 ran at 5.2 instead of 3.2 mm3/s. Measured in the G-code: V1-V3 3.2 mm3/s everywhere, knots of V2 (1.0 mm2) at 3.2 mm/s. Info says it (EVEN EXTRUSION).
- X1C variants (PETG): 5 thin taut strings (Strand Flow 0.9, Knot Flow 1.3, Knot Speed 0.65, its own Machine at 240 degC), 6 full strands like 1 with spans at 6 mm/s and knots at 3.3 mm/s.

### Fixed: Start and End: the link from skirt or brim into the part crossed the first lap of a spiral
- A spiral (Fishnet, or any path that closes its first lap without a seam gap) climbs onto its own start at the end of the first lap. Where the wall leans outwards, that climb passes a hair outside the start, over the link that comes in from the skirt or the outer brim. A move carries one amount of material along its whole length (the G-code lays its mean height), so the bead of the climb hung down into the link: one crossing in the first layer, on some start angles and not on others (X1C Fishnet variants 2 to 4; with skirt and brim together it was the brim's link). `Start and End` now cuts such a climb just before the link (one point more on the same line), so the piece over the link carries only the little height it has there and lies on it. Where a climb would run through the link lower down, the link comes in square or slightly from ahead instead of on the slant.
- Checked: a Fishnet ring (net, knots, hooks; four start angles; skirt, outer brim, both, one and two skirt loops; first layer 0.4 and 0.2 mm), 120 G-code files: crossings 60 -> 0, too close and double unchanged (within 1 mm). Path tests (1443 cases): 1438 G-code files unchanged; in the 5 changed ones (tube, vase) the G-code check finds no more than before (vase with brim: too close 46 -> 30 mm, double 2 -> 0 mm).

### Added: Material presets on Machine (PLA, PETG, ABS, ASA, TPU, PC, PA), Nozzle Temperature and Fan; X1C examples on PETG
- `Machine` → `Material` on a filament printer sets nozzle and bed temperature, part fan, density and the AMS flush temperature and speed after Bambu Studio's generic profiles (`MachineDefinition.FilamentPresets`). New inputs `Nozzle Temperature` and `Fan` (%), added at the end (GH1 and GH2). P1S, P1P, X1C / X1E files: the AMS flush line uses `{flush speed}` and `{flush temp}` (PLA 523.843 / 240 as before), the density `{filament density}`; the `.gcode.3mf` writes the density too.
- X1C examples renamed from "PLA" to "PETG" (`Fishnet Lamp`, `Fishnet Test`, `Woven Wall Test`, `Fishnet Variants (Bambu X1C, 0.8 mm, PETG).gh`): Material PETG (255 / 70 degC, GFG99, 1.27); the variants with Fan 90 %. docs/BAMBU_AMS.md has the preset table.

### Added: picture of the print on Bambu printers, also for non-planar paths; Bambu files after the AMS research
- The `.gcode.3mf` holds a picture of the print drawn from the G-code itself (GcodePreview.cs): the extruding moves as shaded tubes in the filament colour, seen from the front at an angle (`plate_1.png` 512 px, `plate_1_small.png`, `top_1.png` from above). Bambu Studio cannot show non-planar paths; this picture shows them. Plain G-code (all printers but the Ginger) gets the same picture as a thumbnail block in its head (`; thumbnail begin 300x300 ...`), read by Bambu, Prusa, Klipper web pages and OctoPrint plug-ins. Plain C#, no System.Drawing.
- Bambu package: filament lists in `project_settings` padded to 5 (4 AMS slots and the external spool), `nozzle_type`, `printer_variant`, `default_filament_profile`. P1S, P1P, X1C / X1E machine files: `set nozzle type` (P1 stainless steel, X1 hardened steel), `; max_z_height` in the header and `; nozzle_type` in the config block.
- Send to Printer (Bambu LAN): `ams_mapping` padded to 5 and `ams_mapping2` (`{ams_id, slot_id}`, external spool `{255, 0}`), as Bambu Studio sends them.
- X1C examples (Fishnet Lamp, Fishnet Test, Woven Wall Test, Fishnet Variants): first layer 0.2 mm instead of 0.4 mm, so the 0.82 mm line is pressed onto the plate and sticks.
- docs/BAMBU_AMS.md: the AMS modes, the package, the mapping, AMS 2 Pro / HT and several AMS units, what the printer checks.

### Changed: Fishnet foot with normal values, Net Speed; fixed: sideways bead height, bead room
- `Fishnet` → `Net Speed` (mm/s): only the net laps run this slow (through Max Volume Rate on their heavier strand), foot and rim keep the print speed. The extra strand material now comes in with the square of the opening, once the meshes are open (no excess while the laps still lie almost on each other).
- Fixed: sideways (`Direction` 1) gave the laps almost no material (the bead height still subtracted the amplitude, as for the net). Fishnet paths are left out of the bead-room cut against the lap below (`PrintSettings.HeightsFromLapBelow`): the laps cross it on purpose.
- X1C variants: skirt, a 3 mm foot with the flat bead at about 11 mm/s, then 2.2 x the material at 5 mm/s. Skirt and brim together gave a crossing at the join, and the skirt-to-part link could cross the first lap: fixed (see "Start and End: the link from skirt or brim into the part crossed the first lap of a spiral").

### Added: Fishnet, Send to Printer and the Bambu inputs in Grasshopper 2; overviews
- Grasshopper 2: `Fishnet` and `Send to Printer` (with their icons), `Machine` → `AMS Slot` and `Short Start`, `Machine G-code` writes the `.gcode.3mf` when the slot is chosen on the printer.
- README (component table, Fishnet section), docs/FEATURES.md and docs/EXAMPLES.md list Fishnet, Send to Printer, the Bambu inputs and the new example files.

### Added: Fishnet Curl and Knot Flow; four X1C variants
- `Fishnet` → `Curl`: the lap also runs back and forth along itself with the wave (0.8 to 1 = hooks / scales like knitted stitches, above 1 small loops). `Knot Flow`: more material where a lap lies on the lap below (a blob that welds the knot, as in the G-code of fishnet prints).
- Example `Fishnet Variants (Bambu X1C, 0.8 mm, PLA).gh`: net, net with knots, hooks, twill (sideways with drift), each a ring 80 mm across, 5 mm/s, about 20 min.

### Changed: Fishnet strands are round (Strand Flow)
- `Fishnet` → `Strand Flow`: the net laps are extruded as a round strand one bead wide (pi w^2/4) instead of a flat bead w x knot height, so the strands that hang free between the knots are full (0.8 mm nozzle: 0.528 instead of 0.294 mm2, 0.22 mm of filament per mm). 0 = automatic; sideways 1.0. Foot, first climbing lap and rim keep the flat bead; the info states the section.
- X1C tests at 5 mm/s (10 was still too fast on the printer): fine net 30 mm (about 38 min) and woven wall 15 mm (about 48 min); example `Woven Wall Test (Bambu X1C, 0.8 mm, PLA).gh` added.

### Added: Fishnet Direction (sideways weave); Bambu filament head and config block in the G-code
- `Fishnet` → `Direction`: 0 = net (laps swing up and down, open meshes), 1 = sideways (every lap swings out of the wall and back, half a wave against the lap below: a closed wall woven like chain mail, as the McNeel forum "mesh net" vase).
- The X1C fishnet test is now fine and slow after the first print (moves far too big and fast): amplitude 0.6 mm, a wave every 8 mm, 10 mm/s, 30 mm high.
- Bambu Lab P1S, P1P, X1: the G-code head carries the filament totals and `; filament: 1`, the end a CONFIG_BLOCK with `filament_type`, `filament_colour`, `filament_ids`, `nozzle_diameter` and `printer_model`, as Bambu Studio writes them, so the printer can map the filament to the AMS (the printer had said the AMS was not supported). New placeholders `{filament length}`, `{filament weight}`, `{filament volume}`, `{filament id}`, `{nozzle diameter}`. The .gcode.3mf also gets `filament_map`, diameter and density in the project settings and a `filament_sequence.json`.

### Added: Send to Printer (network)
- New component `Send to Printer` (Slicer): writes the G-code for the connected Machine and sends it to a printer in the local network, and starts it. Bambu Lab in LAN mode with Developer Mode (FTPS upload to the card, MQTT start with the AMS slot), Bambu Lab through Bambu Connect (no Developer Mode), Klipper/Moonraker (Elegoo Neptune 4, Sovol, Voron, Creality with Moonraker), Prusa with PrusaLink (digest login), OctoPrint, Creality stock firmware (K1, K2) and Elegoo Centauri Carbon (SDCP). Optional input `G-code` for ready G-code (Desktop G-code). One click sends once. See docs/SEND_TO_PRINTER.md.
- Tested against local test servers (HTTP printers, and Bambu FTPS + MQTT over TLS); not yet on real printers; the Creality and Elegoo websockets not tested yet.
- The Fishnet test example has it, set for Bambu LAN with AMS slot 4 (address, access code and serial to fill in).

### Added: Short Start on Machine, Fade on Fishnet; fixed: fishnet seam, AMS remap with a fixed slot
- `Machine` → `Short Start` (Bambu Lab P1S, P1P, X1): heat, home, load the filament, purge line; no nozzle wipe, no bed levelling (the mesh measured last time), no vibration check, no long flush. For a clean, level plate and the right filament. In `.machine` files the block `[start short]`.
- A fixed `AMS Slot` (1 to 4) no longer switches the AMS remap on (`M620 M` only when the slot is chosen on the printer): a plain .gcode with remap on but no mapping may load nothing.
- `Fishnet` → `Fade`: height over which the net opens (0 = two laps; one lap pitch = straight into the net). The amplitude now follows the lap count instead of the height, so the seam has no step any more (before up to 0.7 mm when the net opened quickly); the rim lap ends where its bead would get thinner than 40 % (the nozzle no longer runs on over the lap below).
- Example `Fishnet Test (Bambu X1C, 0.8 mm, PLA).gh`: 60 mm high, straight into the net, short start, about 9 min.

### Added: choose the AMS slot on the printer (Bambu print file .gcode.3mf)
- `AMS Slot` 5 on `Machine` = choose on the printer: the G-code loads filament 1 with remap on (`M620 M`, `T0`), and `Machine G-code` writes a `.gcode.3mf` like Bambu Studio (plate G-code with its MD5, slice info with the filament, plate and model settings, project settings, placeholder thumbnails; layout after Bambu Studio 2.x and the MIT packer bambox). From the microSD card the printer then shows the filament and asks for the slot. Not yet tried on a printer; the X1C example also keeps a plain .gcode with a fixed slot.
- The Fishnet X1C example uses it.

### Added: AMS Slot on Machine (Bambu Lab P1S, P1P, X1)
- `Machine` has a new input `AMS Slot` (1 to 4 from the left; empty = the external spool holder). The start code of the P1S, P1P and X1 then loads the filament of that slot with the Bambu Studio steps (`M620 S{ams slot}A`, `T{ams slot}`, `M621`) and the end code pulls it back into the AMS (`T255`). In `.machine` files a line that starts with `{ams}` is written only with an AMS slot, one with `{no ams}` only without (docs/OWN_MACHINES.md).
- Example `Fishnet Lamp (Bambu X1C, 0.8 mm, PLA).gh`: a lamp shade 150 mm high as a fishnet, 0.82 mm line, 0.4 mm knots, AMS slot 4, about 22 min, 12 g; the G-code comes straight from it.

### Added: Fishnet (non-planar net from an outer shell)
- New component `Fishnet` (Slicer): an outer shell (vase, lamp shade, tube) printed as one spiral whose laps swing up and down (a sine in Z), every lap half a wave against the one below. The laps touch only at the knots (a trough lies exactly one bead height on the crest below), in between the bead spans free and the meshes stay open, like a net or a weave. `Drift` turns the rows diagonal. Closed bands at the foot and the rim; the net grows and fades over two laps; the first climbing lap starts at 40 % (no jump in amount).
- Inputs: Amplitude (meshes about 4 x as high), Wavelength (0 = 10 x amplitude, the nozzle climbs at most about 35 degrees), Drift, Base Height, Top Height, Knot Height, Start Angle. Info gives laps, knots, mesh size, the steepest climb and the cooling advice; warnings for steep climbs and long free spans.
- Example `Fishnet Lamp (Ginger One Marlin, non-planar).gh`: a lamp shade 250 mm high, bead 4 mm, knots 2 mm, amplitude 3 mm, Drift 0.1, first layer 2 mm, brim 4, Fan Schedule 100 % from layer 2: 43 laps, 27 knots per lap, about 42 min. The free spans must stiffen in the air: full fan and not too fast.

### Added: Bambu Lab printers in Machine (P1P, P1S, X1 Carbon / X1E, A1, A1 mini, P2S, H2S, A2L)
- The Bambu Lab printers are in the list of `Machine` and write ready-to-print `.gcode` with `Machine G-code`, for printing large parts scaled down. They come as `.machine` data files inside the plug-in (`LARGERslicer/Resources/Machines`, G-04), read like the files of `Documents/LARGER/Machines`.
- Start and end code: the Bambu Studio machine templates (GitHub, `resources/profiles/BBL`), condensed for one spool without AMS: homing, nozzle wipe, bed mesh of the first layer only, load or prime line, layer progress (`M73`, `M991`), a header with time and layer count. AMS change, X1 lidar and flow calibration left out. Not yet run on a printer.
- The newer single-nozzle printers P2S, H2S and A2L use their 2026 templates with the firmware macros (wipe `G150`, load line `G130`), resolved for one PLA spool in filament slot 0 with the material load (`M620 S0A` … `T0`) kept, as Bambu Studio writes it; new placeholder `{nozzle diameter}`. Left out: the two-nozzle H2D, H2D Pro, X2D (filament-to-nozzle map, both nozzles heated and calibrated) and the hotend changers H2C, H3C, P3C.
- Filament 1.75 mm, extrusion factor 1, bead section with round sides, relative E, retraction 0.8 mm before travels of 1 mm or more, the hotend's volume rate as a limit (moves that would ask for more run slower).
- New `Nozzle Preset` entries for filament nozzles 0.4 / 0.6 / 0.8 / 0.2 mm with the line width and layer height of the Bambu Studio standard profiles (0.42/0.2, 0.62/0.3, 0.82/0.4, 0.22/0.1 mm); they set Resolution to 0.3 mm when it is coarser. `Installed Nozzle` lists the same sizes.
- New `.machine` keys: `retract`, `retract speed`, `max volume rate`, `nozzles`, `keep free`, `note`, `head`; new placeholders `{layers}`, `{layer0}`, `{percent}`, `{remaining}`, `{time}`, `{top z}`, `{park z}`, `{layer1 x}` / `{layer1 y}` / `{layer1 w}` / `{layer1 d}` (the first layer's box, for a bed mesh of the print area) and number arithmetic such as `{nozzle-20}` (see docs/OWN_MACHINES.md).
- `Machine G-code` now says NOT PRINTABLE when the bead is far too big for every nozzle of the machine (a pellet bead of 5 mm on a desktop printer), warns when the path enters a zone the machine keeps free (the cutter corner of the P1/X1), and - for machines that know their head - checks non-planar paths for head collisions by itself (Bambu: estimated head, about 4 mm of nozzle below a 30 mm head: a head sliced along its surface is refused, a gently non-planar top passes).
- Tested in a Rhino 9 slot with the GH1 components (Print Settings with the new presets → Slice → Walls → Continuous Path → Start and End → Machine → Machine G-code): the head of Example 7 scaled to each bed, nozzles 0.4 / 0.6 / 0.8, flat, following its surface, and a saddle-topped hull; 35 files: no NaN or F0, every printing move on the bed and out of the kept-free zones, E per mm as the bead section says, at most 14.7 mm3/s.

### Fixed: Ginger One bed levelling switched on after the last homing
- The Ginger start code switched bed levelling on (`M420 S1`) before the final `G28`. Marlin switches levelling off when it homes ("By default G28 disables bed leveling", marlinfw.org G28), so unless the firmware restores it, the print ran without the bed mesh. `M420 S1` now comes right after the final `G28`, as in the head printed in 2024. Applies to `Machine G-code` (Ginger One (Marlin)) and `Ginger G-code`; the quick start guide shows the same order.

### Added: Min Move Time - fewer, longer moves so the Ginger's Marlin board keeps up
- Marlin plans the moves on the machine's own board. When the moves are very short it cannot keep up: its buffer runs dry, it slows down, and the pellet extruder makes blobs. Files that printed cleanly on the Ginger One had about 50 ms per move; the example "Box with lid" had 89 % of its moves under 20 ms.
- A machine can now ask for a minimum move time (`min move time = 50` in a `.machine` file; built in for the Ginger One (Marlin): 50 ms). `Machine G-code` and `Ginger G-code` join short printing moves, but only where the path stays within 2 % of the bead width and role, width, height, flow and tool axis stay the same. The speed is not changed; the amount of material changes only by the chords (box: -0.2 %).
- Box with lid: 35 010 -> 16 725 moves; stretches where 16 moves in a row average under 20 ms: 44 % -> 0 %. Vase: moves under 20 ms 7.6 % -> 0.2 %. A circle of radius 100 mm at 0.5 mm points: 3 769 -> 633 points, at most 0.011 mm off.
- A note tells how many moves were joined; a warning names the share of the print where the board may still not keep up (tight curves), with what to do.

### Added: Ginger One maintenance guide (German and English)
- `README GINGER 01 MAINTENANCE GUIDE GERMAN.md` / `ENGLISH.md` next to the Ginger quick start guide: what to do when the Z axis only hums (oil and grease the lead screws, level the frame by hand, first run without homing), bed levelling and Z offset, the upper heating zone (set 240-250 degC for a real 205-210 degC), saving settings in Marlin, nozzle change, maintenance intervals and open points.
- The quick start guide links it from its contents, the heating system, bed levelling and two new rows of its problem table.

### Added: Example 0 - How Grasshopper Works, and a note HOW IT WORKS in every example
- `Example 0` (Quick Start section, Grasshopper 1 and 2) is for people who never used Grasshopper: eight short steps (moving around, components and their colours, wires, values, your own part, looking at results, saving files, what to do when nothing happens). In Grasshopper 1 a small live chain stands beside it (a part, a slider, `Easy Slicer`, the report), every piece labelled; drag the slider and the path changes.
- Examples 1 to 8 each have a yellow note HOW IT WORKS / SO GEHT ES on their left (Grasshopper 2: a text note): what you see, what to try first, how your own part gets in, where the file goes.

### Added: CNC - Easy Mill (Grasshopper 1 and 2)
- The simplest way to mill on the Zünd G3: model and measured plate in, a status line and the PLT out. Cutters, magazine places and holding are chosen as at the FH Münster machine (R206-A roughs, ball 6 mm by hand, cut out with 4 tabs up to a 22 mm plate, a thicker plate keeps the part). Same engine and messages as CNC - Rough and Finish. Tested with a 20 mm plate (cut out, about 56 min), a 40 mm plate (stays in the plate) and a plate too small (STOP with the size needed).

### Changed: Weber DXR25 extrusion factor 1.0, Weber nozzle table, lessons of the machine test
- The DXR25 machine profile uses factor 1.0 (was 1.128, an old Cura value): of the three walls printed on 30.11.2026 (PETG, 230 degC, D3mm_lang) the 1.0 wall was clean, 1.128 and 1.258 bulged. Measure the wall and refine.
- `Installed Nozzle` names the Weber nozzle and its effective outer diameter (D1/D2/D3/D4/D6/D8mm_lang: 2/3/4/5/7/9 mm, from the machine's nozzle table).
- `docs/lessons/2026-11-30-weber-machine-test.md` (and `.de.md`): what happened at the machine, why, what the plug-in does now, what to watch.
- Example `Head (Robot, DXR25).gh`: Min Layer Time 20 s, short laps 30 s, Min Speed 10 mm/s, fan 100 %, PETG 230/80 degC, 3 mm nozzle (45 s and 5 mm/s were far too slow; the head bulged).

### Fixed: first layer speed and material on leaning laps (Ginger head)
- Ginger One: Machine G-code warns when the first layer lies lower than 1.8 mm (best 2 mm; closer, the pellet nozzle drags over the bed). The Ginger head examples now start at 2.0 mm (2024: 0.9 mm).
- `First Layer Speed` may again be faster than the print speed (from 2.0.4 it was capped at it): the Ginger head lays its brim at 25 mm/s again, as in 2024, instead of 11.1 mm/s. A speed set for a kind of line in Print Tuning still caps it.
- Paths that follow the surface (shell law): the bead-room step of Start and End no longer counts the lap directly below as taken. The bead height is already the height above that lap, so from 2.0.1 the leaning laps lost material twice: on the leaning laps 3 to 5 %, at the crown up to two thirds (E/mm 0.28 instead of about 0.5). Flat layers are unchanged (path tests: 1 443 cases identical).
- Example `Head (Ginger One Klipper, non-planar).gh` now prints the head with the numbers of the 2024 print, like the Marlin example: bead 4 mm, layer 1.75 mm, first layer 0.9 mm at 25 mm/s, 11.1 mm/s, Min Layer Time 40 s, brim 7, the same head (before: 50 mm/s and no Min Layer Time, about 4.5 s per lap).

### Fixed: blob and strings where the first layer turns into the second (pellet extruders)
- Seen on the head printed on the Weber DXR (30.11.2026): where the flat first layer ended, the material dropped from a full bead to nothing and the speed from 20 to 5 mm/s at once (the second layer slowed for Min Layer Time). A pellet extruder cannot follow that: it pushed out a blob and pulled strings.
- The first climbing loop of a spiral, and the first ramp of flat layers, now start at 40 % of the layer height instead of from nothing.
- Speed changes between printing moves are gradual (at most the print speed over ten bead widths, 50 mm for a 5 mm bead): the path slows down before a slower stretch and speeds up after it. On the head the volume rate now falls from 150 to 39 mm3/s over the last 50 mm of the first layer, then 15 mm3/s at the start of the second (before: 150 to almost 0).
- Brim rings are joined on a slant through their gap instead of a square step with two tight turns.
- Path tests (117 cases): moves without extrusion 673 -> 610; the doubled length the test counts at seams 65 -> 97 mm (the ramp now starts 0.4 layer heights up, which the test counts as the same height).

## [2.0.6] - 2026-11-30

### Changed: milling messages that say what to do
- Every message of `CNC - Rough and Finish` and `CNC - Plate` was rewritten as: what is wrong, with the numbers, and what to set where. They are German when the canvas is German (naming the inputs as the German canvas does: Dicke, Halterung, Zustellung ...), English otherwise (`Lang.Say`, the first messages in two languages; the other runtime messages follow).
- The component shows the reason itself: "STOP: plate too thick for the cutter" / "STOPP: Platte zu dick für den Fräser" instead of "STOP - read the report".
- A part cut out without tabs on purpose (Hold 'Cut out, loose') gets a remark, not a warning.
- For students: three rules for the plate (22 mm reach, thicker plates stay in the plate, a frame of 10 mm plus the cutter) in the help of the CNC Quick Start and in the Zünd guide, with a table of the messages and what to do.

### Fixed: how deep a Zünd bit reaches, and how much it takes per pass
- A bit reaches only as deep as its cutting edge: the 6 mm R206-A, the longest bit at the FH Muenster, goes 22 mm into the material (operator, 30.11.2026), not 35 mm as assumed for surface milling. All built-in bits now reach their cutting length (R204-A 14, R202-A 6 mm ...). The error for a deeper plate says what helps: a plate of at most 22 mm, or 'Stays in the plate' with the relief within 22 mm of the top.
- How much material a cutter takes in one pass is `Step Down` on `CNC - Cutter`, per cutter. The report now says it for each cutter ("'R206-A' takes 6 mm per pass (automatic: 1 x its diameter for Foam ...)"), and the finishing cutter uses its own Step Down where it is set (before, the rest pass took the roughing value).

### Changed: the exit move runs at print speed
- Moves after the last bead (sideways off the part, then up) ran at travel speed (Max Speed, 200 mm/s: F12000 in the DXR, $VEL.CP 0.2 in the KUKA program). On the Weber DXR that was much too fast right beside the soft bead (30.11.2026). They now run at the print speed, in G-code, DXR and the robot programs alike.

### Fixed: file names the Weber control can read
- On 30.11.2026 the Weber control stopped a program because its name had 76 characters ("Länge des Strings überschritten", cut at 50) with spaces and brackets. Machine files (.dxr, .gcode, .nc, .tap, .plt, .script) are now always saved with a safe name: only A-Z a-z 0-9 _ -, one dot before the ending, ä ö ü ß as ae oe ue ss, spaces as underscores, at most 45 characters (start and end kept, so numbered files stay apart). The default name is now e.g. `DXR_2611301426_Twisted_tower_2300g_62min.dxr`. The Saved message shows the name written.
- DXR File Health Check: names over 50 characters are NO GO, spaces give a warning, the default Max Filename Length is 45.
- The same run also showed `Index außerhalb des gültigen Bereichs [number: 0]` in the control's `GCode_ReadConfig`. Our .dxr differed from the files of Weber's own postprocessor: Mac line ends (LF) instead of Windows (CR LF), UTF-8 with an ü in the last line, and the header line `number of rows in org. file` instead of `org. Gcode`. Now .dxr, .src, .dat, .nc and .tap are written with CR LF, and all machine files in plain ASCII (ä ö ü ß as ae oe ue ss, ° as deg); the header line is written as Weber's. Confirmed on 30.11.2026: the same program with a short name, CR LF and ASCII (`T1_Probelauf.dxr`) ran.
- `DXR File Health Check` (GH1 and GH2) now also checks .dxr, .src and .dat for Mac line ends and non-ASCII characters (NO GO) and for the old header line (warning). The rules are in the READMEs (Machines, Troubleshooting) and in the KUKA troubleshooting guide (EN, DE). The DXR Viewer shows the same problems in red.

### DXR Viewer for macOS and Windows
- `tools/dxr-viewer-windows`: the same viewer for Windows 10 / 11 (one .exe, .NET Framework 4.8): 3D view, layer slider, info line, Weber warnings, *Open with* for .dxr. Its reader gives the same numbers as the Mac one for all test files; the window has not been run on Windows yet. Both viewers warn in red where the Weber control would refuse a file, and are packed for download with instructions (`tools/dist/`).
- New `tools/dxr-viewer-macos`: a small Mac app with Quick Look. Space bar on a `.dxr` file in Finder shows the path in 3D with a layer slider, file icons show the part. It also shows moves, layers, size, time from the file, temperatures and fan, and warns about NaN values and moves below Z 0. Tested with the Weber files of the machine test (1 to 423 layers, up to 260,000 lines, read in 0.1 s): layers and times match the file headers.

### Added: English and German
- LARGER.slicer speaks English and German (Grasshopper 1 and 2): names and descriptions of the components, of their inputs and outputs, and the settings drawn on the components (labels, choices, on/off). English stays the source in the code; the German texts come from one table (`Text/de.tsv`, terms in `Text/GLOSSAR.md`). A text the table does not know stays English.
- In German, the words German 3D-printing users say in English stay English: Slice/Slicer, Layer, Wall, Seam, Toolpath, Infill, Support, Skirt, Brim, Travel, Retract, Coasting, Prime, Z-Hop, G-Code, non-planar, Spiral (Vase). A bead is a Bahn.
- New component Language (Utilities): Automatic, English or Deutsch. Automatic follows the language of Rhino (Grasshopper 1) or the interface language of Grasshopper 2. The choice is kept per user on this computer (`LARGERslicer/language.txt` in the application data), not in the file, so opening a file from someone else does not change it.
- Grasshopper 1: a change acts at once, on the tab, in the search and on the canvas. Grasshopper 2: placed components and the open document change at once; the tab and the search after a restart.
- Grasshopper keeps the names of components, inputs and outputs in the .gh file. LARGER.slicer therefore renames them when a file is opened: a name that is the English or German text of its place becomes the one of the current language; a name typed by hand stays. Files keep opening in both languages, and GUIDs are unchanged.
- Messages while calculating (errors, warnings, remarks, the text under a component) and the Report, Info and Status outputs are German too, for every component (printing chain, robot and UR, CNC and Zünd, DXR tools, formwork, curves, research), about 3 000 texts; also the group names on the tab (after a restart), the Control Panel's headings and the context menus of Grasshopper 1. The core keeps writing English (code and tests read it); a text turns German where it leaves for the canvas, numbers with a decimal comma (0,82 mm). Files for machines (G-code, DXR, KRL, UR, PLT, CSV) always keep the decimal point: all example files give the same machine files in English and German.
- Fixed: in German the Control Panel did not find Path Check, its Report and the other components it reads (it looked for the English names). It now finds them by their English name in both languages.
- Still English: about one line in ten is German only in part, where the code puts a line together from pieces the table does not know yet, and the context menus of Grasshopper 2.

### Changed: Quick Start, one example at a time
- Quick Start has its own section on the tab with one component per example: Example 1 (flat layers to the machine) to Example 8 (vase with a surface pattern), and Example 9 (milling on the Zünd, before CNC - Quick Start). Each places only the chain of its own example (for example 7: Print Settings, Slice, Walls, Continuous Path, Start and End, Path Check, Non-Planar Check, Machine, Machine G-code, Printer Simulation, Control Panel and Result), with the print settings only where the example uses them and without the general title, instructions and print bed; what an example takes from another (the robot cell of example 3) comes along as its own group. Quick Start - All Examples places all eight as before. Grasshopper 1 and 2.
- Example 7 (Non-Planar Head) now writes for the Ginger One with Marlin, as the Ginger runs it, instead of Klipper: the Klipper profile calls START_PRINT and END_PRINT macros that Marlin does not know and writes E as volume (factor 1.0 instead of 0.21, about five times too much material on a Marlin Ginger).
- Every example now plays its print with the machine in the viewport and a slider "Animation (0 = start, 1 = end)": examples 2, 4, 6 and 8 on the Ginger One (Printer Simulation), examples 3 and 5 (layers that lean) on the robot of the FH Muenster cell (Robot Simulation), example 7 on its Ginger, example 1 on the robot as before. Play still runs it by itself.
- An input set in a Control Panel shows a small green dot instead of the sign with two slider lines.

### Added: gaps in solid layers closed with a narrower bead
- Where a solid fill (bottom and top layers) leaves room narrower than a bead spacing, the line now goes on into it with a narrower bead, never narrower than the nozzle (the Installed Nozzle, or 0.6 x the bead width when none is given): the contour fill lays one more ring of a narrower bead where the next full ring does not fit (between the rings of an outline and those of a hole, in a pocket), and gaps beside the line get a narrow side trip that returns to the line. The narrower bead gets less material in G-code, DXR and robot programs (the extrusion follows the width of every point).
- Measured on 13 shapes x 3 bead widths x 3 patterns (tests/PathBench, Gaps.cs): the area of the first two layers that no bead covers falls by 14 to 32 % (bead 3 mm: 2.6 -> 2.3 %, 5 mm: 4.4 -> 3.0 %, 8 mm: 6.4 -> 5.0 % with Auto; contour fill 8 mm: 8.0 -> 5.7 %); a tube by 65 %, a round cylinder by 35 %, an L shape by 39 %. The slicing sweep (117 cases with solid layers): travel moves 670 -> 673 mm in all (single cases +-1), double material 101 -> 65 mm, no new crossings.
- Zigzag fill: the first and the last row now lie half the overlap inside the fill region instead of on its edge. On a round wall the row on the edge had no length and was left out, so a lens about one bead spacing high stayed empty next to the wall; now that row is printed. On a straight wall it overlaps the wall bead by half the overlap instead of the whole.
- Not closed yet: the small corners of zigzag turns (narrower than the nozzle), and pockets in the middle of a contour fill that no ring passes on both sides.
- Print Settings: GapFill can be switched off in code (PrintSettings.GapFill) for comparisons.

### Added: two more ways to close gaps in solid layers (research, off by default)
- EvenFit (PrintSettings.EvenFit): the rows of a zigzag and the rings of a contour fill are laid as far apart as the room needs, and every bead is as wide as its pitch plus the overlap (between the narrowest bead and MaxWidenFactor x the bead width), instead of the same bead everywhere. Measured (tests/PathBench, Coverage.cs, 5 shapes x 6 bead widths 4 to 20 mm): open area of solid layers 2.5 % with GapFill, 2.7 % with EvenFit and GapFill, so it hardly changes anything: the gaps are at the ends of zigzag rows and in the middle of a contour fill, not in the row spacing.
- GapWiden (PrintSettings.GapWiden, MaxWidenFactor = 1.8): what is still open after GapFill gets the nearest stretch of the fill line laid wider (more material per mm, at most 1.8 x the bead width, fading back over one bead width); the line does not move. Open area 2.5 % -> 1.2 %, no new crossings, but uneven bulges at row ends and turns and more moves without material inside the part (234 solid-layer cases: 1 598 -> 2 956 mm), so it stays off.
- Bead room (Start and End) judges a bead laid wider than the bead width as a normal bead towards its neighbours, so it does not take back what GapWiden adds.
- Report and pictures: tests/PathBench/ABDECKUNG.md.
- Print Settings (Grasshopper 1 and 2) has one new input, Gap Fill: Narrower line (default, as before), Even spacing, Wider line, Off.

### Added: solid pattern Growth (research)
- Bottom and Easy Slicer (Solid Pattern) offer a fourth pattern, Growth: one closed line grows inside the room by differential growth, like the curve-growth definitions in Kangaroo (Collide at 0.92 x the bead spacing, Length, Angle, a boundary goal, edges split where the line has room on one side), is smoothed at the end and opened where the layer should start.
- Coarse to fine: Collide distance and edge length start at three times their final size and shrink to it, so a few large folds fill the room first and then fold finer. The growth stops when no sample of the room lies farther than 0.7 bead spacings from the line. A point near the edge of the room is pulled onto it, so the line runs along the wall.
- A point only moves if its edges then cut no other edge, so the line never crosses itself; where the room is in pieces, or the line would cross anyway, the contour fill is used and the component says so.
- Measured (Coverage.cs, 5 shapes x 6 bead widths 4 to 20 mm, 2 walls, 1 bottom layer): open area 1.8 % on average (contour fill with GapFill 2.9 %, zigzag 1.7 %), and much more even from shape to shape: from 12 mm bead width on it closes what the contour fill leaves in the middle (e.g. oval 16 mm 0.7 % instead of 7.3 %). Triple-covered area at most 1 %. 0 to 22 s per layer (most for 4 mm beads).

### Added: the nozzle that is installed
- Print Settings and Easy Slicer have a new row Installed Nozzle (1 to 10 mm, flat or pointed), like a tool in a tool changer. Unlike the Nozzle Preset it does not change bead width or layer height: it warns when the bead does not suit the nozzle (a flat nozzle lays 1 to 1.8 x its diameter, a pointed one 0.7 to 1.3 x; e.g. 3 mm flat: 3 to 5.4 mm), Path Check reports the metres of path whose bead it cannot lay, and gaps in solid layers get no bead narrower than it. Grasshopper 1 and 2.

### Added: materials per machine
- A material file may hold values for one extruder or machine: "for Ginger One: nozzle = 210-215" (feed zone, zone 1 to 3, nozzle, bed, factor). The Material component has a new input Machine: with a machine connected it takes those values, and Temperatures says which temperatures the machine's file sets (M104 / M109 or {nozzle}, M140 / M190, {bed} or BED_TEMPERATURE in its codes) and which are set on the machine itself. Ginger One (Marlin): the file sets none, all on the control panel; Ginger One (Klipper): the bed through START_PRINT. Without a machine it says how the Weber DXR gets them (Machine Settings, Machine Settings Extended).

### Changed: the Slicer tab, sorted by what a component works on
- The Slicer panel holds only the chain from the part to the machine, in seven groups in the order you connect them: 1 Start (Easy Slicer, Path Planner, Control Panel, Result), 2 Settings (Print Settings, Print Tuning, Machine Profile, Material, Material Factor, Design Rules, Print Bed), 3 Layers, 4 Walls and fill, 5 Path (now with Weave Zones, Weave, Shape Field, Reshape Path), 6 Check (Path Check, Non-Planar Check, Multi-Axis Check, Path Heat), 7 Output (now with Extrusion and Speed, Import G-code, Reshape Code).
- New panel Curves: the tools that turn a curve you draw into one print line, without slicing a part (Curve Continuous Infill, Curve Fill Zigzag, Curve Wall and Zigzag, Curve Fill Cells, Curve Join and Order, Curve Uncross, Curves to Layers, Layers to Curves). This is the difference to the Infill components of the Slicer panel, which fill the layers of a sliced part. Curve Continuous Path, Curve Fill Contour, Curve Fill Euler, Curve Fill Cross Lines, Curve Bridge and Join Open Contours do what the first three do: they are hidden now (old files still open them).
- New panel Research: Compare Variants, Weave Variants, Weave Test, Joint Data and Material Field.
- Only the place on the tab changes: names, inputs and the components in saved files stay as they were. Grasshopper 1 and 2.
- Own icons, drawn like the others (light body, dark edge, the group colour): Example 1 to 8 (each with what it shows and a small play sign), CNC - Tool Magazine, CNC - Cutter Library, CNC - Save Cutter and Path Heat (they shared an icon before); Control Panel, Result and Fan Schedule redrawn in that style (they sat on a dark chip).

### Changed: Design Rules in plain words
- The outputs CO90, CO45 and LW45 are now Wall Thickness, Wall Thickness 45 and Bead Width 45; the descriptions name the CEAD terms and formulas.

### Added: CNC - Tool Magazine
- New component CNC - Tool Magazine (Grasshopper 1 and 2): what is loaded into the Zünd, the cutter in each of the 8 places of the tool magazine (XX351,11 to 18), chosen from the list or, for an own cutter, connected from CNC - Cutter with its place. Default: the machine of the FH Münster as on 30.11.2026: place 1 2 mm, 2 3 mm, 3 4 mm, 4 6 mm (R202-A, R208-A, R204-A, R206-A assumed), 5 engraving bit (E6-A), 6 empty (10 mm holder), 7 V-groove bit (R141-A), 8 empty (10 mm holder), 9 the lock pin; specialty holders in places 5 to 8. The places can be changed on the machine at any time: set them here as they are. There is no ball cutter in it: finishing with a ball cutter is a change by hand.
- CNC - Cutter and CNC - Rough and Finish have a new input Tool Magazine: the place of every cutter is taken from there. They warn when a cutter is not loaded (naming the free places) or when the place set on the cutter holds another one, and the report of Rough and Finish says where each cutter sits.
- CNC - Quick Start places the magazine and wires it to both cutters and to Rough and Finish.
- `Zünd Rough and Finish (height model).gh` and Example 9 follow the loadout of 30.11.2026: R206-A from place 4 (XX351,14; it was place 3, where the 4 mm bit sits now), the ball 6 mm changed by hand (bit 1; it was place 4, where the 6 mm flat bit sits). Both report READY, about 34 min, 2 changes of the cutter.
- CNC - Tool Magazine holds the whole machine: the module in each of the 3 slots of the beam (UM-ZS, UM-ZP, RM-A) with its tools in order (SP 11 to 33), and the ARC with its specialty holders in places 7 and 8. The router's tool number (SP) comes from the slot of the router module. Without settings it shows a guess of the FH Münster machine (the bits and tools of the 2025 offer) and says so.
- More Zünd bits: R207-A, R208-A, R209-A, R141-A (V-groove) and E6-A (engraving, 92 degrees), with article numbers, flutes and overall length. CNC - Cutter offers them as Cutter 8 to 12; V bits are refused for roughing and finishing.
- CNC - Cutter Library (all cutters, built-in and saved, taken by name) and CNC - Save Cutter (saves a cutter of your own as a text file in Documents/LARGER/Cutters).

### Fixed: older files
- Files saved before a component got further inputs no longer show "Input parameter chunk is missing. Archive is corrupt": the new inputs are left out while the file is read and put back with their defaults (all slicer and CNC components of Grasshopper 1).

### Fixed: one line, no crossings (found by the path tests in tests/PathBench)
- Wave, Truss and Meander infill in parts with openings and two or three walls: the wave took the outer walls of an opening as its goal too, so the line ran along a wall twice (the second time without material) and crossed itself. Now only the innermost wall of an opening borders the infill; the opening's other walls are joined to it by a bridge first and come along into the line, so no travel move to them is left. Where that would leave more pieces, the old way is kept.
- Walls: a further wall in a room narrower than one bead spacing (the walls from both sides meet, e.g. a tube wall that holds fewer walls than asked for) is left out instead of printed half on itself in pieces with travel moves between them (R3). Only whole pieces are left out. The component says where.
- Continuous Path: walls are joined by bridges on layers with infill too (they were reached by a step at the seam, and on domes and vases these steps crossed each other). Such layers stay flat and never become part of a spiral. A bridge first looks for a place where both its lines keep one bead spacing from every other line and from each other; only if there is none it takes any place where it crosses nothing, as before.
- Ginger G-code warns when the path leaves the bed of the Ginger One (1000 x 1000 x 1000 mm), as Machine G-code does.

## [2.0.5] - 2026-11-26

### Changed: Grasshopper 2 finds LARGER.slicer by itself
- Rhino 9: both plug-ins (Grasshopper 1 and 2) keep the line in Grasshopper 2's CustomPluginInclude.txt on the installed version of the package (packages/9.0/LARGERslicer/<version>/gh2), so after an update Grasshopper 2 loads the new one at the next start. An old line of LARGER.slicer is replaced, other lines stay; a copy of your own outside the packages wins.
- SETUP installers (Mac and Windows): with Rhino 9 on the computer they install LARGER.slicer for Rhino 9 and write that line, so Grasshopper 2 loads it from the first start on.
- The Grasshopper 2 plug-in refuses to load in the Grasshopper 2 preview of Rhino 8 (it is built for Rhino 9) and says so.

### Fixed: safety
- UR: the TCP of an own tool (Robot Tool "Own tool") or of the AE20 on a UR, given as for the KUKA and the Robots plug-in (Z from the tip back into the tool), is now turned so Z points out of the tool; it was reversed.
- UR: Upload to robot sends only a program that is OK. Its message now says what happens: the robot runs the script at once (an e-Series only in remote control), the FH start code first asks for compressed air. The hidden UR Program sends once when Upload turns true.
- UR: the approach moves to the solved joint angles (`movej([...])`) instead of `get_inverse_kin`, so the robot moves in the configuration that was simulated.
- UR: new checks for the wrist singularity (axis 5 near 0) and the joint speed against the model's limits; the Report says NOT RUNNABLE or TOO FAST, and names what is not checked on a UR (collisions, external axes, work base). Robot Cell warns which inputs a UR ignores; Robot warns when a Library file overrides the chosen UR model.
- Robot Program: output "KRL" is now "Code" (KRL or URScript); the UR arm is drawn in Robot Program too.
- Machine G-code and Ginger G-code: moves down onto the part or the bed (the first plunge too) run at print speed as the engine plans them; they ran at full travel speed.
- Machine G-code warns when the machine's extrusion profile replaces a Machine Profile set in Print Settings. Material Factor says to set a calibrated factor as Extrusion Factor on Machine when you write with Machine G-code.
- Robot Program with the AE20 (Weber) and a toolpath that carries the Ginger or a filament profile uses the Weber DXR25 profile (1.128) and says so; with another foreign profile it warns. Quick Start example 1, Output B, therefore writes correct DXR values (before: the Ginger factor 0.21, about 5.4 times too little). Toolpath to Robot Lines warns about a foreign profile and writes the "; layer N" tag, so DXR layer changes and the Fan Schedule are right on non-planar paths.

### Fixed: calculation
- Layers to Curves gives the real (mapped back) contours of non-planar layers (Grasshopper 1 and 2); Curves to Layers uses First Layer Height for the first layer and the real plane spacing.
- Non-Planar Check and Multi-Axis Check use the same bead-height limit (0.8 x bead width, calibrated on the printed head V2; a Max Layer set by hand wins). Both give NaN, not 0, for points they could not measure; Path Heat greys NaN and leaves it out of its range, and every Path Heat legend gets its own place.
- Design Rules: new optional input Settings (Print Settings): bead, layer, nozzle and overlap come from there, so CO90 is exactly what Walls prints. Output "Layer Height" is now "Layer Range". Print Settings warns about the layer height above 0.6 x bead width (as Easy Slicer).
- Walls, Position "Outside" with more than one wall: the extra walls go outward (they went inward).
- Infill Wave passes the layers through with a warning when Depth is too small, instead of emptying the chain.
- Bottom Fill: new input Top Layers (solid layers that close the top). Its row default is now 1 bottom layer.
- G-code to DXR: connected Machine Settings win over the temperatures in the G-code header and keep the Fan Schedule. Fan Schedule in Extended format writes V.E.GLOBAL[3] on the 0-255 scale of Fan Speed (percent x 2.55).
- Reshape Path: its built-in check also judges the flow limit and names its tilt and turn limits. Compare Variants: new inputs Flat Layers and Roof (as Reshape Path); it no longer writes made-up step numbers into Reshape_Log.csv.
- Control Panel shows Infill Ribs, Cells, Chambers, Sketch, Support Fins, Envelope and Print Tuning; Grasshopper 2: the Machine Profile and Machine rows fixed. Result shows the report line of Easy Slicer.
- CAD Package Export writes STEP and IGES through a hidden document (the open Rhino document is no longer touched), exports once per switch-on and notes open Breps.
- First Layer Speed is always mm/s (no silent mm/min guess); Grasshopper 2 warns when a speed above 1000 is read as mm/min.
- Grasshopper 2: curve inputs take lines, polylines, arcs and circles (Curves to Layers, the exit curve of Start and End, Infill Ribs and Sketch, the attractors of Surface Pattern). Machine and Material remember the chosen name, so a new .machine or .material file no longer switches a saved definition.

### Added
- **Print Tuning** (Slicer tab, Start; Grasshopper 1 and 2): between Print Settings and the slicer components. Speeds by line type (Wall, Infill, Bottom, Skirt, Support; mm/s, 0 = print speed), Coasting (mm: the extruder stops this early before every stop or travel move), Prime (mm of bead extra after a stop), Travel Lift (mm Z-hop on G-code machines). Machine G-code, the DXR and the KUKA program follow it.
- Fan Schedule also takes a G-code Machine: Machine G-code then writes M106 S0-255 / M107 after the layers instead of the machine's own fan lines.
- CNC - Cutter: Cutter 6 = own flat, 7 = own ball cutter, with new inputs Diameter, Cutting Length, Max Depth, Spindle Speed, and Module (11/21/31) for every cutter. "CNC - Own Cutter" is hidden (old files still open).
- Infill Ribs filters crossing curves itself (as Infill Sketch did) and has the rows Spacing and Meet; Infill Sketch is hidden (old files still open).
- Surface Pattern: Pitch 0 (the new default) = three bead widths.
- Grasshopper 2 now also has the Formwork tab (9 components), CAD Package Export, Path Heat, DXR Width Preview, DXR E Remap, G-code Diff Check and Surface Thickness Heatmap; Robot Simulation has Play and Film Length; Quick Start puts a Control Panel and a Result beside every slicer example and writes Output A with Machine + Machine G-code.

### Changed: names and places (GUIDs unchanged, old files open)
- "CNC Utilities 01" to "08" are the tab "Formwork": Formwork - Orient Part, - Dimensions, - Board Layers, - Split Joint, - Milling Depth, - Raw Block, - Fixtures, - Bill of Materials, - Export (the steps are in the descriptions). The text of Fixtures is corrected: it shortens the boards, it does not mill pockets.
- DXR tab, second row (moved from Utilities): DXR Variable Width, DXR E Remap (was GCode E Remap MultiPart), G-code Diff Check (was G-Code Diff Check), DXR Width Preview (was Fast GCode DXR Preview), Surface Thickness Heatmap. "DXR GCode Postprocessor" is "G-code to DXR". "Safe Component" is "Save Text File" on the Export tab.
- Hidden: Ginger G-code (use Machine + Machine G-code, as Quick Start does), CNC - Program and CNC - Cutter Selector (use CNC - Rough and Finish and CNC - Cutter), Super Printpath Preview, RTree Closest Point, RTree Sort, Feedrate Calculator, Fast Deconstruct Point, Desktop Path, Date Timestamp. Found only by search: Curve Continuous Path, Curve Fill Contour, Curve Fill Euler, Curve Fill Cross Lines, Curve Bridge (they do what Curve Continuous Infill, Curve Fill Zigzag and Curve Join and Order do).
- Inputs: Slice and Easy Slicer "Start/End Layers" is "Sacrificial Layers"; the integer "Nozzle" of Print Settings and Easy Slicer is "Nozzle Preset"; the integer "Machine Profile" of Easy Slicer (and of Print Settings in Grasshopper 2) is "Profile Preset"; DXR Generator "Speed" is "Feed (mm/min)"; Grasshopper 2 Robot Program output "Speed" is "Feed".
- Nicknames: Machine Profile "Profile", Machine Settings "DXR Set" and "DXR Set+", Printer Simulation "PrintSim", Robot Simulation "RobotSim", Continuous Path Bridge "Bg", Material Factor F0/F1.
- Note to 2.0.4: UR Cell, UR Program and UR Simulation are hidden; use the Robot chain (Robot → Robot Tool → Robot Cell → Robot Program → Robot Simulation).

### Examples
- Moved to `EXAMPLE FILES/99 - ARCHIVE/`: the old states of the house definition (was `00 - Archiv & WIP`), Multiaxial Weber Robot (1.0), the WIP scripts (was `01 - WIP - PRINTER GH SCRIPTS - NEW FEATURES`), the Weber DXR20 robot system simulation, `UR5slicer.gh` (Robots plug-in), the old Zünd HPGL PLT MSA file (CNC - Program), and the first house definition from SETUP (now `LARGERslicer Weber Robot and Ginger V1 (Robots plug-in).gh`). SETUP keeps V2, the file for students and the Extrusion Factor Test.
- Folder `00 - ZUENDT - 3D CNC MILLING` is now `00 - ZUEND - 3D CNC MILLING`. The head files are `LARGERslicer - Head (Ginger One Marlin, non-planar).gh` and `LARGERslicer - Head (Ginger One Klipper, non-planar).gh`. Machine templates: `Template Gantry` and `Template Bed Slinger` (were `My Gantry`, `My Bed Slinger`).
- The UR5 is shown in the file for students (example 06) with the Robot chain.

### Documentation
- README, README.de, the developer handbook (`docs/`), the SETUP and example guides, the Grasshopper 2 README, the component overview and the website pages follow these changes. `docs/UR5.md` describes the UR on the Robot chain.

## [2.0.4] - 2026-11-25

### Changed: one Robot chain for KUKA and UR
- Robot has a choice "Robot": KUKA KR120 or a Universal Robots arm (UR3, UR3e, UR5, UR5e, UR10, UR10e). Robot Tool has presets: AE20 extruder (Weber DXR25, KUKA), clay extruder V2, pen holder, wool spinner (UR5). Robot Cell, Robot Program and Robot Simulation then do the rest: KRL for the KUKA, URScript with Save script and Upload to robot for a UR. UR Cell, UR Program and UR Simulation stay in old files but are no longer in the toolbar.
- New icons for Control Panel, Result and Fan Schedule.

### New in Grasshopper 2 (Rhino 9)
- Control Panel and Result: the main settings of every LARGER component in the group, drawn in the colours and fonts of Grasshopper 2. Click a setting to change it (switches flip, choices and numbers open a short list, "Type a value ..." takes any number); a wire into an input wins and the row shows what the wire gives. The input panel (right click) switches to every setting. Result shows the verdict of the checks and a button for every file to save, and for Upload to robot.
- Robot, Robot Tool, Robot Cell, Robot Program and Robot Simulation take the Universal Robots arms as in Grasshopper 1 (Robot: KUKA or UR3 to UR10e; Robot Tool: presets; Robot Program: URScript, Blend, Robot IP, Upload). Checked: the UR5 with the clay extruder gives the same program as in Grasshopper 1 (4908 points, all reached, about 8 min).
- Fan Schedule.

### Removed
- CNC - Relief: the Voronoi pattern (it could stop Rhino). Files saved with a pattern after it are renumbered when they are opened, so they keep their pattern.

### Fixed
- DXR: the feature subprograms are called as the Weber software calls them (`L wall_sub.nc`, `L infill_sub.nc`, `L skin_sub.nc`, `L skirt_sub.nc`); 2.0.3 and older wrote `L L_wall_sub.nc`, which the controller does not find.
- UR clay extruder V2: the tool centre point was set without the 90° turn the UR flange needs (about 170 mm off in 2.0.3). It now gives the same set_tcp as the Robots plug-in.
- Control Panel and Result: a saved file with a panel showed "failed to deserialize" when opened; the panels now build once the file is read.

### Examples
- Beispiele für Studierende: explanations in short steps (Was passiert, Ausprobieren) that match numbers ① ② ③ at the components, the Control Panel right after the part, a heading on every example, the UR5 on the Robot chain, and a new example 07 "Fräsen mit der Zünd" (topography in a plate, rough, finish, cut out, PLT).

### Changed: UR arms as Universal Robots draws them
- UR Cell and UR Simulation show the real arm: the models of UR3, UR3e, UR5, UR5e, UR10 and UR10e from Universal Robots' own description (ur_description, BSD-3-Clause, see THIRD-PARTY-NOTICES.md), placed by its joint chain. Checked: over 300 random poses per model its flange lies where our kinematics puts it (0.0000 mm). The tool is still drawn plainly.

## [2.0.3] - 2026-11-25

Version 2.0.3: the UR5 without the Robots plug-in, the fan by layer for the Weber DXR, and a file of examples for students.

### Added: Universal Robots without the Robots plug-in (Robot tab)
- **UR Cell**: UR3, UR5, UR10 and their e-series (Denavit-Hartenberg values of UR), the tools of the FH Muenster UR5 (clay extruder V2 with its nozzle beside the flange, 2.5 kg; pen holder with the pen length; wool spinner) or an own tool, where the robot stands (Base) and the plate the print lies on (7 to 24 mm).
- **UR Program**: a print path becomes URScript: set_tcp and set_payload, the question for the compressed air, the extruder switched on and off where printing starts and stops (digital outputs 0 and 1 as on the FH Muenster UR5; own code possible), movel at the speed of the path with blends that never overlap (the controller stops on overlapping blends), moves without printing at 50 to 100 mm/s, a joint move to the start. Checks that the arm reaches every point from the start pose (its own solver: the UR wrist is not spherical) and the payload. Save writes a .script file, Upload sends it to the robot (port 30002); the pendant asks Execute.
- **UR Simulation**: the arm and the path printed so far, by slider or Play.
- Checked: the flange with every axis at 0 where the pendant shows it (UR5: -817.25 / -191.45 / -5.49 mm), 200 of 200 poses solved back exactly, every point of a clay vase reached with the tool tip within 0.001 mm.

### Added: Fan Schedule (Weber DXR)
- Cooling by layer: off for the first layers, then low, later full (default off for 5 layers, then 30 %, from layer 11 70 %), with a ramp or own steps (5:30, 10:70, 40:100). Goes between Machine Settings and the DXR Generator, which switches the fan at the layer change as the Weber post processor does (V.P.VAR_fan, L fan_sub.nc).

### Added: examples for students
- `EXAMPLE FILES/LARGERslicer - Beispiele für Studierende.gh` (also in `SETUP` and on the release page): six explained examples in German (vase, box with a top, ornament in a drawn region, ornament around an attractor, fan by layer, clay vase on the UR5), each with Control Panel and Result, full names saved in the file.
- The Control Panel knows the main settings of UR Cell, UR Program and Fan Schedule; Result shows the reach of UR Program and the slider and Play of UR Simulation.

## [2.0.2] - 2026-11-25

Version 2.0.2: the Control Panel covers what is changed in practice, and looks as if it came with Grasshopper.

### Changed: Control Panel
- **Every typed setting:** besides the rows of the components, the panel offers every single number, whole number or true/false typed into an input of a LARGER component (bed and nozzle temperature, Extrusion Factor, Min Layer Time, Seam Gap, Flow, the values of Weave, Reshape, Surface Pattern ...). The main ones show at once, all of them under "Advanced". All 12 example definitions with a panel now have every typed setting in it.
- **Drawn as Grasshopper draws:** an input set by a panel carries a small slider sign at its left, where Grasshopper shows flatten and graft (its tooltip names the panel). The panel's name sits in a dark capsule like a component's message. Selected, the panel frames everything it sets with a dashed line and joins it with a dashed curve shaped like a wire. The coloured bars of 2.0.1 are gone.
- **Several panels:** a panel in a group sets that group; a panel over the whole canvas leaves out groups that have a panel of their own.
- **For optimisers (Galapagos):** right-click a number or choice in the panel, "Slider for an optimiser (Galapagos)", or use the panel's menu for every setting shown: a real number slider goes into the input, in a column beside the panel and in its group. The panel shows the slider in the setting's place. Delete it and the panel sets the value again.

## [2.0.1] - 2026-11-24

Version 2.0.1: prints without double material at seams and links, travel lifted over the print, and two components for people who want the print, not the wiring.

### Added: Control Panel and Result (Grasshopper 1)
For people who want the print, not the wiring: two components without wires that sit beside a definition.
- **Control Panel** shows the settings of every component in its group, sorted as the definition runs: the main ones (bead, layer height, speed, nozzle, layers, walls, bottom, mode, skirt and brim, cell, printer; plate, cutters and milling for the Zünd), every setting under "Advanced". A value goes into the input it belongs to, as if typed there (with undo); the components then carry a bar in the panel's colour instead of their own rows, and their inputs stay free for wires. A wired input shows in the panel with the value the wire brings, greyed out: the wire decides. Selected, the panel frames every component it shows and draws a line to it; its right-click menu lists them and switches each one off or on. Drag it by its coloured title bar or any heading. It switches Grasshopper to full names (Display > Draw Full Names), so "Bead W" reads "Bead Width". It also shows the sliders, value lists and toggles of the group, so it works for definitions with other plug-ins too. Outside any group it covers the whole canvas, group by group in their order, each group a heading that opens and closes. Delete it and the components show their rows again.
- **Result** reads its group: the verdict of the checks (Path Check with double material, the robot's reach and collisions), layers, path length, print time and material, the Save buttons of the components (G-code, KRL, DXR, PLT) and the simulation slider with Play.
- Quick Start places one of each for every example; the examples and the SETUP definitions have them at their left.
- A row on any component whose input has a wire is no longer drawn (the wire decides).
- The "Background: on" row is no longer drawn on the components (cut short it read "on"); calculating in the background stays in the right-click menu.
- Count rows (Bottom Layers, Top Layers, Walls ...) offer 0, 1, 2, 3, 4, 5 and the largest value as quick picks; 1 was missing before.
- The Slice Options component of 2.0.0 no longer docks beside Slice and is out of the toolbar (files with it still open): the Control Panel replaces it.

### Fixed: beads that take room (seams, links, layer changes)
A bead is not a line: it is a bead width wide and a layer height high. An audit of all Quick Start paths with that room found double material at seams and links; these are fixed:
- **Walls on layers with a bottom or infill** no longer run one bead past their own start before turning into the fill. They leave a gap of one bead (or Seam Gap) right beside the fill: the step into or out of the fill is short and square, and the skirt of the first layer comes into the wall's start as on a layer without fill. Seam Gap now works on these layers too.
- **Further walls of a layer** are reached by a square step of one bead spacing (no diagonal through both beads) and end one bead before their own start.
- **Links onto the next layer** grow from nothing to the full height (their bead lies on the layer below); a link along the top of the layer below into a ramp that grows from nothing does not extrude. Before, both printed a full bead.
- **Travel moves are lifted over the print** (up, across, down): moves longer than three beads inside the part, the travel from the skirt to a start further in, and the way back from the inner brim. Before they ran at print height across the beads.
- The first flat lap of a spiral is a wall (rounded and checked as one), not a bottom fill.
- Zigzag fill keeps its lines at least 0.9 bead spacing apart on small regions (before down to about 0.67).
- The link from the skirt and the exit keep a whole bead clear of the first and last layer (before half a bead).
- **Bead room while the path is made:** Start and End (and the Easy Slicer) check every move with width and height of its bead. A move that would lay its bead partly into beads printed before gets only the material its room takes (no material where almost all is taken); the component says how many moves and how much. Path Check counts with these flows. Measured: the curved wall examples 0.0 cm3 double material, a box with three bottom layers and two walls none.
- **A top needs something to lie on:** the Easy Slicer with Top Layers and no infill adds a grid four bead widths apart below the top (over an empty box the liquid plastic falls in), and the first top layer runs across the infill as it is printed: both directions are tried, the one with the shorter free span wins.
- **Round Corners no longer cuts infill away:** an arc in the infill may leave the path by about one bead, as on a wall (before two), and a tip where the path turns right back on itself stays sharp. Before, the cross pieces of a grid were rounded away and it printed as open channels.
- **Path Check** now looks at the room of the beads: "Double material" (a bead laid where a bead already is, with width and height, in cm3, with the places in the Crossings output) and "TRAVEL THROUGH THE PRINT" (a move without extrusion lower than the top of a bead printed before).
- Measured with the same rule on Quick Start "Input geometry and slicer": 1.9 -> 1.5 cm3 extra material; with three bottom layers 4.0 -> 2.4 cm3, with three bottom layers and two walls 9.5 -> 3.1 cm3. What is left is mostly the edge of zigzag fill on slanted outlines (the turn connectors are straight chords) and parts thinner than two beads.

## [2.0.0] - 2026-11-24

Version 2.0: so much is new since 1.3.1 that this is a new major version. Everything the lab prints and mills now runs on LARGER.slicer's own components (robot, cell, machines, checks, CNC) instead of the old mix with the Robots and Pufferfish plug-ins and native clusters. 1.3.1 stays available as the previous version.

### Added: machine templates you can shape (Machine, Grasshopper 1 and 2)
- `.machine` files know `nozzle temperature` ({nozzle}), `fan` in percent ({fan} as 0..255 for `M106`, {fan %}) and values of your own: `set purge length = 40` is written where a code says {purge length}.
- The templates in `EXAMPLE FILES/Machines` are named for what they are and explain every line: `Template Gantry` (+ `.3dm`), `Template Bed Slinger` and the new `Template Pellet Gantry` (a 1 m pellet printer, extrusion as a volume). Before: `My Gantry`, `My Bed Slinger`.

### Fixed: bug hunt of November 2026 (files for the machine)
- **DXR GCode Postprocessor**: relative moves (G91, as in the end code of Cura: `G91 / G1 Z10`) were written as absolute heights and would have driven the nozzle into the print; they are added up now. On a computer set to German `X10.5` was read as 105. A feed on a line of its own (`G1 F1500`), arcs (G2/G3), exponents, comments with numbers and `G92 E5` are read correctly; the last move keeps its extrusion and speed; start code before the first full position is left out. One parser for Grasshopper 1 and 2 (`Utils/GCodeToDxr.cs`).
- **DXR Generator**: lines without a single PTP move gave a file with only the switch-off commands and no message (now an error); LIN and CIRC lines are reported; one speed value is used for every move (it was dropped, and the moves ran at 1000 mm/min); lists that fit the moves keep their last value.
- **DXR File Health Check**: tests rapid moves (G0) and compact code (`X1Y2Z-1`) for Z below the bed, finds NaN and infinity, does not read G91 moves as heights, says when the given File Path was not the file that was checked; a space in the file name (as in the names this plug-in writes) is no reason for NO GO any more.
- **Print Settings, Easy Slicer**: definitions from before mm/s were marked as mm/s when they were saved, copied or undone, so 3000 mm/min became 3000 mm/s. They stay mm/min until "Change speeds to mm/s" is chosen in the context menu.
- **GCode E Remap MultiPart**: compared only parts of the text and could hand out the old program; compares everything now. **Safe Component**: a failed write is an error, not a line in Info. **GCode Diff Check**: changed angles or speeds are no longer "XE only".
- **File names**: "Head v1.2" or "Vase 1.5mm" get their ending; several toolpaths in one solution do not overwrite each other's file.
- **Robot Simulation** shows the print as it grows: the printed path thick and coloured by role (skirt and brim green, walls blue, travel thin), the rest of the path faint, turned with a turntable. Its Info says where the robot is: approach, skirt and brim, layer n of m, exit. Skirt, brim, approach and exit were always in the simulation, but hidden under the full path of Start and End and in the first per cent of the slider. The robot examples (Head, Curved Wall) hide the full path and the robot in its home position, and their Simulation slider has four decimals (also in Quick Start).

### Fixed: slicing and path
- **Slice** joins open contours whose ends meet: single surfaces that touch along an edge but are not joined in the model (a railing of strips and end pieces, as modelled for IGA) become one closed line; before 24 open pieces per layer, now a vase.
- Parts that overlap or touch are printed as one part; before, a whole body (or its wall) was lost without a word. Grasshopper's Box is accepted by Slice, Easy Slicer and the checks.
- **Round Corners** replaced chains of close corners (gears, corrugated walls, tubes tighter than Min Radius, narrow bottoms) by one arc, up to the whole part: a gear wall of 8.7 m became 0.16 m, with Path Check OK. The chains are taken apart; a layer that would lose its length keeps its corners.
- **Exit of tilted layers** went into the bed (45 degree slab: Z -31.5). It never goes below the lowest bead now.
- Skirt and brim are left out where the first layer is not flat (before, a ring in the plane of one point).
- Contour fill no longer drops pockets; cells, waves and chambers fill every body; Start Feature works for layers of 3 mm and more and for an own first layer height; a rib shorter than 5 % of the wall is not printed as a spiral; fewer crossings with several walls.
- **Path Check** samples long moves: bridges through the air, crossings of long diagonals, a first layer that hangs in the air and moves below the bed are found. Bridges of 4 to 12 bead widths are a note.

### Fixed: robot
- Turntable that is not coupled: long moves were straight in the room and bows on the part (400 mm side: 78 mm off); they are split (0.2 mm). A warning says that the table speed is not controlled.
- A1 is followed round (a move across 180 degrees behind the robot was reported runnable), A3 between -120 and -90 is found, axis speed is checked inside long moves, Robot Simulation runs along the straight line of the program.
- Collision check: places between the points of long moves, meshes with broken faces and blocks of a cell are no longer left out in silence, tool geometry below the TCP counts, pairs left out because they touch at home are listed, and a warning says when nothing was checked.
- The KRL `DEF` agrees with the file name. Machine G-code lifts before the first move in XY if the start code does not.

### Fixed: components
- Background components give results inside clusters and without the editor (they stayed empty); no double calculation with several inputs; disabling a component stops its work; a Save click while waiting is kept; Machine and Material remember the chosen name when the list changes.
- Stream Freeze holds lists and trees, Curve Fill Cross Lines respects holes, Layers to Curves keeps parts apart, Curve Bridge warns about curves left out, Date Timestamp recalculates once a minute instead of every second, Desktop Path follows a moved Desktop, previews.

### Fixed: reading and checking finished paths
- **Path Check** counts the move into the first point of a layer as part of that layer: a plain spiral vase was reported as "wall in the air" at every layer change.
- **Import G-code** reads the A, B and C of a `.dxr` file as KUKA angles (A about Z, B about Y, C about X); the tool direction of tilted programs was wrong before.

### Added: beads that interlock (Weave, Grasshopper 1 and 2)
- **Weave Zones** finds where two beads lie side by side (two walls, wall and infill, a rib at a wall), with tolerances (Closer, Touch, Further as a share of the bead width) and places to add or leave out by hand.
- **Weave** moves the beads of these places in and out from layer to layer, so that they grip into each other: Shift, Width (the outer side stays smooth), Snake, Teeth, Custom. Amplitude and wavelength are automatic or set; the shortest wave the bead can follow is kept. Needs layers (Continuous Path "Layered"); on a spiral the neighbours lie at different heights.
- **Weave Variants** prints a table of 14 patterns on the same part (interlock, material, longest jump, what the check says). **Weave Test** makes a test series (195 specimens, with a record for the lab). **Joint Data** gives the joints as couplings with a stiffness for the IGA analysis.
- Example file: `EXAMPLE FILES/02 - STRUCTURE - Weave and Reshape/Weave (beads that interlock).gh`.

### Added: print height where it is needed (Reshape, Grasshopper 1 and 2)
- **Shape Field**: where the part gets more and where less, as a profile along a line, from points and values (for example the utilisation of an analysis), from a surface, or by hand.
- **Reshape Path** reshapes a finished path: the layers fan out (non-planar on a gantry, tilted tool on a robot), get wider, or get extra layers, with the same amount of material or a set one. Skirt and the way into the part stay as they are; the extrusion is worked out again from the distance to the bead below. Limits for layer height, slope, rounding and how fast the tool may turn are kept and reported.
- **Compare Variants**: eight ways side by side in one table. **Reshape Code**: the same for a finished G-code or `.dxr` file. **Multi-Axis Check**: does the head stay free, tilt, turning speed, layer heights.
- The reshaped part can be sliced again with its new top as a guide surface.
- Example file: `EXAMPLE FILES/02 - STRUCTURE - Weave and Reshape/Reshape (print height where it is needed).gh`, with the robot cell of the FH Münster.

### Tested on Grasshopper 2
- Tested on the Grasshopper 2 canvas (Rhino 9): the ten Weave and Reshape components in one document on the paths of Quick Start, and CNC - Quick Start (about 34 min, as in Grasshopper 1). All solve without a fault; after saving and opening the file every output has the same number of items and the texts the same length (times and dates differ).


- **CNC - Quick Start** places a complete example: a topography, the plate, two cutters, the milling, the report and the preview in colours. Also as a file: `Zünd Rough and Finish (height model).gh`.
- **CNC - Plate**: the real plate (length, width, thickness, material, where it lies on the table) and where the model lies in it. A model that does not fit in is a STOP with the size it needs.
- **CNC - Cutter**: choose the cutter and its place in the magazine, everything else is filled in. **CNC - Own Cutter** for the others.
- **CNC - Rough and Finish**: 1 roughing in levels with rings from the middle outwards (climb, no zigzag, sinking in along the ring), 2 finishing with a ball in rings (or rows), 3 cutting out all round down to the table with tabs. The shape of the cutters and their shank is in the path (drop cutter), slopes stay slopes instead of terraces, what the thick cutter does not reach is taken out with the fine one first, steep drops run at a third of the feed. The result is simulated; the report begins with READY or STOP. One PLT with the changes of the cutter (`XX351`), or one per cutter. Cuts and the ways with the cutter lifted are separate outputs.
- **CNC - Relief**: 13 parametric models to mill with an architectural background (site model, facade, scales and carved hollows that follow a flow, Voronoi, diamond facets, gyroid, labyrinth, flutes, cross vaults, star lattice, topography). CNC - Quick Start begins with it; the example file shrinks from 1.2 MB to 10 KB.
- **Hold** of CNC - Rough and Finish: cut out with tabs (number, width and height), cut out but for a thin skin, stays in the plate, stays with a sloped border of 45 degrees, or loose. A warning when less than 10 mm of the plate stay as a frame.
- The reliefs are rounded for the ball that finishes them (*Ball*), so nothing is left over: at most 0.2 mm on 99 % of the surface.
- **First run** in CNC - Quick Start: mill the example *Topography* in foam first. Finishing moves X, Y and Z at the same time, so one run shows whether the machine counts Z as the plug-in does (the landscape stands as in the model, its deepest place as deep as the report says).
- Holes through the model are cut out too, with tabs; holes narrower than the cutter are named in the report. Strips at the foot of walls inside a level and canyons narrower than the thick cutter are taken out before the finishing. The time counts speeding up and stopping. Dense meshes (640 000 faces) take 2 s instead of 2 min. A remark says when a smaller ball would reach further in or when the job takes hours.
- `tests/ZundBench`: mills the finished PLT the way the Zünd does and compares the block with the model. 47 shapes in 3 settings: 138 of 141 good, 3 rightly refused (vase higher than 50 mm), never more than 0.01 mm too deep; 11 of 11 files broken on purpose are noticed.
- Website page for it: `docs/zuend.html` (German).
- Components may ask for a width at which their rows show their labels.

### Changed: the PLT follows the HP-GL manual of the Zünd (also CNC - Program)
- Speeds are **cm/s**, as the machine counts them; the inputs said mm/s. The numbers in the file are the same as before (7 stays `VS7` = 70 mm/s).
- `SP` before `ZP` and `XX306` (every tool has its own values), `AS2,4` and `SV65000` without the comma before the first value, `VW` besides `VS` (3D moves take their speed from VW), `XX306` = material thickness + 3.3 mm, no `XX220` at a change of the tool (it takes the machine offline), `XX351` when the cutter has a Router Bit. `documentations/HPGL_XX_COMMANDS.md` says what was wrong.

### Fixed: Zünd (CNC - Program, Grasshopper 1 and 2)
- One core for both versions (`Toolpaths/ZundMill.cs`). The tool is lifted before the outline, before a tool change and wherever the way to the next row would leave the part (holes, gaps, other islands); before, it stayed down and cut diagonally through the part.
- The outline is the real outline of the part in plan (also hollow shapes; one per island) and closed on all sides. **Its distance is the radius of the Cutter**; without a cutter the larger of Step X and Step Y as before (a 5 mm cutter with a 1 mm step cut 1.5 mm into the part).
- A part below Z 0 is an error and no PLT is written (it would cut into the table). A path that leaves the table of 2500 x 1800 mm and material over 50 mm are warnings. Holes through the part are named: the outline does not cut them.
- Rows reach the far edge (a last strip narrower than a step was left standing), steep steps between two samples are followed to 0.05 mm (the edges of pockets were cut off), separate runs of one row are no longer joined through what lies between, and heights at an edge no longer come from the underside.
- Trims of Breps count (pockets were not milled); no crash at 45 degrees; Box, Extrusion and SubD are accepted.
- The Cutter decides the tool position (the Tool input overruled it) and the spindle speed of the Cutter Selector is used. A thick board that is not cut through is a warning without a cutter, too. Z Up says that it is not used: the Zünd retracts to Material Thickness + 1 mm.
- **CNC Utilities**: milling depths count from the front of the block and look at a section every 2 mm; block, joints, split and bill of materials agree with each other; a failed export is an error. `CNC Utilities 05` has a new input Front Buffer. **CAD Package Export**: several branches do not overwrite each other, failed exports are errors.
- The Zünd guide named commands and a pass depth that do not exist.

### Fixed: Grasshopper 2
- **DXR Generator**: all branches are one program (a branch per layer gave one file per layer). **Robot Tool**: Centroid and Mesh. **Robot Program**: speed 0 is an error, the wrist singularity is named. **Robot Simulation** says when an axis is outside its range. **Cell Geometry** draws the cell; the collision check knows the walls also when they are not shown. **Machine**: Kind. **Print Bed** no longer says "fits" when nothing was checked.
- Curve Fill Cross Lines respects holes, Curve Bridge warns about curves left out (as in Grasshopper 1). Files of 1.3.1 open with all their wires; the new inputs are added at the end.

### Fixed: chambers and Follow the surface
- **Chamber wall** ignored holes and printed its chambers into the opening of a tube. They end one bead spacing before the wall of a hole and join it; the same walls get the same chambers on every layer.
- **Follow the surface**: a finely meshed flat bottom gave more laps than the wall has room for (the laps count from the ring the wall stands on now).

## [1.3.1] - 2026-11-15

### Fixed: non-planar extrusion (the law of the 2024 head over-extruded leaning laps)
- **Shell law for the bead height of non-planar laps** (`BeadLaw`): with a vertical nozzle a single-bead shell of horizontal thickness w gains w x dz per lap however far the lap is offset sideways (an offset moves material, it adds none); where the laps step mostly sideways (crown, under a chin) the shell becomes a skin of the sideways step x Skin Thickness. t = max(dz, dxy x t_skin / w), E = factor x w x t x length. It replaces the law of the printed head "UNIKAT HEAD V2" taken over in 1.3.0 (t = dz + (h - dz) dxy / w), which the owner found over-extruded at the overhangs: on V2's own points 3.4 % more material over the head, 3-5 % per lap under the chin, about 13 % at 45 degrees, 36-57 % per lap on the way to the crown, about 20 % on the crown. Used by Slice "Follow the surface" (also after Surface Pattern) and, as a skin term where the wall turns flat, by "Follow the part" (`MeridianWarp.BeadHeight`).
- `Continuous Path` (Grasshopper 1 and 2): new input **Skin Thickness** (mm, 0 = the layer height, never below 0.4 x layer height; `PrintSettings.SkinThickness`). Old definitions open with 0.
- `Non-Planar Check`: measures by the shell law; recognises E made with the 2024 law (files of 1.3.0, the G-code of the printed head) and reports "OLD EXTRUSION LAW" with its excess, judging E by the shell law; no bead above 0.8 x bead width is accepted any more (1.3.0: up to 0.5 % of the points up to 1.1 x bead width, justified only by the old law); points where the skin term sets the height are not judged by the 0.4 x layer height rule (the skin is Skin Thickness thick); up to 1 % thin points stay accepted for the last crown rings.
- `Path Check`: offsets up to one bead width beside the lap below (2.5 % of the points) on laps that follow the surface are accepted only in stretches of at most 12 bead widths ("Support OK with a note"). The report no longer cites the 2024 head: measured in plan its laps never lay more than 1.95 mm beside the lap below; the 4 mm read before came from splitting its G-code into layers by turns.
- Head example (Ginger One, non-planar) and Quick Start 07: same geometry and lap times, only E changes (estimated on the example's G-code: about 3.5 % less on the head, total about 47 000 instead of 48 621; the crown rings 0.50-0.56 E/mm). The example's panels explain the change.
- How the gap is measured, stated everywhere (Non-Planar Check description and Bead Height output in Grasshopper 1 and 2, reports, README EN/DE, PRINTING_PRINCIPLES 9.3): the height above the **closest point of the lap below**, only its vertical part, not a line straight down (it misses the lap below on a sloped wall) and not the full 3D distance (measured on the examples: 12-14 % more material per head, about twice as much towards the crown). "Follow the part" agrees with that measure within 1-2 %.
- `Start and End`: the exit that lifts the nozzle first (every way sideways runs over the last layer) is a note now, not a warning: it is the safe way out, and the head examples no longer show a yellow component for it.

### Fixed: the head demos were spirals, not really non-planar
- `Slice` "Follow the surface": the laps lie one layer height apart along the surface on the whole wall (the way from the bottom ring), and only towards the crown (60 to 95 % of the way) turn into the share of the way that closes the crown. Before, the share of the way bottom - crown alone set them, smoothed 40 times over the mesh and pulled a third towards flat layers: on the head the laps dipped about 8 mm (median; 10 at most) instead of the 11.5 / 17 mm of the printed V2, and without the pull they lay up to twice the layer height apart under the chin (Path Check: 172 unsupported points) and near the crown. Now: about 16 mm (18 at most) on the Ginger One head, Path Check "Support OK with a note", Non-Planar Check without collisions and without grazes. The rings are smoothed along the way round 120 times instead of 30, so the flanks of the dips stay under about 21 degrees along the path (the nozzle cone touched the lap below ahead of it at 3 moves by 0.68 mm). `SurfaceField` lost `ZBlend`. PRINTING_PRINCIPLES 9.4.
- Quick Start 07 (Grasshopper 1 and 2) slices the head that was printed in 2024 (UNIKAT HEAD V2, the model of the print built into the plug-in, `Resources/Head.3dm`) instead of a lofted stand-in, whose nearly round, symmetric shape gave laps that dipped about 2 mm: a spiral, not a non-planar print. `DemoParts.Head` falls back to the stand-in only when the model cannot be read.
- Example `Non Planar Head (Ginger)`: the part is the head of 2024 instead of a placeholder that bulged to one side (laps 1.2 mm deep), sliced with "Follow the surface" (16 mm deep laps); its panel and group say so.
- All head examples and Quick Start (Grasshopper 1 and 2): 0 errors, 0 warnings in Rhino 9.

### Added: the house definition, version 2 (only LARGER.slicer)
- `SETUP/LARGERslicer Weber Robot and Ginger V2.gh`: the definition the students work with, rebuilt with the current components. The first version needs the Robots plug-in (6 components) and, inside its clusters, about 60 Pufferfish components and one of Kangaroo; its DXR File Health Check showed NO GO because it looked at the newest file on the Desktop. Version 2 has the same three workflows (01 Easy Ginger and Robot Slicer, 02 Advanced Multiaxial Robot Slicer, 03 Custom Robot Path Creator), the example geometry of the first version placed on the bed of the FH Muenster cell, the same slider names where they still exist, and reports in panels (Path Check, Robot report, File check). In 01 the path is calculated once per machine, with the Ginger profile for the G-code and the DXR25 profile for the robot, so neither file can carry the other machine's extrusion values. Checked in Rhino 8 and Rhino 9: 0 errors, 0 warnings, no missing component; robot reach and collision check OK for all three. The first version stays next to it.

### Changed: the SETUP installer brings its own LARGER.slicer package
- `Install Mac.command` and `Install Windows.bat`: a package in the folder `packages` next to the installer (`largerslicer-<version>-rh8_0-any.yak`, `-rh7_0-`) is installed when it is newer than the version on the Rhino package server (or the server does not answer), the same way the Package Manager stores it. The release download `LARGERslicer-SETUP.zip` carries the packages of its version, so the plug-in always fits the definition in the folder; before, the installer took what the package server had (1.1.13), which cannot open version 2 of the definition. A newer installed version is still kept. The installers point to the V2 definition when they are done. Mac installer tested (fresh, repeated, older and newer version installed, without the folder); the Windows script has the same logic and is not tested on a Windows machine.

### Faster (collision check of Robot Program)
- The collision check of Robot Program takes 0.2 to 0.3 s for the Quick Start robot examples instead of 14 to 16 s (22 to 26 s on the canvas), with the same findings: the six regression cases (free tower, box over the part, tool leaning 45 degrees over the part, 80 degrees at the bed, rail and turntable, no robot model) and both Quick Start programs give identical results old and new, checked on the same bodies by `tests/CollisionBench` (docs/TESTING.md 2.6). Rail and turntable: 28.6 s -> 1.2 s. How: the gaps and depths are measured with own math (closest points on a tree of triangles, whole groups of sample points left out when nothing comes near, triangle crossings instead of Rhino's MeshMeshFast), so the poses run in parallel; the prepared bodies are kept by mesh content across solutions (the old cache never matched: it compared the asked sample spacing with the one it had adjusted), the reduced meshes of robot links and tool also in the temp folder for later sessions, and are reduced all at once (Robot Cell starts this in the background); rail and turntable are moved per pose instead of being remeshed. First run in a new Rhino with nothing prepared: 3 s instead of 14 s.

### Docs
- PRINTING_PRINCIPLES 9 (what to take from V2 and what not, the derivation, V2 against the shell law lap by lap, the checks), DECISIONS, EXAMPLES, README (EN/DE); outdated statements fixed: background calculation on eight components (Walls too) and cancellation into the core, Quick Start has eight examples and 07 follows the surface, Grasshopper 2 Quick Start uses Shout/Listen, non-planar on a gantry is a remark, Grasshopper 2 icons from one image, Round Corners default radius (half the bead width), version notes.

### Also in 1.3.1: everything after 1.3.0 (the 1.3.0 draft release, never published)

#### Fixed and added (test of what was untested: presets, saving, cancel; Grasshopper 2 polish)
- Cancel frees the CPU: Slice, Walls, Ribs, Bottom Fill and Continuous Path stop within about one layer when their result is no longer needed (Grasshopper 2 cancels the solution when an input changes; Grasshopper 1 cancels the background task). The core entry points take an optional `CancellationToken` (`SliceEngine.Slice`, `PathEngine.Build`, `FillEngine.Walls`; old calls unchanged), loops check it through `Cancel.Use` / `Cancel.Check`. Measured: `PathEngine.Build` on 2000 layers returned 79 ms after the cancel; on both canvases the old Continuous Path left the CPU within 0.25 s of a new layer height. Walls (Grasshopper 1) calculates in the background as well (Background row).
- Save (Grasshopper 1): after a click on a Save button the component kept no results until something else recomputed (seen on the DXR Generator: DXR and Info empty). Only the value of Save goes back to false now.
- Save (Grasshopper 2): Save works like the Grasshopper 1 button: after the solution that wrote the file it goes back to false (a wire into Save is left alone), so changes upstream no longer write file after file. The file name is only worked out when a file is written.
- Desktop Test Print: the file name carries the weight and time of the test print (TEST_date_part_1g_12min.gcode); a weight under a gram is written as 1 g, not 0 g.
- Own materials and machines: their folders can be set (`MaterialDefinition.Folder`, `MachineDefinition.Folder`), for a shared lab folder or a test.
- CNC - Program with a cutter from Cutter Selector: a cut deeper than the through-cut limit that leaves material (within the surface limit) is a warning again, as its own check says; it was also reported as two errors (Zünd PLT example: Fräser 3, 32 mm board, 2 mm left). Cutting through thicker material and cutting deeper than the surface limit stay errors.
- Grasshopper 2: number and count inputs offer the quick picks of the Grasshopper 1 rows as presets (bead and layer in mm, speeds in mm/s, angles 0 to 90 in 15 degree steps, walls, layers, loops, factors); Print Bed draws its plate, grid, outline and origin; Machine, Machine G-code, Printer Simulation, Robot Program and Robot Simulation draw their meshes in their own colours (what collides red); DXR Variable Width draws coloured segments of growing thickness; the short text of Grasshopper 1 under a component (Layered, 1 wall, inside, Fits, OK, the machine) is shown as the component label.
- Grasshopper 2 Quick Start: no wire crosses the canvas any more. Print Settings reaches the examples through a Shout "Settings" and a Listen of that name at every example; every finished path goes back to Print Bed through a Shout "Finished path".

#### Fixed (canvas test after the path-quality merge)
- Path Check, angled layers (Quick Start 05): "CROSSES ITSELF" on the last layer came from the check, not the path. With a skirt the first point of the path is the end of the approach, which lies flat on the bed (tool axis Z); the check took its plane from that point and tested tilted layers in plan view, where the thin top layer's ramp and its far side overlap. Every layer is now tested in its own plane, taken from a printed point of the part. The place a crossing is shown at was computed with the other move's parameter (off by up to 20 mm); it now lies on the crossing. A move that only starts or ends on another one (within 0.001 mm) touches it and is no crossing; two moves one short step apart are tested too (they were skipped as neighbours).
- Start and End, exit: the move off the part is tested against the last layer (no crossing, half a bead clear): away from the middle, else square to the last move to either side, else straight on; if none is free (a top layer thinner than a bead) the nozzle lifts first and then moves away. Bench: leaning block at 30/45/60 degrees, bead 4/5/8, 1 and 2 walls, exit flow 0 and 1: 36 of 36 without crossings.
- Continuous Path, several walls without bridges (with ribs, or Bottom Fill + ribs as in Quick Start 01): the move over to the next wall could run back across the closing pass of the wall before (layer 3 and every second layer above, Walls 2-3 + Bottom Fill). The next wall now starts where that move is clear of the layer printed so far and of the wall itself, away from corners. Closed loops around almost nothing (mean width under a tenth of a bead: where a tilted layer only stands on the bed) are left out like other slivers; rounding their ends made them cross. Bench (Rhino, sliced Breps): rectangle, L, the Quick Start hull, circle and a box at 602/567, walls 1-3, bottom 0-4 (Auto), with and without ribs, layered and spiral: 300 of 300 without crossings after Continuous Path, Round Corners and Start and End (before 38 with crossings).
- Support Fins: fins start where a layer reaches more than half a bead beyond the one below (plus 0.02 bead against slicing noise), the rule of Path Check and Self Support Check. Before they needed 0.6 bead (3.0 mm for 5 mm), so the 55-degree block at angle 0 (2.86 mm per layer, Self Support Check 27 % unsupported) got no fins; now 4 fins. Start and End no longer says "the part does not start on its outer wall" when it does, in a hollow between fins: a remark says why the move from the skirt is a travel move. A skirt end aimed at a start in a hollow (clear straight line) now prints the link as intended.
- Machine G-code: non-planar layers on a gantry (Ginger) are allowed: a grey remark instead of a warning. Errors stay for what the machine cannot do (tilted tool on a gantry, non-planar on a belt).
- Background calculation (Grasshopper 1): while a component upstream still computes, the components below show a grey "waiting for Slice (still computing)..." instead of red errors such as "Connect the Layers output of Slice" (Slicer and Robot components).
- Round Corners: Min Radius 0 now means half the bead width (2.5 mm for a 5 mm bead), at least half the nozzle when the nozzle is given. The Ginger handbook asks for a corner radius of at least half the nozzle; a bead is at least 1.5 nozzles wide (CEAD, Ginger), so half the bead is 0.75 nozzle or more. A 90-degree corner now moves about 0.7 mm inwards instead of 1.4 mm (bench, rectangle; 2.1 mm on the canvas with the old radius). Round Corners has a row "Min Radius: auto 2.5 mm" (Quick Start and every new one), Grasshopper 2 shows the radius as a remark. Design Rules says which radius Round Corners uses.
- Round Corners: "N wall corner(s) have too little room" no longer counts the step to the next layer. On a wall that leans over (the 55-degree block sliced flat: 2.86 mm per layer) the path jogs sideways at every layer change, an S-bend that cannot hold two full arcs; each layer was reported as a wall corner (49 on the block with R2.5 and with R5 alike, so not new with the smaller radius). Slope changes of the seam ramp are not counted either. The arcs themselves are unchanged. Quick Start: 03 19 -> 9, 07 15 -> 1, 08 31 -> 15; 05 keeps 12 (the thin start layers of the 45-degree block are narrower than a bead).
- Grasshopper 2 (tested on its canvas in Rhino 9.1): component icons are drawn (all icons were empty and Grasshopper 2 showed lettered stand-ins: its PixelIcon refuses the 24 and 48 px images of one icon together); Machine, Robot Cell, Surface Pattern and Material Factor no longer fault when an optional list input is left open; Quick Start sets its values (Ginger profile, ribs, tool) on the typed inputs, which it silently skipped; presets for Surface Pattern (Pattern, Side), Machine, Material, Support Fins Contact and External Axis Kind; Walls shows its progress and stops when the solution is cancelled.
- DXR Generator (Grasshopper 1): while Robot Program still computes in the background it shows the grey "waiting for Robot Program (still computing)..." instead of the red "Robot Path input is required" (Quick Start output B).
- Grasshopper 2 Quick Start: the eight examples of Grasshopper 1 on the current components (Infill Ribs, Round Corners, Start and End instead of the hidden Infill and Round and Lead), with 06 Easy Slicer, 07 the non-planar head on the Ginger One with Printer Simulation and 08 the vase with Surface Pattern; Print Bed checks all eight paths.
- Robot: the 3D model of the arm is also found in Documents/Robots and ~/Robots (where the installers in SETUP put the Robots library), not only in Documents/RobotSystems.
- scripts/generate_icons.py: the example path for Grasshopper 2 icons (`ICON_OUT=../LARGERslicer.GH2/Icons/48`, run from LARGERslicer/).

#### Changed (Quick Start and examples, tested on the visible canvas)
- Quick Start has eight examples. Example 07 is now a head sliced along its surface as the head of 2024 (Slice: Follow the surface, its own settings: bead 4, layer 1.75, first layer 0.9 mm at 25 mm/s), played on the Ginger One in Printer Simulation (fed by Simulation of Machine G-code, with Play). It stood where the angled block of example 05 leans over and their paths met at Z 96; the head now stands in the free middle of the bed. New example 08: a vase with waves from Surface Pattern. The Ginger examples print their first layer at 25 mm/s. Machine Settings no longer touches Robot Program.
- Print Settings: a row for First Layer Speed.
- CNC - Program: Tool Spindle Speeds is optional, as its description says (the wrong input was marked optional).
- Example files: new `LARGERslicer - Ginger One Printer Simulation.gh` (a planter on the Ginger One: G-code, Printer Simulation with Play, collision check). Head (Ginger One): Printer Simulation and report panels, one Ginger in the viewport. Head (Robot): report panels. Non Planar Head (Ginger) and Surface Patterns: tidied (no overlapping blocks, settings by wireless links, full input names), Printer Simulation on the Ginger head. Zünd PLT: the Cutter Selector goes into Cutter again (it had slipped into Tool List).

#### Fixed (corners and the way into the part)
- Continuous Path: corners and straight edges stay exactly where the wall is (max. 0.012 mm off the wall contour in the bench of rectangle, L and star, 1 and 2 walls, centred or inside, every seam mode, spiral; before up to 1.0-2.5 mm). Causes: the point thinning (contour cleaning in Continuous Path, and Start and End) left out corner points closer than the point spacing to the point before, cutting the corner on every layer; it now only leaves out points whose line stays within 0.02 mm. A bridge between two walls could stand on a corner (Clipper rings offer only their corners as places) and cut it on every layer; bridges now go where both walls run on without a corner for 1.5 bead spacings to either side.
- Round Corners: corners are rounded in the plane of their layer, keeping the path's own height, and the slope changes where a seam ramp starts or ends are smoothed separately. Before, a ramp next to a corner was merged with it and widened the arc beyond the radius (2.23 mm instead of at most 2.07 mm for R 5 at 90 degrees; up to 0.5 mm off a straight edge beside a seam in a corner).
- Skirt, brim and the first layer: every ring ends one bead before its own start (the round bead ends just touch), the link to the next ring is square to both and lands where that ring starts, so the links form a staircase one bead apart; the innermost ring ends right beside the start of the part. The first wall (layered) and the first flat spiral loop leave the same one-bead gap at the seam and the next layer climbs away from its end, so no move crosses the gap. A ramp that grows from nothing no longer prints its first move at full height. The inner brim returns to the wall without a bead. Double coverage of the first layer (0.1 mm raster, overlap 0): layered + skirt 21.1 -> 0.0 mm2, brim outside 33.1 -> 2.9, brim inside 35.1 -> 0.0, both 44.4 -> 2.2, skirt + brim 33.7 -> 2.2, spiral + brim 43.3 -> 3.7, follow-the-surface head + brim 7 18.9 -> 3.5 (what is left: slivers of a few hundredths of a millimetre along the round corners of the rings).

#### Added (from the stand-alone app)
- Continuous Path: input **Short Lap Time** (Grasshopper 1 and 2, `PrintSettings.ShortLapTime`): two layer times as on the printed head of 2024 - laps shorter than min + 0.7464 x (max - min) of all lap lengths get Short Lap Time, the longer ones Min Layer Time, changing over 5 laps (the head: 35 s and 40 s). Path Check measures every layer against its own minimum.
- Follow the surface: on a part closed at the top the last lap runs from the last ring into its middle at half a layer height (as the app and the printed head), so the crown is closed.

#### Changed (number rows, tab order, background)
- Number rows on the components no longer open a long list of numbers: drag the row left or right (whole range over about 250 px, Shift = finer, one solution when you let go), click it to type any value in a box over the row (`45`, `12,5 mm`, `45°` are read), or use the arrow on the right for a handful of round values and the default. A bar shows where the value sits in its range. Angles (Slice, Easy Slicer, Self Support Check, Best Angle) offer 0/15/30/45/60/75/90°, counts (walls, bottom/top layers, skirt and brim loops, start/end layers) whole numbers only; lengths show mm. A wire into the input still wins.
- Slicer tab in seven ordered groups: 1 Start, 2 Layers, 3 Walls and fill, 4 Path, 5 Check (now with Material Field), 6 Output (now with Import G-code), 7 Curve tools: only Layers to Curves, Curves to Layers and the Curve ... components. Align Curves, Alternate Curves and Join Open Contours (before in a separate "Curve Tools" panel) are in group 7 too, but hidden from the panel (obscure): find them by search. Grasshopper 2 uses the same seven groups; there Import G-code and Material Field sit in group 7 (curve tools and analysis), and Align Curves, Alternate Curves and Join Open Contours are visible. GUIDs and names are unchanged.
- Long calculations in the background (Grasshopper 1): Slice, Continuous Path, Surface Pattern, Material Field, Self Support Check, Non-Planar Check and Robot Program calculate beside the canvas (`Components/AsyncSolve.cs`), show "computing 3.2 s", start over when an input changes and hand out the result when done; errors become messages. Row `Background: on/off` and a menu item per component, kept in the file. Grasshopper 2 (which already solves beside the canvas): these components and Easy Slicer report progress between their steps and stop early when the solution is cancelled.

#### Added (non-planar: follow the surface, as the head of 2024 was printed)
- Slice: new Guide Mode **"Follow the surface (no guide)"** (Grasshopper 1 and 2; core in `Toolpaths/FollowSurface.cs` and `NonPlanarFromPart.cs`). For closed parts such as a head: rings on the part's surface from the ring it stands on to the crown, from the way along the surface (shortest paths on the mesh, bottom ring to crown, smoothed, a third pulled towards the level of the height on the wall), under chin and nose as well, closing the crown; the first two layers flat (first layer height, then one layer height higher); contours are added where the surface lies nearly flat, so the rings there follow it. Analysed from the G-code "UNIKAT HEAD V2" (Ginger One, Marlin, July 2024) and its definition.
- **Bead height law of the printed head** (`BeadLaw`): t = h (1 - (h/w)(1 - sin a)((w/h) - cos a)) = dz + (h - dz) dxy / w, from the closest point of the ring below in the path itself; it fits all 18 041 points of the 2024 G-code to 0.0006 E/mm. Used by "Follow the surface" (E = factor x w x t x length) and re-measured after `Surface Pattern`.
- Example `LARGERslicer - Head (Ginger One, non-planar).gh` rebuilt: the head exactly as printed in 2024 (`Head.3dm`, NurbsHead turned about 75 degrees and scaled about 1.74 / 1.56 / 1.83, bottom on Z 0), Follow the surface, one wall centred on the surface, spiral, Min Layer Time 40 s, first layer 0.9 mm at 25 mm/s, brim of 7 beads, Overlap 0. Against the 2024 G-code: 123 / 119 laps, Z 0.9-177.4 / 0.9-178.0, E 48 621 / 48 353, first layer 2628 / 2627 mm at F1500 and E/mm 0.756 / 0.756, 87 / 81 min. Path Check and Non-Planar Check OK.

#### Changed
- Start and End, outer brim: the loops no longer all end at the same place. Their links into the next loop lay side by side 0.7 bead apart (the "V" of the 2024 head, where the brim ran into the part, 28 % overlap); now each loop ends half a bead further on than the one inside it, a staircase (at most about a tenth of a bead touches).
- Spiral: the flat first loop stops one bead before its own start (as the foot ring of the 2024 head), the first climbing loop rises from nothing over that gap; the flat closing pass is left out on a ring smaller than three bead widths round (the crown).
- Min Layer Time: the brim and skirt count for the time of the first layer (they are printed right before it), and the first layer is slowed from its own First Layer Speed, not from Speed. The head's foot ring no longer drops to 2.7 mm/s.
- Follow the part / Follow the surface: the first layer lies flat on the bed at the first layer height; the centre the rings are measured around is moved inside every contour when the mean centre lies outside some (the small rings of a crown).

#### Calibrated on the 2024 head (it printed fine)
- Path Check: for laps that lean on the lap below with the bead law ("Follow the surface"), offsets up to one bead width at up to 2.5 % of the points are reported as "Support OK for leaning laps" (the 2024 head: 1.8 % of its points, up to 4.0 mm).
- Non-Planar Check: measures the bead height by the law when the extrusion follows it (also for imported G-code); for such paths it accepts up to 0.5 % of the points above 0.8 x bead width (at most 1.1 x) and 1 % below 0.4 x layer height (2024: 0.3 %, up to 1.0 x, and 0.1 %); a nozzle that grazes the flank of a bead by up to 0.6 mm (`Head.Graze`) is reported, not counted as a collision (2024: about 70 moves, up to 0.5 mm; 12 moves deeper, up to 1.7 mm, on the imported G-code with its turn-by-turn layering).

#### Added (surface patterns)
- `Surface Pattern` (Slicer tab, Toolpaths group, Grasshopper 1 and 2; core in `Toolpaths/SurfacePattern.cs`): textures in the wall. Every layer is resampled to the pattern pitch and its points are pulled out along the wall normal in a rhythm that moves on from layer to layer: Knit (pixels, rows alternate), Ribs, Waves, Zigzag, Dots, Loops (with Z Droop and Extra Flow the bead sags into loops) and Image (a grey picture wrapped around the part). Optional Region (closed curves unrolled with the wall, Breps, meshes) with Falloff, Attractors with Reach, Side (outside / inside), Invert. Around closed walls the pitch is fitted to a whole number of repeats and followed from layer to layer. The path stays one line: seam ramps, bridges and infill are untouched, the pattern fades out at the seam, pulls that would cross the path are reduced, the first layer stays plain. Outputs Preview, Hanging (points more than half a bead beside the layer below, on purpose for pixels and loops) and Info.
- Example `EXAMPLE FILES/LARGERslicer - Surface Patterns.gh`: six vases on one bed (knit, ribs, diagonal waves, hanging loops, a lattice picture next to the file, a region drawn on the part), each with Start and End and Path Check (0 crossings).
- Icons: `Support Fins` redrawn in the family style and a new `Surface Pattern` icon, both from `scripts/generate_icons.py`.

#### Added (first layer speed)
- `First Layer Speed` on Print Settings (Grasshopper 1 and 2), in mm/s, 0 = Speed: the first layer runs at its own speed for adhesion (the Ginger head of 2024 used 25 mm/s = F1500). Min Layer Time can only make it slower. File headers name it.

#### Added (Ginger One in 3D, Printer Simulation)
- The Ginger One comes with a 3D model (`Resources/GingerOne.3dm`, spec in `Resources/GingerOne.README.md`): frame with the real corner nodes, bed 1000 x 1000, gantry, beam and head with hopper, auger, barrel and heater bands, in their colours, on the layers Frame, Bed, Z, Y, X and TCP. Machine shows it, Machine G-code shows it with the nozzle at the start of the path (new output `Model`), and a machine saved from a Ginger keeps it.
- `Printer Simulation` (Slicer tab, next to Machine G-code): Machine, Toolpath, Pose (0 to 1) and Play; the gantry, beam and head move so the nozzle tip stands on the path, the printed part grows up to Pose. Your own machine moves too when its .3dm has the layers Z, Y, X and TCP.

#### Changed (speeds in mm/s, machine names)
- Speeds are entered in mm/s (Print Settings: Speed 50, Min Speed 5, Max Speed 200 mm/s; Easy Slicer: Speed 50 mm/s); the path and the machine files keep mm/min, the F of G-code and DXR (50 mm/s = F3000). Definitions saved with an older version are read as mm/min, with a note. Reports name speeds in mm/s. The per-point outputs for the machine are called `Feed` (F, mm/min). Also in Grasshopper 2.
- Machines and machine profiles are listed as manufacturer and machine: "Ginger Additive · Ginger One (Klipper)", "Weber Additive · DXR25 on a robot", "Generic · Filament printer 1.75 mm". Own .machine files can carry `manufacturer = ...`.
- Nozzle presets are named by the nozzle: "3 mm flat nozzle, wide bead - bead 5 mm, layer 2 mm (tested)", "4 mm nozzle (Weber profile) - bead 4.8 mm, layer 1.8 mm". The numbers are unchanged.

#### Added (non-planar head example)
- Quick Start example 07: layers that follow the part on the Ginger One (Klipper), one spiral, Max Volume Rate 330 mm3/s, Path Check, Non-Planar Check and G-code.
- Non-Planar Check: `Pose` input and `Head` output, the head as it is checked (tip, cone, body) standing on the path.
- Example files `LARGERslicer - Head (Ginger One, non-planar).gh` and `LARGERslicer - Head (Robot, DXR25).gh`: the NurbsHead of the 2024 print "UNIKAT HEAD V2" (1.75 x, 174 mm), layers that follow the part, one spiral; Ginger One (Marlin) with the values of the 2024 G-code (bead 4, layer 1.75, first layer 0.9, 11 mm/s, 35 s per lap, factor 0.21), and the KUKA KR120 with DXR25 in the FH Muenster cell (bead 5, layer 1.5, reach and collision check OK).

#### Added (collision check for multi-axis and angled prints)
- `Robot Program` checks the robot, the tool, rail and turntable against each other, the part printed so far, the bed and the Environment: new inputs `Check Collisions` and `Clearance`, outputs `Collision Moves` and `Collision Bodies`; `Robot Simulation` shows what collides in red. The report names the pair, the move and the layer, and suggests what to change (tilt, nozzle length, tool turn, rail or turntable offset). Bodies that stand on something (robot foot, carriage, table) may touch it by a few mm while they slide. Tested with the cell of the FH Muenster (KR120, AE20 extruder): free tower 0 hits, box over the part, tool leaning 45 deg over the printed part, 80 deg at the bed, rail and turntable without false alarm; Quick Start without false alarm and faster than before (64 s instead of 107 s for the whole demo).
- Example `LARGERslicer - Non Planar Head (Ginger).gh` (EXAMPLE FILES, Weber - Ginger): layers that follow the part on the Ginger One with Klipper.

#### Fixed (after the canvas test)
- Path Check: the seam closing onto its own start no longer counts as a crossing after Start and End thinned the path.
- Non-Planar Check: the wall next to a fin or the first bead of an overhang no longer reads as a squashed bead (a bead of the same layer only carries a point where it lies clearly lower).
- Start and End: the info no longer shows a negative number of exit points.

#### Removed
- Copyrighted manufacturer manuals (Ginger operating manual, Zünd HP-GL manual) are no longer in the repository.

#### Added (non-planar for a vertical nozzle, Ginger on Klipper)
- Slice: new Guide Mode **"Follow the part (no guide)"**. Non-planar layers follow the part's own wall from bottom to top (meridians, N = mean wall length / layer height), so overhangs get layers of even thickness without drawing a guide surface. The nozzle stays vertical and the extrusion follows the vertical gap to the layer below - not the 3D distance, which over-extrudes by 15 % at 45 degrees and 43 % at 60 degrees. Warns when a layer is thicker than 0.8 x bead width along the wall.
- **Non-Planar Check** (Slicer, next to Path Check): measures the real bead height at every point against bead width, layer height and extrusion, and checks the head (tip radius, cone angle and length, head radius) against everything printed before and the in-layer slope against the cone ("HEAD COLLISION at move i, layer k, with layer m"). Tested on a 200 mm vase with a 40 mm bulge: 101 layers, bead height 0.8 to 2.0 mm, E per layer within 0.07 % of the measured gap, head clear.
- Built-in machine **Ginger One (Klipper)**: START_PRINT/END_PRINT macros, E as volume x 1.0 (confirm with the Klipper rotation_distance), fan on after layer 1, M107 at the end. Own machines move down one place in the Machine list.
- .machine files: keys `material` and `bed temperature` for `{material}` and `{bed}` in the codes, and blocks `[after layer n]`. Machine component: optional inputs Material and Bed Temperature.

#### Added (seam, layer time, volume rate)
- **Seam Mode** on Continuous Path (Grasshopper 1 and 2): Fixed point (as before), Inner corner, or Sharpest corner. The seam and its ramp go into an inner corner of the outer wall, where they show least and milling does not run over them; without one, to the sharpest outer corner. Followed from layer to layer within half a bead, never at the cost of a move without extrusion. L and star parts: seam in the inner corner on every layer, stack step 0 mm.
- The skirt also runs straight into a part that starts in a hollow of its outline.
- **Min Layer Time** (Continuous Path): layers that would be done sooner are printed slower, constant within the layer, never below Min Speed. **Max Volume Rate** (mm3/s, about 330 for the Ginger): moves that would ask more of the extruder run slower.
- **Path Check**: Min Layer Time input and Layer Times output. Too-short layers get three remedies: the speed that reaches the minimum, how many parts side by side would, or a pause as a last resort (and why it harms a pellet extruder).

#### Fixed
- Path Check no longer fails when the path is not printable for a reason without a known prefix (e.g. INTO THE BED).

#### Added (self-supporting geometry)
- **Self Support Check, Self Supporting Envelope, Best Angle** (Slicer, next to Slice; Grasshopper 1 and 2). Self Support Check colours the part by how far it hangs over for the chosen build direction (flat, angled, guide curve or guide surface); the limit comes from the bead (half a bead beside the bead below: 5 mm beads in 2 mm layers allow 51 degrees). Self Supporting Envelope adds the least material that makes every layer hold the one above: slice-ready layers, the new part as a closed NURBS Brep (or a mesh) for analysis (IGA), and the added material alone to mill away later. Best Angle tries slice angles 0 to 75 degrees in every tilt direction and suggests the one with the least overhang. Tested: the mushroom part goes from "NOT SUPPORTED, offset 50 mm" to "Support OK" with 417 cm3 added; Best Angle picks 55 degrees for the 55-degree lean block.

#### Added (toolpath back into the analysis)
- **Material Field** (Slicer, Grasshopper 1 and 2): puts the toolpath back onto the part as a direction-dependent material field for IGA or FE. Per sample point: bead direction e1, across the bead e2, stacking direction e3, layer and bead, distance to the next layer and bead interface, bead spacing and overlap, layer time and the time across the interface, and a weakness value. With the moduli it gives the rotated orthotropic stiffness per point. Samples are a grid in each Brep face's UV, so (face, u, v) maps onto the NURBS of the analysis, or your own points such as Gauss points. Save writes CSV, JSON and VTK (ParaView). The default material values are placeholders until coupon tests give real ones.

#### Added (support fins, materials, G-code import)
- **Support Fins** (Slicer, next to Infill; also Grasshopper 2): thin fins outside the part hold up overhangs. Each stands square to the outer wall from the bed up to just under the overhang, exactly on the fin below, and is part of the one continuous line: a hairpin out of the wall and back, touching the part through a narrow neck so it cuts off easily. Contact "Neck + gap" prints the top fin layer 0.3 mm lower so the overhang breaks off. Spacing and reach in bead widths.
- Continuous Path: the seam ramp stays off ribs and support fins, so the move to the next wall never cuts through a hairpin.
- **Material** (Slicer): start values for pellet materials - feed zone, heat zones, nozzle, bed, drying, residual moisture, density. Built in: Carbon-P PETG, rPETG and PLA with the start values of the Weber quick guide (densities typical). Own materials as `.material` files in Documents/LARGER/Materials.
- **Material Factor**: new extrusion factor from measured bead widths (new = target / measured x current), with a warning for uneven measurements.
- **Import G-code**: reads G-code from Cura, Simplify3D, PrusaSlicer, AiSync / Ai Build and scripts, and Weber .dxr, as a Toolpath, and checks it with the same Path Check: starts and stops, travel moves, retractions, F changes and F0, extrusion into the bed, unsupported beads, crossings, time and weight. Leaning layers and A/B/C tool axes are recognised. On the Weber examples: Hopper 3 lines, 3DBenchy 2268 separate lines; it also found that the 45 degree cube .dxr of the start package has Z values without their decimal point (Z.566 became Z566).

#### Added (external axes: rail and turntable)
- New **External Axis** component (Robot, Grasshopper 1 and 2): a rail the robot stands on, or a turntable the part stands on - range, top speed, KUKA name (E1 to E6), endless table, offset, smoothing, coupled base, drawing size. Robot Cell has a new optional input External Axes (at the end, old files still open).
- Robot Program moves rail and table along the print: the rail keeps the robot beside the point being printed, the table turns that point towards the robot; smooth, below top speed, inside the range, never a jump of a full turn. The report lists per axis the range used, the speed needed and points beyond the range. KRL writes E1/E2 on every line; a turntable in the fixed base or a coupled base (EK).
- Robot Simulation shows the rail carriage, the turning table, the robot on its moved base, the printed path turning with the table and the cell. Tested in Rhino 9: a 6 m wall that is out of reach becomes reachable with a 3 m rail; a cylinder of 10 turns on an endless table keeps axis 1 within 0.4 degrees (25.7 degrees without).
- Not yet tried on a controller; DXR output carries no E values; one rail and one table per cell.

#### Added (nozzles, Easy Slicer, Quick Start)
- `Nozzle` on Print Settings (Grasshopper 1 and 2) and Easy Slicer: choose the nozzle that is screwed in and get bead width and layer height that suit it. From the Weber DXR profiles of the start package (1 / 2 / 3 / 4 / 5 / 6 / 8 mm -> bead 1.25 / 2.5 / 3.6 / 4.8 / 6 / 7.2 / 10 mm, layer 0.5 / 1 / 1.25 / 1.8 / 2 / 2.4 / 3.2 mm), a tested setting (3 mm flat nozzle, 5 mm bead, 2 mm layer) and wide beads for other flat nozzles scaled from it. A warning says when bead and layer do not suit the nozzle (Weber quick guide: a pointed nozzle lays 0.7 to 1.3 x its diameter, a flat one 1.0 to 1.8 x; layer a quarter to 80 % of the nozzle).
- `Design Rules`: bead range for pointed and flat nozzles, Weber's own bead and layer for the nozzle, and the milling allowance of half a bead.
- `Easy Slicer` does every option of the chain: Nozzle, Solid Pattern (auto, zigzag, rings) for bottom and top, Top Layers, Angle (leaning layers), Start/End Layers, Wall Position, Bridge, and the infill "Solid (rings along the wall)" for solid parts - all as rows on the component.
- The curve tools (Curve Fill Zigzag, Contour, Cells, Euler, Cross Lines, Continuous Infill, Wall and Zigzag, Curve Bridge, Join and Order, Uncross, Align, Alternate, Join Open Contours) moved from the separate "Slicer Curves" and "Toolpaths" panels into the Slicer tab, as its last group next to Layers to Curves and Curves to Layers.
- Quick Start: wireless links instead of long wires - every example gets its own "Settings" parameter fed from Print Settings by a hidden wire (select it to see the wire), the multi-axis robot program its own "Robot Cell". New example 6: Easy Slicer with the FH Muenster nozzle printing a vase as a spiral. 99 objects, no overlaps, six Path Checks OK, six paths on the bed.

#### Changed (settings and buttons on the components)
- Grasshopper 1: settings that used to need a value list, a slider or a True/False toggle in front of a component are now rows on the component itself, under its inputs and outputs: a choice (click: menu), a number (click: quick picks or type a value, Enter), an on/off switch and buttons. `Save G-code`, `Save KRL`, `Save DXR`, `Save machine` and `Export cell` write the file once per click and switch back by themselves; `Robot Simulation` has a `Play` / `Stop` row. Rows on Slice (Angle, Guide Mode, Tool Axis, Start/End Layers), Walls, Bottom Fill, Infill, Continuous Path (Mode, Bridge), Start and End (Skirt, Brim), Print Settings, Easy Slicer, Machine, Cell Geometry, Robot Program and the output components. The value goes into the input as if typed into it, so the file keeps it and a wire into the input still wins (the row then says "connected"). Quick Start places no value lists or toggles any more: 87 objects, no overlaps, all Path Checks OK.

#### Added (start and end feature)
- `Slice` (Grasshopper 1 and 2): input `Start/End Layers` adds sacrificial layers before the part's first and after its last layer, as the CEAD sheet for 45-degree printing recommends (about 5, milled away afterwards). With leaning layers each start layer is a band in front of the edge where the layers begin plus the first layer moved back and filled down to the bed, so the feature stands on the bed and the part's first layer lies on a full layer; the end layers are copies of the last one. Built layer by layer, without joining solids. Tested at 45 degrees on a box, the leaning demo block and a profile cut parallel to the layers: one line, check OK, every bead supported.

#### Changed (icons)
- New icons in the style of Grasshopper's own: light bodies and one accent colour per group with a dark edge and a faint shadow, without the dark chip. They read on a light and a dark toolbar and on the grey, orange and green capsules of the canvas.

#### Added (45-degree printing, from the boat hull paper and the CEAD and Ginger sheets)
- `Continuous Path` (and `Easy Slicer`): **bridges** after the Continuous-Toolpath Connection Rule of Wesseler, Herrlein and Kiendl. A contour that lies inside another one - the inner shell inside the outer shell, the wall of an opening inside the outer wall - is joined to it by two lines one bead spacing apart; both contours are cut open there and become one line, so the nozzle never moves without extrusion between them. The bridge stands exactly where the bridge of the layer below stood, so the bridges stack into a rib (offset 0.2 to 0.4 mm on the test plates). Two walls one bead apart (a wall of two beads, CO90) are joined by a short turn where that makes the whole layer one line. Input `Bridge` (on by default) switches it off. Measured on 16 test parts with 10 option sets: travel moves inside the print 668 -> 399, no check got worse; a double shell (outer shell and inner chamber, walls CO90) 75 -> 0 travel moves flat and 96 -> 54 at 45 degrees (crossings 14 -> 1).
- `Design Rules`: what bead width and nozzle allow before you model - layer height range (a quarter to half the nozzle), overlap (5 to 10 % of the bead width), how thick to model a wall of two beads (CO90 = 2 LW - OL; CO45 = 1/2 sqrt2 (2 LW - OL) where the layers cross it at 45 degrees), the layer width for a finished wall at 45 degrees (LW45 = sqrt2 t, with milling sqrt2 (t - t milling)), corner radius, double beads and the start and end feature of about 5 layers. The numbers match the CEAD table. Also in Grasshopper 2.

#### Fixed (non-planar and multi-axis, checked against the FH Muenster definition)
- Non-planar layers (guide surface) with the tool square to the layer got too much material: the bead height was taken as the vertical gap between the layers, but a tilted nozzle lays a bead as thick as the gap square to the layer, which is smaller by the cosine of the slope (+3 to +7 % at 10 to 30 degrees, +41 % at 45). Measured on the demo part and on a 40 degree guide: the height used for E now matches the real bead thickness within 0.3 %. Multi-axis (guide curve) was right before and is unchanged (within 2 %).
- Non-planar with Flat bottom: the first layer was not flat. It was squeezed with the rest and lay only 0.35 to 0.6 mm above the bed where the guide is low. It now lies flat at the first layer height and only the layers above it bend.
- Robot Program: the turn of the tool about its own axis is now taken by the shortest way from vertical. Before it was the projection of world X, which turns over at 90 degrees of tilt: a multi-axis print that tilts the tool to 90 degrees or past it would have spun the extruder half a turn in one move.
- DXR Generator: the layer marks of non-planar and multi-axis paths were wrong (a bent tube of 275 layers got 287 marks; the FH Muenster definition's own tube of 237 layers got 672). Robot Program now writes the layer of every point into its lines (`; layer 12`) and the DXR Generator uses it. Lines without it (e.g. from the Robots plug-in) are now told apart better (flat only if most points lie in runs at one height), and non-planar layers are found where the path comes back in 3D to where its round began: 237 of 237 for the definition's tube.
- Start and End: a point given twice in a row (where a wall hands over to the seam) made a move of length 0 once per layer; some controllers stop on them. They are removed. Found by a stress test of 16 parts x 10 option sets: 66 of 160 paths had them, now none.
- Path Check reports invalid numbers (stops the machine) and moves of length 0, and for non-planar and multi-axis paths how thick the beads get (a note where they are thinner than 40 % of the layer height).

#### Added (your own machines and cells)
- `Cell Geometry` reads your own print cell: a .3dm in Documents/LARGER/Cells (or any file via `File`) with one part per layer - `Bed`, `Robot Base` (a point and a line along the robot's X axis), `Work Base` (optional) and any other layer for the collision check. `Export` writes the cell of the FH Muenster in this form as a start. Also in Grasshopper 2.
- `Machine` shows the machine in 3D: a .3dm of the same name next to the .machine file (or `model = ...` in it), or what you connect to `Model`; `Save` writes it next to the .machine file. Without a model the bed is drawn from `bed = ...`. Also in Grasshopper 2.

#### Added (first layer)
- `Print Settings` and `Easy Slicer` (Grasshopper 1 and 2) have a `First Layer Height` input, as the FH Muenster definition has: the first layer can be thinner or thicker than the others, and its extrusion follows its own height. 0 = the layer height, as before. The nozzle always runs one first layer height above the bottom of the part, never on it.
- `Path Check` and every check after slicing: a bead printed on or below Z 0 is reported as `INTO THE BED`, one less than half its height above Z 0 as `TOO LOW`, and the path is not OK. `Slice` says when the part reaches below Z 0 or stands above it. Before, a part sunk into the bed or curves drawn on the bed were printed into the bed without a word.

#### Added (Grasshopper 2)
- `Robot Simulation` and `Cell Geometry` in Grasshopper 2; `Robot` shows the arm in 3D, `Robot Program` checks collisions (with the environment of `Robot Cell` and the part already printed) and gives the robot at the chosen pose. `Continuous Path` has a `Seam` input. Quick Start uses the cell of the FH Muenster and plays the program with a slider.

#### Fixed (stability)
- `Slice`: the number of layers is rounded to the nearest whole layer. Before it was rounded up, so a part of 58.2 mm in 2 mm layers was printed 60 mm high, almost a full layer above its top. Found by slicing two parts with the FH Muenster definition and with LARGER.slicer side by side (that definition rounds down and leaves out the top layer of a 200 mm part).
- Rhino could crash when Grasshopper 2 solved several definitions at once: its mesher was called on the same part from two threads. Meshing is now done one call at a time, on a copy.
- `Robot Simulation`: where an axis cannot turn fast enough, the time of the move follows the slowest axis.

#### Fixed (bottom fill, compared with Bi et al. 2022)
- `Bottom Fill` with Pattern Zigzag: a zigzag that openings split into pieces needed a move without extrusion between the pieces (9 to 11 on three layers of a plate with two openings). Now another direction is tried, and if no direction gives one line, the layer is filled following the wall, with a note. A zigzag that ended in a pointed corner far from where the layer below stopped could make the wall cross its own way into the fill; now the direction is chosen so the fill starts next to where the layer below stopped.
- Grasshopper 2: the inputs and outputs have the same names as in Grasshopper 1 (Machine Profile, Machine Settings, Tool Axis, Cell Name, Filament Diameter, Path).

#### Fixed (robot, checked against the definition BeispielRoboter.gh of the FH Muenster)
- `Robot Program` wrote the tool orientation the wrong way round: a vertical tool came out as `A 0, B 0, C 180` in the robot lines and so in the DXR file, while the Weber DXR expects `A 0, B 0, C 0` for a vertical extruder. Targets and TCP now follow the Robots plug-in: the target's Z axis is the layer normal (up for flat layers), the TCP's Z axis points from the nozzle tip back into the tool. A TCP from a Robots definition can be used as it is; the AE20 extruder is a YZ plane at -460, 3, 108. **TCP planes made for earlier versions of Robot Tool must be turned half a turn about their X axis.** The default of Robot Tool is now a straight tool on the flange.
- The robot stands where the definition of the FH Muenster puts it: at 651.5, -1448, 211.1, turned like the bed (`Cell Geometry`, Quick Start; before: 196 mm high and turned by 90 degrees, read from the pedestal).
- Axes 4 and 6 are followed round without a jump. Before, a value that would have passed the axis range was replaced by the same angle one turn back; the report said "within range", the real robot would have stopped at the limit. Now this is reported as NOT RUNNABLE.
- A change of the arm configuration (shoulder, elbow or wrist turning over) between two points is an error: a linear move cannot do it. The solver keeps the configuration where it can.
- A wrist singularity and an axis that would have to turn faster than it can are errors now, not only remarks.
- Long moves (travel moves, the way in) are checked every 10 mm on the way, not only at their ends.
- `$LOAD` is noted in the KRL file also when no weight is given.
- `DXR Generator`: the way in from above is not counted as a layer.

#### Added
- Way in from above: every path starts 30 mm above its first point and comes down onto it at print speed (Start and End, Easy Slicer), as the Weber converter does. Before, the machine moved to the start at print height across the bed.
- Very short pieces of path (shorter than a fifth of the bead width) are left out. Rounded corners left pieces of a few hundredths of a millimetre; a machine slows down on them and the extruder leaves a blob.
- Collision check: all links (link 3 and the tool against links 1 to 4 were missing), up to 500 poses spread along the path plus both ends of every travel move, 5 mm clearance, and the tool against what is already printed (except right at the nozzle tip).

#### Added
- `Robot Simulation` (Robot tab): plays the robot program. The robot with its tool stands at any moment of the print, `Time` from 0 to 1 following the real time of the print; `Play` lets it run by itself, `Film Length` says how many seconds one run takes on the screen. Outputs the axis angles, the tool tip (TCP), the move and the time. Moving the slider only places the robot, the program is not calculated again. `Robot Program` has the output `Program` for it. In `Quick Start` it is part of output B, with a slider and a Play switch. Example 3 (multi-axis) has a robot program and a simulation of its own, so you can watch the tool lean with the layers.
- `Cell Geometry` (Robot tab): the print cell of the FH Muenster in 3D, as it is drawn in the definition of the FH Muenster: floor, pedestal of the robot, print bed, safety fence, glass and walls, in the coordinates of the print bed. It gives the place of the robot (in the middle of its pedestal, looking towards the bed), the work base and the environment for the collision check; `Robot Cell` has an `Environment` input for it. `Quick Start` uses it, so the robot of example 1 stands where it stands in the lab.
- `Robot Program` and `Cell Geometry` draw their models in colour (robot orange on a dark base, tool steel blue, fence yellow, glass see-through).
- The robot in 3D. `Robot` reads the 3D model of the arm from the library of the Robots plug-in: the `.3dm` beside the library file, or the one in `Documents/RobotSystems` that belongs to the arm (input `Geometry File` for any other place). The seven meshes may lie on the layer of the arm or on its sublayers 0 to 6. `Robot Tool` takes the tool as a `Mesh`, drawn where it sits on the flange; the name `AE20_Extruder` brings the 3D model of the extruder of the FH Muenster cell, which comes with the plug-in. Links whose very small faces collapse when they are moved into a pose are repaired, so no link is left out of the picture or of the collision check. `Robot Program` shows the robot with its tool at the chosen `Pose` (output `Robot`): move the Pose slider to watch it run the path.
- Collision check in `Robot Program`: at up to `Collision Poses` places along the path (200) the tool, wrist and forearm are tested against the base and the first two links and against everything connected as `Environment` (bed, table, cage). The report says how many poses were checked and where the first collision is; output `Collisions` gives the path points.
- `Quick Start`: the tool of example 1 is the extruder of the FH Muenster cell as its definition sets it up (AE20 extruder: nozzle tip at -460, 3, 108 of the flange, pointing along -X, 46 kg, centre of mass -61, -28, 113).
- Your own machines. A machine that prints from G-code is a small text file ending in `.machine` (name, letters for the file names, bed, extrusion factor, and the blocks `[start]`, `[layer]`, `[end]`) in the folder `Documents/LARGER/Machines`. The new component `Machine` lists the built-in machines (Ginger One, a generic Marlin machine) and every file of that folder; it also takes a name, start, layer and end code and an extrusion factor directly and saves them as such a file. `Machine G-code` writes the toolpath for the machine connected to it. For the Ginger One it writes the same file as `Ginger G-code`. The Weber DXR keeps its own components (`Machine Settings`, `Robot Program`, `DXR Generator`).
- File names as the FH Muenster names its files: letters of the machine, date and time, name of the part, weight and print time, for example `DXR_2611051216_Test Object_2668g_53min.dxr` or `GIN_2611051216_Test Object_2668g_53min.gcode`. `Ginger G-code`, `Desktop Test Print` and `Machine G-code` have a `Name` input for the part; `Robot Program` has the output `File Name` for the DXR file. `Print Settings` has the input `Density` (1.25 g/cm3) for the weight. A file name is at most 64 characters and keeps to letters, digits, spaces, minus and underscore.
- `DXR Generator`: inputs `File` and `Save`. An empty `File` or just a name writes to the Desktop.
- `Quick Start` is laid out like the FH Muenster definition: a numbered title in capitals for every example (00 settings, 01 to 05 the examples) with one line that says what it is for, short names on the groups, a yellow panel with the instructions and a yellow panel `Part name` that feeds every file name.
- Brim: beads that lie right against the first layer and widen its foot, so the part holds on to the bed. `Start and End` has the new inputs `Brim` (none, outside, inside, both sides) and `Brim Loops` (3); `Easy Slicer` has `Brim`. The brim is part of the one continuous line. Outside, the loops are printed from the outermost in and the last one runs on into the wall. Inside, the brim is printed when the first layer is finished: the bead runs straight in to the innermost loop, the loops are printed from the inside out, each one the other way round than the one before, and the last one ends back where the first layer ended. The loops leave a lane of two bead spacings open at that place for the way in, so nothing is crossed and nothing moves without extrusion. Skirt and brim can be used together; the skirt then keeps clear of the brim.
  - The inner brim needs free room inside the first layer: with a solid bottom it is left out, with infill it lies in the room where the first layer ends. A note says so.
  - Not available on tilted layers.

#### Changed
- Icons: every icon is now a white glyph with its accent colour on a small dark chip with round corners, like the logo. One icon reads on every ground Grasshopper puts it on (light and dark toolbar, the grey capsule on the canvas, green when selected), so the two sets for light and dark and the switching between them are gone. The 26 icons of the older components keep their look.
- Names of inputs and outputs made the same everywhere. `DXR Generator`: `Extrusion`, `Speed`, `DXR`, `Info` (before: Extrusion Amount, Print Speed, DXR File, Process Info). `Machine Settings`: output `Info`. A machine profile is called `Machine Profile` wherever it is connected or chosen (`Print Settings`, `Easy Slicer`, `Machine Profile`), so it is not mistaken for a `Machine` (G-code) or the `Machine Settings` (DXR). `Slice`: `Tool Axis` (before: Tool). `Print Bed`: output `OK`. `Desktop Test Print`: output `Path`, input `Filament Diameter`. `Robot`: `Cell Name`. Planes are `Pl`, paths `P`, flow `Fl` as short names. Saved definitions keep working: the inputs and outputs stay in their places.
- `Robot Program`: the KRL file is named exactly like the program in it (letters, digits and underscore), as the controller needs it; a space in the name becomes an underscore.
- `Continuous Path`: open seam. The flat part of every layer ends one bead width before its own start, and the path crosses that gap on a short incline up to the next layer, at the same place on every layer. Before, the incline was 20 mm long. The input is now called `Seam Gap`; 0 = one bead width, a larger value gives a longer, softer seam. Definitions saved earlier keep the value stored in them.
- `Start and End`: the skirt stays open by one bead width (before: one bead spacing).
- `Easy Slicer` uses the same seam.

## [1.3.0] - 2026-11-12

### Added
- **Robot tab**: `Robot` (KUKA KR120 R2700-2 by default, or any six-axis arm with a spherical wrist from a Robots plug-in library file), `Robot Tool`, `Robot Cell` and `Robot Program`. The program puts the tool tip on every path point with the tool along the path's tool axis, so angled, non-planar and multi-axis paths tilt the tool. It calculates the axis angles of every point (same conventions as the Robots plug-in) and reports points out of reach, axis ranges, wrist singularities and axis speed. Outputs: the moves with X, Y, Z, A, B, C for the `DXR Generator`, a KRL program with tool and base, and the arm at any place of the path.
- `Quick Start`: output B now runs through the robot cell and `Robot Program` into the DXR file.
- `Easy Slicer`: one component from the model to the checked print path (slice, walls, bottom, infill, continuous path, rounded corners, skirt and exit, check) with the settings most prints need. Its report says what was done, what the check found and what to connect next. An infill size of 0 picks a fitting size and reduces it if the part is too small.
- Saving: `Ginger G-code`, `Desktop Test Print` and `Robot Program` write to the Desktop when no file is given; a folder or a name without ending works too.
- `Quick Start` places a "Start here" note with the steps.
- First-steps page: https://parametricsolutions.de/larger-slicer/erste-schritte/
- `Ginger G-code`: full-size G-code for the Ginger One with the start and end sequence of the Ginger quick start guide, relative extrusion and one constant feedrate on every line.
- `Toolpath to Robot Lines`: the toolpath as PTP lines with extrusion and speed for the `DXR Generator`, for flat layers with a vertical tool.
- `Quick Start`: the flat example now ends in the file for the machine (Ginger G-code, and robot lines into a DXR file); the demo parts lie on positive coordinates.
- `Desktop Test Print`: every printer has its own start, layer change and end, taken from the BambuStudio, PrusaSlicer and OrcaSlicer profiles: Bambu Lab P1P / P1S / X1C (layer notifications `M73 L`, `M991`, purge line at the front), Prusa MK4 and MINI, Creality Ender-3 and K1, Elegoo Neptune 4. New presets: Bambu Lab A1, Bambu Lab H2D (start and end left open: no plain start is documented for it).
- Grasshopper 2: `Ginger G-code` and `Desktop Test Print`.

### Added (demos and bed)
- `Print Bed`: shows the bed of the machine in the Rhino viewport (plate, grid every 100 mm, origin) and checks that every connected path lies on it and below the machine's height.
- `Quick Start`: five examples instead of three, standing in two tidy rows on one 1000 x 1000 mm bed: 1 flat layers with ribs and bottom, 2 non-planar, 3 multi-axis, 4 a plate with an opening whose wall `Infill Wave` joins to the outer wall, 5 a block leaning 55 degrees printed with 45 degree layers. New output C: `Desktop Test Print`. The robot stands beside the middle of the bed.

### Fixed
- Found by running 1.3.0 in Grasshopper on a plate with a round opening:
  - `Round Corners`: a U-turn (the path coming back beside itself, at every infill joint) now gets its half circle from the distance of the two lines alone. Before, the cut was searched for and landed on a different place from layer to layer, so the turn hung up to 11 mm beside the one below and `Path Check` reported unsupported beads.
  - `Infill Cells`: a layer whose walls are the same as those below gets the same line, and every joint of the layer below is remembered as a pair of places. A round wall is cut into different pieces on every layer by the slicer; small cells next to it could appear on one layer and be gone on the next.
  - `Robot Program`: `$BASE` in the KRL file is counted from the robot's foot, not from the origin of the Rhino model.
- `Quick Start`: the flat demo part lies further on the bed, so its skirt stays on positive coordinates and `Ginger G-code` does not warn.
- `Easy Slicer`: an empty Geometry input says "Connect your part" instead of a collect error; the report says when walls of openings are only reached by moves without extrusion and which infill joins them.
- `Infill Chambers` on angled layers: what is carried from layer to layer moves straight up with the part.
- `DXR Generator`: every layer is counted. Before, a layer was only seen when the last step of the ramp climbed more than 0.2 mm; where the ramp ended closer below the next layer, that layer got no `layer_sub.nc` call and the number of layers in the header was too low (102 instead of 120 on the demo part). A layer is now a stretch of at least five points at one height, and the call sits on the first point of the ramp.

### Changed
- Icons: no ground behind the glyph. Every icon exists twice, with dark lines and with light lines. The toolbar gets the light lines when Rhino 8 or 9 on the Mac runs in dark mode; components on the canvas always get the dark lines (the canvas stays light). Grasshopper 1 has no icon pairs of its own, so the plug-in chooses. The toolbar keeps what it got at start: after switching the appearance, restart Rhino.
- The Toolpaths section is now **Slicer Curves** and its components are named like their Slicer counterparts: `Curve Fill Zigzag` (was Single Path Fill with Lines), `Curve Fill Contour` (Single Line Fill with Offsets), `Curve Fill Cells`, `Curve Fill Euler`, `Curve Fill Cross Lines` (Curve Boundary Infill), `Curve Continuous Infill`, `Curve Continuous Path` (Continuous Toolpath), `Curve Wall and Zigzag` (Continuous Path from Boundary), `Curve Join and Order` (Optimized Toolpath), `Curve Uncross` (Suppress Self Intersections), `Curve Bridge`. Existing definitions keep working: only names and place changed.
- Slicer toolbar order: settings, slice, walls and fill, path, check and values, output, open interface.
- Angled printing (`Slice` with an angle): every layer now starts in the middle of its lowest edge, on the bed; the skirt goes around the whole footprint on the bed; contours smaller than one bead (where a layer just touches the part) are left out; `Path Check` counts beads that lie on the bed as supported.
- `Infill Wave` on angled layers: sides that climb from the bed keep their wavelength and count their waves from the bed, and a wave grows by a small step per layer instead of appearing at full depth.

### Fixed
- `DXR Generator`: numbers were read and written in the computer's number format. On a computer set to German, outside Rhino's own number handling, `331.682` became `331682,000`. The DXR writer now always uses a decimal point.
- `Infill Sketch`: a sketch line that crosses an earlier one is left out, with a warning naming both lines. Before, both were built and the path crossed itself on every layer.
- `Continuous Path`: a wall the nozzle reaches by a travel move (the wall of an opening next to a chamber wall, for example) starts where it started on the layer below, so its seam stays in one place.

## [1.2.1] - 2026-11-11

Found by running the whole Slicer tab in Grasshopper (Rhino 9) on parts with openings.

### Added
- First version for Grasshopper 2 (Rhino 9) in `LARGERslicer.GH2`: nine slicer components and three DXR components on the same slicer core. See its README for what is ported and what is tested.
- `Quick Start` now builds three labelled examples: flat layers, non-planar layers along a guide surface, multi-axis layers along a guide curve.

### Fixed
- `Start and End`: the skirt ends exactly opposite the first point of the part and stops one bead spacing before its own beginning. The move across to the part is the shortest one, square to the wall; before, it could run as a long diagonal close alongside wall and skirt. If the part starts further in (bottom fill first), that move is a travel.
- `Infill Wave`: the wall of an opening that a dip reaches is now part of the line (no travel move to it on every layer). A meander no longer runs into an opening.
- `Infill Cells`, `Infill Wave`, `Infill Chambers`: joints no longer jump between layers. A slicer hands every layer over with slightly different points; the joints are now placed by the shape and by where the layer below has them. The wall of an opening is opened once instead of several times.
- `Bottom Fill`: with several openings the contour fill could cross itself at one link; such a place is re-joined.
- `Round Corners`: travel moves stay straight.
- `Path Check`: infill on top of a solid bottom layer counts as supported.

## [1.2.0] - 2026-11-11

### Added
- `Infill Chambers` (Slicer tab): a band of closed chambers along the inside of the wall, as boxes or as a truss with diagonals, joined into the continuous wall path. Chambers stand on those of the layer below, also on twisting or tapering parts.
- `Infill Sketch` (Slicer tab): draw your infill. Curves sketched over the part in top view become ribs that follow them from wall to wall, joined into the continuous wall path.
- `Desktop Test Print` (Slicer tab): scaled-down G-code of the same toolpath for small filament printers (Bambu Lab, Prusa, Creality, Elegoo and other Marlin or Klipper machines). Path, bead width and layer height shrink by the same factor; the component checks bed size, bead width against the nozzle and layer height, and suggests a scale. Start and end code are generic.
- `Infill Wave` (Slicer tab): one inner line that swings between the wall and a set depth, as a smooth wave, a truss or a meander. Every crest runs along the wall for two bead widths; the line is joined into the continuous wall path. Wavelength and Depth scale the pattern, Origin shifts it along the wall.
- `Infill Cells`: new `Stretch` input makes the cells longer along the pattern direction.
- `Machine Profile` (Slicer tab): describes how a printer wants its extrusion values instead of hard-wiring machines. E = cross section x length x Flow x Factor, with an extra factor for the first layer, an optional filament diameter and a choice between the squashed-bead and the width x height cross section. Presets: generic pellet extruder (volume), filament 1.75 / 2.85 mm, Weber DXR robot (factor 1.128, value multiplied by P1 on the controller) and Ginger (factor 0.21), taken from the GCODE MAKER of the FH Muenster definition at 100 % flow. Connect it to the new `Machine` input of `Print Settings`; `Quick Start` places it.
- `Infill Cells` (Slicer tab): honeycomb or grid infill as part of the one continuous wall line. Every cell is a closed loop half a bead spacing inside the cell, so neighbouring loops fuse into double walls; a spanning tree joins all loops, the walls of holes and the outer wall with short bridges into a single closed line that never crosses itself. The outer wall is opened in one place only. Because the layer stays one closed contour it also prints in spiral (vase) mode. The pattern has a fixed origin, so the cells stand above each other in all layers.
- `Single Line Fill with Cells` (Toolpaths tab): the same for a single boundary curve.
- `Slice`: non-planar and multi-axis slicing through a new `Guide` input. A guide surface gives non-planar layers, either with a flat first layer and a top that follows the guide, or with all layers following the guide (printing on a curved base). A guide curve gives multi-axis layers that stand square to the curve, for parts that grow along a bent axis. The model is mapped into a flat space, sliced with the normal pipeline and mapped back, so walls, bottom fill, ribs, spiral, seam, rounding, start/end and `Path Check` all work on these layers. The tool axis is square to the layer (or vertical for 3-axis printers) and the local layer height goes into the extrusion.

### Changed
- `Infill Wave`: new `Meet` option (on by default). Every dip reaches until it meets something: the dip coming from the opposite side, in the middle of the part, or the wall of a hole. Both end in a flat piece and fuse, which is what makes a waved or trussed part stiff. Opposite sides get the same number of waves so the dips face each other; `Depth` is now the limit (0 = as far as the part allows).
- `Infill Wave` rebuilt: the line follows the wall and dips in at regular intervals. Every straight side gets a whole number of equal waves, corners stay clear so dips of two sides cannot collide, and on round parts the wave is anchored to the layer below so it keeps its place on twisting and tapering shapes.
- `Path Check`: a handful of stray points off the layer below is reported as a note instead of a failure, and the closing pass over the seam is no longer counted as a crossing.
- `Continuous Path` now prints flat layers by default (Mode = Layered) with a 20 mm ramp at one fixed place instead of 100 mm. In Spiral mode, layers with ribs or cells spliced into the wall are printed flat as well: before, up to 60 % of the path ran between two layers and the infill climbed with the wall.
- `Machine Profile`: the Weber DXR preset uses the factor 1.128 of the GCODE MAKER (a Cura value, at 100 % flow) instead of 1/3.
- New logo: one continuous line that climbs in loops and ends at the nozzle. `docs/` holds a 1024 px logo, a GitHub social preview image and the website draft.
- `Path Check` explains unsupported beads as an overhang: how far the wall leans, what the limit is for the current bead width and layer height, which layers are affected, and what to do (guide surface, tilted plane, cut the part).
- `Continuous Path` (Layered): a layer with several closed walls (a ring, a part with holes) now starts on the wall the layer below ended on. That is one travel move per layer instead of two.
- Toolpaths tab rewritten on the fill engine of the Slicer tab. `Single Path Fill with Lines`, `Single Line Fill with Offsets`, `Continuous Toolpath`, `Continuous Path from Boundary`, `Single Line Fill with Euler` and `Continuous Infill` keep their names, inputs, outputs and IDs (old definitions still open) but now return one line at bead-width spacing that never crosses itself, in milliseconds instead of seconds. A zigzag that cannot fill a shape in one line follows the outline instead and says so. Inputs that are no longer needed (bridges, undercuts, ArcWelder) are kept and marked as unused.
- `Suppress Self Intersections` now really removes crossings: the stretch between two crossing parts is run the other way round, so the line stays one line. `Optimized Toolpath` orders, flips and joins curves into one path and reports gaps it could not close.
- `Feedrate Calculator` outputs the same feed rate for every move. F is the speed along the path, so constant speed means constant F; the old scaling with segment length made the speed fluctuate on unevenly spaced points.
- `Continuous Toolpath`, `Continuous Path from Boundary`, `Single Path Fill with Lines` and `Single Line Fill with Euler` wrote to six outputs although they have one. Grasshopper stopped with "Output parameter Index [1] too high or too low", and the single output received intermediate polylines instead of the fill path. They now output the continuous fill path.
- `Feedrate Calculator` never outputs F0 any more. A zero-length segment (the placeholder in front of the first point) was the source of the `F0` in the first movement line of the easy slicer in the SETUP definition.
- `DXR File Health Check` now fails a file in which a movement line runs with feed rate 0 (a move with F0 never finishes) and warns when the first movement line has no feed rate.

- New icon set for all components and a new plug-in logo: minimal line glyphs in one ink colour with one accent colour per group (slicer blue, toolpaths teal, DXR/export orange, CNC green, utilities purple), 24 px with 2 px margin. Generated by `scripts/generate_icons.py`.
- `Infill Ribs`: distributed ribs divide every wall side into equal cells, short spans are built first, a distributed rib never ends against another rib, and ribs keep apart by the distance between their middles.
- `Path Check`: a few points just over the limit are reported as a note instead of a failure; only clearly unsupported points (more than 1.5 x the limit) are output as points.

- `Bottom Fill`, pattern Contour: rebuilt as a connected Fermat spiral (after Zhao et al. 2016). The fill of a layer is one line that never crosses itself and starts and ends side by side at the wall; pockets and the rings around holes are spliced in as side trips, and the walls of holes become part of the fill line, so no travel move crosses the fill. Auto uses a zigzag only where it is one line and starts where the layer below stopped, otherwise Contour.
- Layer changes in bottom layers: layers alternate between wall-then-fill and fill-then-wall, so each layer starts directly above the point where the layer below ended. The wall meets the fill on a straight piece of wall and runs one bead spacing past its start, so the outer wall is closed.
- `Path Check`: new test and output `Crossings` - the path must never run across its own bead within a layer.

- `Continuous Path`, Layered: the seam is now a fixed ramp. At the seam the path climbs one layer height over the ramp length while it keeps going round, and every layer climbs at the same place, so inside the ramp zone each pass lies exactly one layer height above the pass below. Nothing is printed twice and the extrusion stays constant; only the first ramp and one closing pass at the top fade. Without a seam input the seam sits in the middle of the longest straight piece. The `Alternate` input is gone.
- `Start and End`: the skirt is printed first and runs on into the outer wall as one continuous bead (no travel move in between).
- `Walls`: new `Position` input (drop-down): bead inside the geometry (default), centred on it, or outside.
- `Quick Start` spells out all input and output names.
- `DXR Generator`: a speed value of 0 is never written to a movement line; it is replaced by the neighbouring speed and reported.
- Same outline on consecutive solid layers gives exactly the same fill line.
- The slicer core no longer depends on Rhino's native library for simple geometry (`Toolpaths/Geo.cs`), which makes it testable outside Rhino.

### Added
- New `Slicer` tab (first stage of the toolpath rebuild; the existing `Toolpaths` components are unchanged). All components share one `Toolpath` data type that carries tool axis, local layer height, bead width, flow and role per point:
  - `Print Settings`: bead width, layer height, speed, flow, overlap, minimum radius, resolution and a Preview switch in one place.
  - `Slice`: cuts open or closed Breps, surfaces, extrusions, SubDs and meshes into layers with its own triangle cutter (about 10-70 ms for 200-250 layers in tests). Plane and angle input for angled slicing such as 45 degrees.
  - `Walls`: turns the model contour into wall paths. The first wall is inset by half a bead width, further walls follow at bead spacing (bead width x (1 - overlap)); holes are handled. Uses Clipper2 for offsetting (new dependency `Clipper2Lib.dll`).
  - `Infill Ribs`: stiffening ribs as part of the continuous path. A rib is a hairpin with both legs one bead spacing apart; it stops one bead spacing before the opposite wall or a neighbouring rib. Ribs are placed with points, curves or planes and/or distributed evenly. With `Meet`, two ribs from opposite walls meet inside the part and their joint alternates sides from layer to layer (`Stagger`), so the ribs interlock. Rib points are tagged with the role `Infill`.
  - `Continuous Path`: Spiral (vase mode, path blends from layer to layer, flat first and last loop with fading height) or Layered (scarf seam over a ramp length, optional alternating direction, zigzag for open contours). Optional seam point or curve.
  - `Bottom Fill`: solid first layers as part of the continuous path, zigzag (turned 90 degrees every layer, ends chained from layer to layer) or concentric. Lines lie one bead spacing apart and end one bead spacing from the wall; the wall starts next to the fill so the path turns from the wall into the fill. In Spiral mode the bottom layers are printed flat and the spiral starts on top of them.
  - `Round Corners`: replaces every corner by an arc that leaves and rejoins the path tangentially (exact radius on wall corners, half circles on zigzag turns and rib tips, S curves on sideways steps). Separate radius for rib feet. Skipped in Preview.
  - `Start and End`: skirt around the first layer before the part and an exit move (sideways off the part, then lift) or a custom exit curve with its own flow factor, so the extruder neither starts nor stops on the part.
  - `Path Check`: support test - a path point may sit at most half a bead width beside the path of the layer below, otherwise the bead hangs in the air. Outputs the unsupported points, the offset per point and a plain-language report (bead shape, travel moves).
  - Usability: freshly placed components bring their own drop-down lists and sliders, show their state as a label (Spiral, Zigzag, Preview, OK ...), have their own icons, and the path preview is coloured by role (wall, infill, bottom, seam, travel, skirt).
  - `Quick Start`: dropped on an empty canvas it builds the complete chain with a demo part and the house settings (5 mm bead, 2 mm layer) and removes itself.
  - `Layers to Curves` / `Curves to Layers`: open interface. Layers come out as plain curves (one branch per layer) and any curves go back in as layers, so own patterns can be tried in a script or with standard components without changing the plug-in.
  - `Infill Ribs`: curves drawn in top view are followed by the rib from wall to wall (projected along the layer normal, so it also works for tilted layers). Distributed ribs now stand square to the wall, come from one wall at even distances, avoid wall corners and narrow leftover cells, and take over their position from the layer below.
  - `Bottom Fill`: pattern Auto (one continuous zigzag where a direction allows it, otherwise contour) and Contour with double offset after Bi et al. 2022.
  - `Extrusion and Speed`: extrusion per move from local layer height and bead width; a changing height is compensated either by flow or by speed. Outputs points, tool planes, E, F, layer height, layer index and role.
- Rhino 9 support: the plugin now also builds for `net8.0` / `net8.0-windows` against the Grasshopper 9 SDK, and `build-package.sh` / `build-package.bat` create a dedicated `rh9_0` Yak package (net48 + net8.0 + net8.0-windows) next to the Rhino 8 and Rhino 7 packages. Components run in Grasshopper 1 inside Rhino 9; Grasshopper 2 is not supported yet.

## [1.1.13] - 2026-10-23

### Added
- Added `DXR Variable Width` utility component: scales the XE extrusion values of a DXR program along X, Y or Z so the line width runs from Width Start to Width End (Linear, Smooth or Gamma transition, optional fixed range, factor cap and skirt-aware range). Outputs the scaled code plus segments, widths, factors, colors and layer indices, and draws a colored width preview. When placed on the canvas it creates and connects sliders for the widths and value lists for Axis and Mode. Replaces the `Python 3 Script` in the Weber/Ginger definition and works in Rhino 7 and Rhino 8 (output verified identical to the script).

### Documentation
- Added a central documentation index and separate German and English KUKA recovery guides.
- Reorganized the German DXR25 manual around normal operation, file loading, printing, and symptom-based troubleshooting; retained E1 recovery as a special case.
- Updated machine-guide links and references to the current combined Grasshopper definition.

## [1.1.12] - 2026-07-29

### Changed
- Refined utility component icons to better match function semantics at 24x24 and align with the established dark-blue icon style.
- Harmonized remaining mixed-language input/output labels and descriptions in newly added utility components to English.

## [1.1.11] - 2026-07-29

### Added
- Added `Curve Pattern Split` utility component for modular fixed/variable curve segmentation.
- Added `Fast GCode DXR Preview` utility component with cached parsing and 3D ribbon or conduit line preview modes.
- Added `G-Code Diff Check` utility component for line/coordinate comparison between original and remapped code.
- Added `GCode E Remap MultiPart` utility component for XE recalculation with multi-part mapping and optional outline handling.
- Added `Overlap Tester Var Width` utility component for variable-width overlap analysis and heatmap output.
- Added `Surface Thickness Heatmap` utility component for per-part thickness sampling, rebuild surfaces, and heatmap mesh generation.

## [1.1.10] - 2026-07-28

### Fixed
- Recolored affected custom component icons to match the darker blue reference icon style used by existing LARGERslicer components.
- Updated icon tone consistency for: `CadPackageExport`, `CncUtilityExport`, `FastDeconstructPoint`, `GCodeRobotCodeMaker`, `NameCreator`, `PathCreatorMultiaxial`, `PreviewComponent`, `PrintPathCreatorPlanar`, and `RobotCodeCreator`.

## [1.1.9] - 2026-07-28

### Fixed
- `DXR File Health Check`: direct `Code Input` now collects full connected data (including lists/trees) and validates once, preventing Grasshopper grafting-style repeated solves and long runtime when code comes from upstream components.

## [1.1.8] - 2026-07-28

### Changed
- `DXR File Health Check` now supports optional direct `Code Input` validation, allowing checks without a saved file.
- Simplified outputs to `Checked File`, `Status`, and `Report` (removed separate GO/NO GO and cabinet sheet outputs).
- Increased default `Large File Threshold MB` from 8 MB to 25 MB.

### Added
- Added Z-value safety checks in movement lines (including negative values).
- Added build plate protection rule: any detected `Z <= 0` is `NO GO`.
- Added first-layer safety warning: first positive layer below `1.5 mm` is flagged as warning.

### Fixed
- Reduced `DXR File Health Check` icon visual footprint to match standard Grasshopper icon density.

## [1.1.7] - 2026-07-28

### Fixed
- Packaging hotfix: `build-package.sh` now always copies fresh build outputs into package root `LARGERslicer.gha` before `yak build`, preventing stale plugin binaries from being published.
- Synced manual install bundle files in `Plugin Installation Files/LARGERSlicer/` from the latest net48 release build.
- Prevented regression where older component naming/icon state could reappear after package updates.

## [1.1.6] - 2026-07-28

### Fixed
- Restored plugin-facing CNC Utilities and export registration metadata in component constructors for stable category visibility.
- Fixed `CAD Package Export` user-facing log text to English.
- Ensured `DXR File Health Check` registration metadata is explicit so the component appears reliably in Grasshopper.

### Changed
- Aligned assembly/file/informational version metadata with package version to avoid stale plugin loading across updates.

## [1.1.5] - 2026-07-28

### Fixed
- Hotfix for `Fast Deconstruct Point` component registration to ensure stable loading and placement in Grasshopper.

### Verified
- Confirmed unique component GUIDs across the plugin (no duplicate `ComponentGuid` values).

## [1.1.4] - 2026-07-28

### Added
- Added `DXR File Health Check` component with dedicated GUID and icon for operator-facing GO/NO-GO file validation.
- Added printable cabinet sheets for GO/NO-GO workflow and NO-GO immediate help with QR links to repository and issue tracking.

### Changed
- Simplified and hardened DXR/GCode preflight logic for clearer readable/filename/content rule status in cabinet output.

## [1.1.3] - 2026-07-27

### Changed
- Refined `CNC Utilities 08` and `Fast Deconstruct Point` icons to match the existing icon language with transparent backgrounds.

## [1.1.2] - 2026-07-27

### Added
- Added `Fast Deconstruct Point` utility component for high-performance point decomposition into X/Y/Z outputs.

### Fixed
- Fixed curve-tool robustness in `Join Open Contours` and `Alternate Curves` for safer ordering and direction handling.
- Updated component icons to match the CNC Utilities icon style, with a dedicated icon for the fast point utility.

## [1.1.1] - 2026-07-27

### Fixed
- Package publish follow-up: released a new package version so Rhino Package Manager upgrades continue from 1.0.48 after 1.1.0 became unavailable on Yak.

## [1.1.0] - 2026-07-27

### Changed
- Renamed the previous Thekenfront toolchain to CNC Utilities (CU_01 to CU_08) with generic CNC-oriented naming for broader workflows.
- Added bilingual DE/EN compatibility aliases for key GHPython export scripts while preserving legacy German inputs and outputs.

### Added
- Added a full 24x24 icon set for CNC Utilities components and wired all CU components to embedded PNG icons.
- Added CAD package export helper components and export naming utilities used by the updated export pipeline.

### Added
- Optimized Toolpath component with icon
- Versioning strategy documentation
- Yak package configuration

## [1.0.48] - 2026-03-14

### Added
- TH_01 Orient: Neuer Input 'Drehwinkel' (default 0°).
  Rotiert die Brettorientierung um die Top-Achse.
  Typisch: 0° / 90° / 180° / 270° um Laenge und Tiefe zu tauschen.

## [1.0.47] - 2026-03-14

### Changed
- TH_01 Orient komplett ueberarbeitet: Neue optionale Referenzflaechen-Inputs.
  - 'Oberseite' (Surface): Definiert die Stapelrichtung (Z). Bretter liegen parallel dazu.
  - 'Frontflaeche' (Surface): Definiert die Tiefenrichtung (Y).
  - Ohne Referenzflaechen: Automatische Erkennung ueber BBox-Dimensionen
    (duennste Achse = Front, Z-Ausrichtung = Top).
  - Neuer Output 'Quell-Frame' zur visuellen Kontrolle der erkannten Orientierung.
  - Alte Inputs (Index, Auto) entfernt.

## [1.0.46] - 2026-03-14

### Fixed
- TH_01 Orient: Korrektes Achsen-Mapping fuer die gesamte Pipeline.
  Kreuzprodukt-Reihenfolge korrigiert (nFront x nTopPerp statt nTopPerp x nFront)
  und Source-Plane auf (nRight, nFront) gesetzt.
  Ergebnis: X=Brettlaenge, Y=Fraestiefe (variabel), Z=Stapelhoehe.
  Bretter liegen jetzt parallel zur Ober-/Unterseite und passend auf dem Solid.

## [1.0.45] - 2026-03-14

### Fixed
- TH_01 Orient: Achsen-Mapping zurueck auf v1.0.42-Stand (Front→Z, Hoehe→Y).
  Bretter werden von vorne nach hinten gestapelt (Tiefe = Stapelrichtung).
  Jedes Brett ist ein vollhohes, vollbreites Schichtbrett.

## [1.0.44] - 2026-03-14

### Fixed (fehlerhaft – korrigiert in 1.0.45)
- TH_01 Orient: Falscher Achsentausch, Stapelrichtung und Hoehe vertauscht.

## [1.0.43] - 2026-03-14

### Changed
- TH_06 Saugelemente komplett ueberarbeitet: L-foermige Saugelemente mit
  vertikalem Anschlagbrett + horizontalem Basisbrett pro Seite
- Neue Eingaben: Einstecktiefe (5mm), Anschlag-Staerke (30mm),
  Basis-Hoehe (20mm), Basis-Ueberstand (50mm)
- Neuer Ausgang: Gefraeste Bretter (Bretter mit Einsteck-Taschen an beiden Enden)
- TH_07 BOM erweitert: nimmt jetzt auch Basis-Bretter links/rechts als optionale Eingaben

## [1.0.42] - 2026-03-14

### Fixed
- TH_01 Orient: Komplett ueberarbeitete Ausrichtung mit PlaneToPlane statt zweistufiger Rotation.
  Front- und Ober-/Unterseitenflaeche werden im Originalsystem gleichzeitig erkannt,
  sodass Bretter zuverlaessig parallel zur originalen Ober-/Unterseite liegen.

## [1.0.41] - 2026-03-14

### Changed
- Thekenfront: Alle Komponenten-Namen, Portbezeichnungen und Fehlermeldungen auf verstaendliches Deutsch umgestellt
- Thekenfront: TH_01 Orient verwendet jetzt zweistufige Ausrichtung – Roll-Korrektur stellt sicher, dass Bretter parallel zur originalen Ober-/Unterseite liegen

### Fixed
- TH_03 Slice: Doppelte Fehlermeldungen und defekte Info-Listen-Initialisierung bereinigt

## [1.0.40] - 2026-03-14

### Fixed
- Fixed Thekenfront slicing so fuge boards include the full board-plus-gap height instead of only tagging a regular 30 mm board
- Fixed TH_03b Fuge Split not producing split parts for valid fuge positions in common one-fuge setups

## [1.0.39] - 2026-03-14

### Fixed
- Reworked Thekenfront workflow to remove cyclic Grasshopper wiring between depth and block generation
- TH_04 Depth now outputs scalar depth data and board length instead of composite board objects
- TH_05 Block and TH_07 BOM now consume split boards plus depth lists in a linear pipeline

### Changed
- Renamed Thekenfront inputs and outputs to be clearer and closer to the intended planning terminology
- Added wiring guide for the full Thekenfront workflow in `documentations/THEKENFRONT_BAUPLAN.md`

## [1.0.38] - 2026-03-14

### Fixed
- Fixed Yak packaging so Rhino Package Manager receives the current integrated LARGERslicer binaries for net48, net7.0, and net7.0-windows
- Fixed missing Thekenfront components in Rhino after package installation caused by stale packaged runtime folders

### Changed
- Package build scripts now sync root runtime folders and dist artifacts from bin/Release before yak build

## [1.0.37] - 2026-03-13

### Added
- Integrated Thekenfront Fräsvorbereitung toolset directly into existing LARGERslicer plugin (no separate plugin)
- New Thekenfront components in LARGER category:
  - TH_01 Orient
  - TH_02 BBox
  - TH_03 Slice
  - TH_03b Fuge Split
  - TH_04 Depth
  - TH_05 Block
  - TH_06 Saug
  - TH_07 BOM
  - TH_08 Export
- Shared Thekenfront board data models for cross-component pipeline

### Changed
- Thekenfront slicing logic now preserves residual height in fuge width distribution and supports automatic/manual fuge centers
- Thekenfront split logic now operates on per-board fuge metadata from slicing stage
- Thekenfront depth logic now computes stepped depth per board over local Z ranges
- Thekenfront suction logic now outputs left/right simplified stair outlines alongside suction bodies

## [1.0.18] - 2025-01-XX

### Fixed
- **CRITICAL**: Fixed Rhino 7 compatibility issues
  - Added separate Grasshopper package references for Rhino 7 (7.0.20314.3001) and Rhino 8 (8.0.23304.9001)
  - Fixed `Intersection.MeshLine` API compatibility between Rhino 7 and Rhino 8 using conditional compilation
  - Added `rhino_version` and `minimum_rhino_version` to manifest.yml for proper package compatibility detection
- Fixed package installation and uninstallation issues in Rhino 7 and Rhino 8

### Changed
- Package now correctly builds separate .gha files for net48 (Rhino 7) and net7.0/net7.0-windows (Rhino 8)
- manifest.yml now includes proper Rhino version compatibility information

## [1.0.17] - 2025-01-XX

### Added
- CNC Program component: Direct Brep/NURBS support (no mesh conversion required)
  - Breps and NURBS surfaces are now processed directly for higher precision
  - Mesh support remains available as fallback
- CNC Program component: Improved outline generation using actual geometry footprint
  - Outline now uses the actual geometry footprint (projected onto XY plane) instead of bounding box
  - Works correctly for circles and irregular geometries
  - `GetGeometryFootprintFromBrep`: Extracts footprint from Breps using edge curves

### Changed
- CNC Program component: Z-sampling now uses Brep face intersections for higher precision
  - `ZAtXYBrep`: Samples Z heights directly from Brep faces using curve-surface intersection
  - `ZAtXY`: Generic function supporting both Mesh and Brep
- CNC Program component: All geometry processing functions now support both Mesh and Brep
  - `GenerateBoustrophedonPath`, `MovePointInward`, `FindBoundaryIntersection`, `FindConnectionPathToOutline` all support Brep

### Fixed
- CNC Program component: Outline generation for circular geometries now uses actual footprint instead of bounding box

## [1.0.16] - 2025-01-XX

### Fixed
- CNC Program component: Corrected Z-axis coordinate system logic
  - Geometry Z coordinates are now correctly interpreted as positive (material remaining, e.g., +5mm = 5mm remain)
  - CNC Z coordinates: CNC_Z = -geometryZ (directly negative, relative to table surface at Z=0)
  - ZP (Z-Position oben) is now correctly positive: Materialstärke * 100 + 100 (absolute position above table)
  - Example: geometry Z=5mm → CNC_Z = -5mm = -500 increments; 30mm material → ZP = 3100 increments

### Changed
- CNC Program component: ZP calculation now uses only material thickness (independent of geometry)
- CNC Program component: Improved validation for Z values (warns if geometry Z exceeds material thickness or would result in positive CNC Z)

## [1.0.15] - 2025-01-XX

### Added
- CNC Program component: Underlay Thickness input parameter (default: 200 increments = 2mm) for XX308 command
- CNC Program component: Added descriptive comments to all HPGL commands explaining their function

### Changed
- CNC Program component: XX308 now always enabled at start (XX308,1,{thickness};) and disabled at end (XX308,0;)
- CNC Program component: Removed Underlay boolean input (now always active with configurable thickness)

## [1.0.14] - 2025-01-XX

### Fixed
- CNC Program component: Vacuum strength now correctly integrated into PB2 command (PB2,1,{level};) instead of separate PB9 command
- CNC Program component: PB2 now sets vacuum level directly: PB2,1,{strength}; for levels 1-10, PB2,0; for off

## [1.0.13] - 2025-01-XX

### Added
- CNC Program component: Vacuum strength input (0-10) with PB9 command
- CNC Program component: Extraction height (XX306) automatically calculated from material thickness + 3.3mm brush length

### Changed
- CNC Program component: Removed PU (Pen Up) commands between path segments - toolpath is now continuous (only MW commands)
- CNC Program component: PU only used at start of first segment and after tool changes

## [1.0.12] - 2025-01-XX

### Added
- CNC Program component: Tool change functionality
  - Tool List input: Optional list of tools (11, 21, 31) for each path segment
  - Tool Spindle Speeds input: Optional list of spindle speeds (RPM) for each tool
  - Automatic tool change sequence: ZP → XX220 → SP → ZP → XX150
  - Tool change validation: Ensures tool list matches segment count

### Changed
- CNC Program component: PLT generation now processes segments individually to support tool changes
- CNC Program component: Tool change sequence follows HPGL Manual specifications (Index 220)

## [1.0.11] - 2025-01-XX

### Added
- CNC Program component: New input parameters for advanced HPGL control
  - Material Thickness (mm) - for ZP calculation and MW Z-value adjustment
  - Tool selection (11, 21, 31) - for SP command (left, middle, right)
  - Spindle Speed (RPM) - for XX150 command
  - Acceleration Down/Up (1-4) - for AS command (cutting and rapid acceleration)
  - Automatic vacuum zone calculation based on bounding box width in Y direction
- CNC Program component: ZP command (Z-Position oben) - Materialstärke + 10mm safety distance
- CNC Program component: SV command (Set Vacuum) - automatically calculated from object width
- CNC Program component: AS command (Acceleration Select) - separate acceleration for cutting and rapid
- CNC Program component: MW Z-values now relative to material surface (subtract material thickness)

### Changed
- CNC Program component: All HPGL commands (SP, XX150, SV, ZP, AS) now available in single unified mode
- CNC Program component: Removed Header Mode parameter (SIMPLE/EXTENDED distinction)
- CNC Program component: All commands validated against HPGL Manual (Generation 3)

### Fixed
- CNC Program component: AS command format corrected (AS,{down},{up} with comma after AS)
- CNC Program component: All HPGL command syntax validated and corrected according to official manual

## [1.0.10] - 2025-01-XX

### Fixed
- CNC Program component: Fixed bounding box expansion for rotation - now correctly calculates expanded bounding box based on rotation angle
- CNC Program component: Fixed retract height - now uses absolute 50mm (max build space) instead of relative height
- CNC Program component: Removed unused code and cleaned up function signatures

### Changed
- CNC Program component: Bounding box is now properly expanded when rotation angle is applied (trigonometric calculation)
- CNC Program component: Retract height is clamped to maximum build space (50mm) to prevent exceeding machine limits

## [1.0.9] - 2025-01-XX

### Fixed
- CNC Program component: Fixed path segments jumping back - improved connection logic with retract for distant segments
- CNC Program component: Fixed outline contour issues - removed duplicate points and double rotation, now properly aligned

### Changed
- CNC Program component: Segment connections now use retract logic (50mm) when segments are far apart (> 2*max(dx,dy))
- CNC Program component: Outline contour now has exactly 4 points (no duplicate closing point)
- CNC Program component: Outline is properly axis-aligned in rotated coordinate system (no double rotation)

## [1.0.8] - 2025-01-XX

### Added
- CNC Program component: Automatic outline contour generation - adds bottom outline to cut out parts from plate
- CNC Program component: "Add Outline" parameter to enable/disable outline contour
- CNC Program component: Angle rotation parameter for toolpath lines

### Changed
- CNC Program component: Removed Curve input parameter (simplified to Geometry-only input)
- CNC Program component: Outline contour is automatically added after boustrophedon path (moves down to bottom, then cuts outline)

## [1.0.7] - 2025-01-XX

### Fixed
- CNC Program component: Fixed issue where component failed when only Curves input was provided (without Geometry)
- CNC Program component: Both Geometry and Curves inputs are now properly optional - component works with either one

### Changed
- CNC Program component: Improved input validation and fallback logic when Geometry cannot be converted

## [1.0.6] - 2025-01-XX

### Added
- CNC Program component: Direct Curve input support - can now accept curves directly without geometry
- CNC Program component: Retract logic for connecting multiple curves (50mm retract height)

### Changed
- CNC Program component: Geometry input now has priority over Curves input
- CNC Program component: Improved path connection between multiple curves with proper retract movements

## [1.0.0] - 2024-12-05

### Added
- Initial release of LARGERslicer
- DXR Generator component for creating DXR files from toolpaths
- DXR Postprocessor component for converting GCode to DXR format
- Machine Settings components (basic and extended)
- Continuous Toolpath component with undercut handling
- Multiple infill pattern components:
  - Spiral patterns
  - Contour/Zigzag patterns
  - Hilbert curves
  - Fermat spirals
  - Grid patterns
  - Lines patterns
- Toolpath optimization components:
  - Optimized Toolpath
  - Eulerian Path
  - Bridge Curves
  - Join Open Contours
  - Suppress Self Intersections
  - Align Curves
  - Alternate Curves
- Utility components:
  - Date Timestamp
  - Desktop Path
  - Safe Component
  - Custom Preview Lineweights
  - Feedrate Calculator
  - RTree Closest Point
  - RTree Sort
  - Stream Freeze
  - Super Printpath Preview
- CNC Program component
- Comprehensive icon system with professional SVG icons
- Full documentation in documentations/ folder

### Technical Details
- Supports Rhino 7 and Rhino 8
- Targets .NET Framework 4.8 and .NET 7.0
- Cross-platform support (Windows and macOS)
- Professional icon design following Grasshopper guidelines

---

## Version History Format

Each version entry follows this structure:

```markdown
## [VERSION] - YYYY-MM-DD

### Added
- New features

### Changed
- Changes in existing functionality

### Deprecated
- Soon-to-be removed features

### Removed
- Removed features

### Fixed
- Bug fixes

### Security
- Security fixes
```
