# LARGER.slicer – features

Content basis for the website. Every item is backed by a component or the changelog. Status:
**released** = in 2.0.20 (the latest version in `LARGERslicer/CHANGELOG.md`), **next** = on `main` under "[Unreleased]" in
the changelog, not released yet, **idea** = not built yet. The lists below were written up to 2.0.5 and do not yet name every
later component (Formwork tab, Curve tools, DXR second row, Fit to Machine, Model Check, Plate Layout/Sequence, Screen Pattern …):
the changelog is the full record (audit 2026-12-09).

## What it is

A slicer for large-format 3D printing (pellet extruders, robots, gantries) and a toolbox for 3-axis milling,
inside Rhino and Grasshopper. Developed and tested at FH Münster by Moritz Wesseler (research associate);
so far used mainly for the internal prints of the lab. One continuous print line is the idea behind every
path: no stops, no travel moves, checked before it reaches the machine.

- Grasshopper 1 (Rhino 7, 8, 9) and Grasshopper 2 (Rhino 9), macOS and Windows – released
- One slicer core for both, tested outside Rhino on a console bench – released
- Installers in `SETUP` (Mac and Windows) that also bring the robot library – released

## Start without knowing everything

| Feature | Components | Status |
|---|---|---|
| Quick Start: eight complete examples on one bed (flat with ribs, non-planar, multi-axis, an opening with waves (Infill Wave), angled, Easy Slicer, the non-planar head on the Ginger One, a textured vase) | Quick Start | released |
| Easy Slicer: model in, checked print path out (slice, walls, bottom, infill, one line, round corners, skirt, exit, check) | Easy Slicer | released |
| Path Planner: model in, planned print path out (several ways of building the path are compared, the best comes out, the others as variants). Needs the optional planner library, which is not part of the public plug-in; without it the component says so | Path Planner | next |
| Design Rules before modelling: what bead width and nozzle allow, how thick to model a wall | Design Rules | released |
| Reports in plain words on every check component (what is wrong, what to change) | all checks | released |
| Says what you see and why: legend of the viewport colours in every Quick Start note, Path Check labels its points (in the air, crossing), Slice says flat / angled and where the first and last path lie, Walls says when a surface gets a centred bead, Path Check suggests what to try for overhangs, the version under the Quick Start title and at the end of every Path Check report | Quick Start, Slice, Walls, Path Check | next |
| FAQ from real student questions (colours, heights, surfaces, guides, Bambu/Orca, which file for which machine) | `docs/FAQ.md`, `docs/FAQ.de.md` | next |
| House definition version 2: the three workflows of the lab (Ginger, robot multi-axis, own robot path) with LARGER.slicer only | `SETUP/…V2.gh` | released |
| Extrusion factor test: walls with three factors per machine, measure, get the new factor | `SETUP/LARGERslicer Extrusion Factor Test.gh`, Material Factor | released |
| Examples for students: seven explained examples in German (vase, box with a top, ornaments, fan by layer, the UR5, milling on the Zünd), each with Control Panel and Result | `LARGERslicer - Beispiele für Studierende.gh` | released |
| Control Panel and Result: the settings and the verdict of a group in one place, no wires | Control Panel, Result | released |

## Machines

| Feature | Components | Status |
|---|---|---|
| Ginger One (Marlin and Klipper): full-size G-code with its start and end sequence, 3D model, Printer Simulation with collision check | Machine, Machine G-code, Printer Simulation (Ginger G-code hidden from 2.0.5) | released |
| Weber DXR25 on a KUKA KR120: DXR files, temperatures of all zones, file health check | Robot Program, DXR Generator, Machine Settings (Extended), DXR File Health Check | released |
| Own robot kinematics (any six-axis arm with spherical wrist), tool, cell; KRL program; simulation | Robot, Robot Tool, Robot Cell, Robot Program, Robot Simulation | released |
| Universal Robots UR3, UR5, UR10 and e-Series without the Robots plug-in: URScript, Save script, Upload to robot, the arms as Universal Robots draws them | Robot, Robot Tool, Robot Cell, Robot Program, Robot Simulation | released |
| Fan by layer for the Weber DXR | Fan Schedule | released |
| Rail and turntable | External Axis | released |
| The FH Münster cell in 3D (floor, pedestal, bed, fence, glass, walls); own cells from a .3dm | Cell Geometry | released |
| Your own machine: a `.machine` text file plus a `.3dm` with the layers Frame, Bed, Z, Y, X, TCP; it moves in the simulation | Machine, Machine Profile | released |
| Desktop test print: the same path scaled down for Bambu Lab, Prusa, Creality, Elegoo | Desktop Test Print | released; next version: automatic scale is a standard scale (1:5, 1:10 ...), written into header and file name |
| Solid for Slicer: a surface without thickness made into a closed body and saved as STL for Bambu Studio, OrcaSlicer, Cura or PrusaSlicer | Solid for Slicer | next |
| Fit a part to the machine: stand it on a face (click it in Rhino, or Auto: least overhang), turn it, scale it to the largest standard model scale (1:5, 1:10, 1:20, 1:50, 1:100, 1:500 ...) that fits the bed and its kept-free areas; shows what is thinner than one bead at that scale. The scale travels with the geometry through Slice into G-code, KRL and URScript headers and the file name (`_M1-50`) | Fit to Machine | new, Grasshopper 1 only; checked in a Rhino 9 slot, not yet on the canvas by hand |
| Fit to Machine for angled layers: with Plane and Angle (as on Slice), Auto picks the face AND the turn about Z with the least overhang over the leaning layers (every face it can stand on, turned in 5 degree steps), lists the next best ways; Slice warns when it cuts other layers than the part was placed for; Quick Start example 9 uses it | Fit to Machine (Plane, Angle) | next; checked in a Rhino 9 slot with tests/OrientBench (UNIKAT parts) and Quick Start example 9 solved in Grasshopper 1; not printed, no robot reach check, not in Grasshopper 2 |
| Bambu Lab P1P, P1S, X1 Carbon / X1E, A1, A1 mini, P2S, H2S, A2L as machines: ready-to-print .gcode from the Bambu Studio start/end templates, filament nozzle presets 0.2–0.8 mm, bed, cutter-corner and head checks (not yet run on a printer) | Machine, Machine G-code, Print Settings (Nozzle Preset) | next |
| Bambu Lab multi-nozzle printers on one nozzle: H2D, H2D Pro (right), H2C (left fixed), X2D (main), H3C, P3C (Bambu Studio templates; plain .gcode not confirmed on these) | Machine, Machine G-code | next |
| Bambu Lab: AMS slot fixed (1-4) or chosen on the printer (writes a .gcode.3mf print file with the filament for the AMS mapping), short start without wipe, levelling and vibration check | Machine (AMS Slot, Short Start), Machine G-code | new in 2.0.7, first prints on the X1C |
| Send the print over the local network and start it: Bambu Lab (LAN with Developer Mode, or Bambu Connect), Klipper/Moonraker, Prusa (PrusaLink), OctoPrint, Creality stock firmware, Elegoo Centauri Carbon | Send to Printer | new in 2.0.7, tested against local test servers, not yet on printers |
| Export: one component from the path to the file for every machine (G-code, Bambu .gcode.3mf, KRL, URScript, Weber DXR, scaled desktop test print); a Machine also sets the extrusion profile in Print Settings. First step of merging the machine and output components (audit 2026-12-07) | Export | next, checked on a bench in Rhino 9, not yet on the canvas |
| Extrusion as numbers, not code: E = section × length × flow × factor per machine | Machine Profile | released |
| Materials with start values (PETG, rPETG, PLA), own materials, material factor from measured widths | Material, Material Factor | released |
| Robots hanging from the ceiling or on a gantry rail, safety zones beside the fence for braking distances | – | idea |
| Connect a new machine in minutes (tutorial, MCP server) | – | idea |

## Slicing and paths

| Feature | Components | Status |
|---|---|---|
| Slice any geometry: Breps, surfaces, SubDs, meshes, open or closed | Slice | released |
| Non-planar layers along a guide surface, multi-axis along a guide curve, angled (45°) printing with sacrificial start/end layers | Slice | released |
| Follow the surface: rings on the part's surface as the printed head of 2024, with the measured bead law | Slice | released |
| Walls inside, centred or outside; bottom and top fill (zigzag, Fermat spiral) | Walls, Bottom Fill | released |
| Infill as part of the one line: ribs, honeycomb/grid cells, waves/truss/meander, chambers, drawn infill | Infill Ribs, Infill Sketch, Infill Cells, Infill Wave, Infill Chambers | released |
| Infill without the wall: the infill alone as its own path (ends open at the wall or closed), or wall and infill as two paths in one file | Split Infill, Join Paths | built, checked in Grasshopper 1, Grasshopper 2 untested, not printed |
| One continuous path: layered or spiral, seam modes, bridges between shells, min layer time, max volume rate | Continuous Path | released |
| Round corners, skirt, brim and exit move | Round Corners, Start and End | released |
| Textures in the wall (knit, pixels, ribs, waves, loops, a picture) | Surface Pattern | released |
| Nets and woven walls from a shell: laps that swing up and down (open meshes, knots) or sideways (woven), drift, hooks (curl), knot blobs, round free strands | Fishnet | new in 2.0.7, tested in G-code, first prints on the X1C |
| Cavities without modelling walls or mid-surfaces: rough closed bodies (or a grid of rooms, rooms along curves, at points, channels) cut out of every layer in 2D, minimum wall to the outside also above and below, self-supporting pointed roofs, Max Wall hollows out every thicker place (an even shell from any shape); walls of rooms side by side joined into one line by bridges | Cavity Rooms, Cavities, Quick Start example 12 | built, checked in the core in Rhino 9, not on the canvas, not printed |
| Model check for centre surface models (Continuous Toolpath Model): crossings, T-joints, surfaces closer than 0.8 bead widths, pieces per layer, small holes (bridged with a drill dent on request) | Model Check | next |
| Offset along the normals: surfaces, Breps, SubDs and meshes moved square to the surface by one or several distances (along, against, both sides), sharp or round corners on Breps; Solid gives the wall between surface and offset (closed parts: a hollow shell); offsets that would fold through a tight bend are measured and left out with a warning | Offset Along Normals | next; checked in a Rhino 9 slot (core and the Grasshopper 1 component in a document in memory), not on the canvas by hand, Grasshopper 2 built but not run |
| Continuous Model: skin and ribs (centre surfaces, also SubD) joined into one Continuous Toolpath Model: every rib a fold 0.8 to 0.9 bead widths wide that turns back at its free end, ribs on ribs (branched folds), crossing ribs split into two folds, a rib from skin to skin or a ring of ribs opened at one end (End Gap), corners rounded; checks with sections that every layer is one line | Continuous Model | next; checked in a Rhino 9 slot on 9 test models (box, facade, SubD tube, leaning curved rib, tree, cell ring, X, 2 x 3 grid): one line in every tested layer, sections drawn and looked at; not sliced with Slice, not printed, not on the canvas by hand, Grasshopper 2 built but not run |
| Mid Surfaces: a print path (Continuous Path) back to smooth NURBS mid surfaces, one per wall piece between corners and web joints and one per infill web, u along the bead and v over the layers, common edges shared exactly; thickness per surface from the bead width (bead width, same volume or narrowest place), joints as curves, touching walls as point pairs, thickened bodies to look at; print plane to use plane turns the part into its position of use | done |
| Self-supporting check, envelope and best build angle; support fins | Self Support Check, Self Supporting Envelope, Best Angle, Support Fins | released |
| Curve tools: continuous fills from your own outlines | Curve Fill …, Curve Continuous Path, Curve Bridge … | released |
| Extrusion and speed from the local layer height and bead width | Extrusion and Speed | released |
| Weave: beads of two neighbouring walls grip into each other (shift, width, snake, teeth), 14 patterns compared, test series with protocol | Weave Zones, Weave, Weave Variants, Weave Test, Joint Data | released |
| Reshape: same layers and material, more print height where the part needs it (fanned layers, wider beads, extra layers), eight variants compared, also for finished G-code and .dxr | Shape Field, Reshape Path, Compare Variants, Reshape Code | released |
| Test series for any part: factors and levels to variants, random print order, specimens laid out on the beds with ids and a protocol, evaluation of the filled-in protocols (mean, scatter, 5 % fractile, joint strength and stiffness) | Test Matrix, Test Bed, Test Results | new, checked in Grasshopper 1 |
| Screen panels: flat lattices for facades and room dividers, one continuous line per layer, rows touching at one bead spacing, twelve patterns, reliefs that close, lean, twist or breathe with height; with a border a solid for vase mode in any slicer | Screen Pattern | new, checked in Rhino 9 and Grasshopper 1, Body sliced in Bambu Studio, OrcaSlicer and Cura, not printed |

## Checks before the machine

| Feature | Components | Status |
|---|---|---|
| Path Check: crossings, support, bead shape, travel, layer times, beads into the bed | Path Check | released |
| Non-planar check for a vertical nozzle (bead height, head collision) | Non-Planar Check | released |
| Multi-axis check along the real tool axis (bead heights, tilt, turning speed, flow) | Multi-Axis Check | released |
| Robot: reach, axis ranges and speeds, collisions of robot, tool, axes, printed part, bed and cell | Robot Program | released |
| Print bed: every path on the bed and below the machine's height | Print Bed | released |
| Copies on the plate: copy, scale, turn, arrange G-code, paths or geometry; checks bed, kept-free areas and spacing; printed one after the other (head, beam, robot tool kept clear) or together layer by layer (lift over all parts, stops at each seam) | Plate Layout, Plate Sequence | next |
| DXR/G-code file health check (F0, empty, names, Z) | DXR File Health Check | released |
| Read any G-code (Cura, Simplify3D, PrusaSlicer, AiSync, Weber .dxr) and check it the same way | Import G-code | released |
| Slicing logic of one's own: points or target planes from a script become a toolpath (missing widths, heights, layers filled in by named rules), and a toolpath back into lists | Path from Planes, Deconstruct Toolpath | next |
| Robot cell and robot tool as files: a `.machine` with arm, base, work base, cell model, rail and turntable, tool; `.tool` files with TCP, weight, model | Robot Cell (Machine), Robot Tool (File) | next |

## CNC milling (Zünd G3)

| Feature | Components | Status |
|---|---|---|
| Open formwork box of five boards from its inner size: boards built and laid flat with dimensions, bill of materials, cut sheet (PDF) and CSV | Formwork - Box | built 09.12.2026, unreleased |
| Zigzag 3D milling with outline, cutter database, PLT (HP-GL) for Zünd Cut Center | CNC - Program, CNC - Cutter Selector (hidden from 2.0.5; old files open) | released |
| Board workflow (formwork): orient, split into layers, milling depth, raw block, fixtures, bill of materials, export | Formwork tab (CNC Utilities 01–08 up to 2.0.4) | released |
| Rough and finish a height model: rings in levels, ball finishing in three axes at once, cut out with tabs, skin or slope; tool change from the magazine; time estimate | CNC - Plate, CNC - Cutter, CNC - Rough and Finish | released |
| 12 parametric reliefs to mill (site model, facade, scales, diamond facets, gyroid, labyrinth, topography …) | CNC - Relief | released |
| Quick Start for the Zünd: a topography, first run in foam | CNC - Quick Start | released |

## New in 2.0.5 (released 2026-11-26)

| Feature | Components | Status |
|---|---|---|
| Extruder Lag: stops and starts planned from a measured model of the extruder (screw leads, nozzle speed follows the flow, wipe, limited screw pull), and the Extruder Lag Test that measures it | Print Tuning, Extruder Lag Test | next: checked in G-code with a simulated extruder, not printed |
| Print Tuning: speeds by line type (wall, infill, bottom, skirt, support), coasting, prime, travel lift; followed by Machine G-code, DXR and KUKA | Print Tuning | released |
| Fan Schedule for G-code machines (M106 S0-255 / M107 after the layers) | Fan Schedule, Machine G-code | released |
| Own flat and ball cutters in CNC - Cutter (Cutter 6 and 7), Module 11/21/31 for every cutter | CNC - Cutter | released |
| Paths of one's own for the Zünd: cutter, feed and depth per curve, feed per point, PLT | CNC - Own Path | next |
| Cutting data as .mill files (material x cutter: RPM, feed, plunge, finishing feed, step down, stepover; depth per pass by diameter), from the Zünd router table; own files in Documents/LARGER/Milling (docs/MILLING_DATA.md) | CNC - Plate, CNC - Cutting Data, CNC - Rough and Finish, CNC - Easy Mill | next |
| Infill Ribs filters crossing drawn curves (rows Spacing and Meet) | Infill Ribs | released |
| Draw your own infill as its own step again: curves drawn in top view become ribs in the one line (also in LARGER.app as Drawn infill) | Infill Sketch | next (on the tab again, GH canvas test open) |
| Bottom Fill closes the top (Top Layers) | Bottom Fill | released |
| Design Rules from the Print Settings (CO90 exactly as Walls prints it), output Layer Range | Design Rules | released |
| One bead-height limit in Non-Planar Check and Multi-Axis Check (0.8 x bead width), NaN for unmeasured points, Path Heat greys them | Non-Planar Check, Multi-Axis Check, Path Heat | released |
| Real contours of non-planar layers from Layers to Curves; Curves to Layers with First Layer Height | Layers to Curves, Curves to Layers | released |
| UR safety: TCP of an own tool or the AE20 turned the right way, upload only of an OK program, approach in the simulated configuration, wrist singularity and joint speed checks, what is not checked named in the report | Robot Tool, Robot Program, Robot Cell, Robot | released |
| G-code: moves down onto the part at print speed; Machine G-code warns when the machine's profile replaces the one in Print Settings | Machine G-code | released |
| Weber DXR25 profile (1.0) with the AE20 when the toolpath carries the Ginger or a filament profile | Robot Program, Toolpath to Robot Lines | released |
| G-code to DXR: connected Machine Settings win over the G-code header and keep the Fan Schedule | G-code to DXR | released |
| Tabs tidied: Formwork tab, a second DXR row, Save Text File on Export; little-used tools hidden or search-only (old files open) | – | released |
| Grasshopper 2: Formwork, CAD Package Export, Path Heat, DXR tools, Print Tuning; Quick Start with Control Panel and Result per example | Grasshopper 2 plug-in | released |

## Wishes from the old house definition

Found in the corrected V1 file (audit 09.12.2026); not built, values not taken over (they were for factor 1.128):

- **Material weight and time** next to the result (V1: density 1.24 g/cm³ x volume, print time).
- **Non-planar end**: only the last layers follow the surface (V1 toggle "non planar end"); today possibly with a guide in Slice, untested.
- **Seam adaptive**: the seam moves with the shape (V1 slicing mode "Seam Adaptive [beta]").
- **Adaptive bead width with min/max** and "automatic thickening" in the slicer itself (partly in DXR Variable Width).
- **Open seam** with length and bulge (V1: 3 / 3 mm, bulge 0.4).

## Good for a "Version 2.0" story

The first house definition mixed native Grasshopper clusters with the Robots and Pufferfish plug-ins. Now
everything the lab prints and mills runs on LARGER.slicer's own components: own robot kinematics, cell,
simulation and collision check; own machines from text files; one path type from the slice to the file;
checks that explain themselves; CNC from relief to PLT. Version 2 of the house definition needs no other
plug-in.

## Where beginners struggle, and what helps already

- Too many components and inputs → Quick Start, Easy Slicer, tooltips on every input, numbered groups.
- Not knowing whether a file is safe → reports that say OK / GO / READY or what to change.
- New machines need code → `.machine` file and `docs/OWN_MACHINES.md`; still too hard (see ideas).
- Extrusion values differ per machine → Machine Profile, Material Factor, the factor test file.
- Missing step-by-step tutorials and videos → idea.
