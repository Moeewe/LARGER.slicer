# Questions from the first slicing

Questions students ask when they slice their own part for the first time, with the answers. Collected
from real questions (the first: a facade module drawn as one surface, printed with a robot, December 2026).
**English** · [Deutsch](FAQ.de.md)

Before you ask: **name your version.** It stands under the title of Quick Start and at the end of every
Path Check report ("LARGER.slicer 2.0.18 ..."). Many answers depend on it.

---

## What do the colours and marks in the Rhino viewport mean?

| You see | It is |
|---|---|
| Beads from terracotta (bottom) to night blue (top) | the print path, one bead per printed line. In a wireframe view the same colours as lines. |
| An orange bead | the seam, where one layer goes over to the next |
| Thin orange lines | moves without material: travel, and the exit move off the part at the end (Exit Length, Exit Lift on Start and End) |
| A small cross | where the path starts |
| Red points labelled **in the air** | Path Check: these beads lie more than half a bead width beside the layer below, so they hang over it |
| Red points labelled **crossing** | Path Check: the path crosses itself, lays a bead into a bead already printed, or a travel goes through the print |
| Red geometry without a label | something Grasshopper draws itself (points, curves of an output); it turns green when you select its component |

Up to version 2.0.18 the paths were thin lines: walls blue, travel grey, infill orange, and Path Check
drew its points as plain red crosses without labels.

The same legend stands in every "How it works" note of Quick Start.

## Why does my path start above the bottom of the part and end before (or above) its top?

- **Bottom:** the path is where the nozzle runs, and the nozzle runs on top of each layer. The first path
  lies one first layer height above the bottom of the part, never on the bed.
- **Top:** only whole layers are printed. A part of 59.3 mm in 2 mm layers gets 30 layers; the last path
  then runs 0.7 mm *above* the top (more than half a layer was left over). A part of 58.6 mm gets 29;
  the last path runs 0.6 mm below the top.
- **Sloped walls:** each layer is cut at its middle and the contour is lifted to its top, where the nozzle
  runs. On a wall that leans, the path lies a little beside the surface.

Slice says all this in a remark ("Heights: 30 layers; the first path runs 2 mm above ...").

## My part is a single surface, not a solid. Does that work?

For the large printer: yes. Slice takes surfaces, Breps, SubDs and meshes, open or closed. A surface
gives open contours, and Walls lays one bead **centred** on them; Position (Inside / Outside) only
applies to closed contours. Walls says so in a remark. Further walls are only added to closed contours.

## Why does the path move inward at the bottom and top of my surface module?

Up to version 2.0.18: where a layer cuts your surface all the way round (a ring without an opening or a
hole), the contour is closed, and Walls with Position *Inside* put the bead half a bead width inside it.
Where the window or the bolt holes break the ring, the contour is open and the bead was centred. So the
wall jumped half a bead width in and out, and Path Check marked the first layers after each jump as
"in the air". Since 2.0.19 a part drawn as a surface is centred everywhere (Walls says "centred (surface)").
In older versions choose *Centred on the geometry* at Position. To have the outer face exactly on the
surface, give the part a thickness (a closed body) or choose *Outside the geometry*.

For Bambu Studio, OrcaSlicer, Cura or PrusaSlicer: no. They slice closed bodies only, so a surface gives
"missing layers" or empty layers. Use **Solid for Slicer** (Slicer tab, Output): it thickens the surface
(centred or to one side), checks that the body is closed and saves an STL. Print it normally there, not in
vase mode: vase mode needs a closed outline per layer around the whole part. If the bottom edge leans or
is curved, the body stands on a line only and the slicer reports an empty first layer: cut it flat about
1 mm above the bottom (Cut tool) or lay it on its side. Solid for Slicer says so in Info.

Want to print the very path the large printer will print, scaled down? Use **Desktop Test Print**: it
writes G-code for Bambu Lab, Prusa, Creality, Elegoo and other printers directly.

## I removed the guide curve of Example 3. Why does the nozzle not follow the part any more?

Without a guide, Slice cuts flat layers (or tilted by Angle). It says so: "flat" under the component and
"flat (no guide)" in Info. Guide Mode 0 and 1 and Tool Axis only act with a guide.

To make the layers follow the part:

| Part | Choose | Tool |
|---|---|---|
| grows along a bent axis | a **guide curve** along its spine (Example 3), or Guide Mode 5 without a guide: Slice finds the axis | tilts with the layers (robot) |
| top or bottom is curved | a **guide surface** (Example 2), or Guide Mode 4: the top of the part is the guide | tilts with Tool Axis 0 (robot), vertical with 1 |
| leans in one direction | **Angle** on Slice (Example 5) | square to the layers (robot) |
| overhangs, any printer | Guide Mode 2 **Follow the part** | stays vertical |

A guide curve may be **any curve in space**, bent in any direction. "Double curvature" is a property of
surfaces, not curves. Draw the spine of your part from its foot to its top.

Start with the simplest that works: flat layers first, and only when Path Check finds beads in the air,
the next row. With a robot, read the Report of Robot Program (reach, axes, collisions) and play the
simulation before you save the DXR.

## Path Check says "CHECK THE SUPPORT". What now?

The path is the middle of the bead. A bead holds when it lies on the bead below, so a path point may sit
at most half a bead width beside the layer below. The report says how far the wall leans, which angle the
bead and layer height can carry, which layer height would carry it, and what to try, simplest first:
a lower layer height or a wider bead, then tilted layers, then layers that follow the part.

## Which file goes to which machine?

| Machine | Component | File |
|---|---|---|
| Ginger One (Marlin, Klipper) | Machine G-code | `GIN_....gcode` |
| Robot with Weber DXR | Robot Program, DXR Generator, then DXR File Health Check | `DXR_....dxr` (short ASCII name, at most 45 characters) |
| Desktop printer, scaled | Desktop Test Print | `TEST_....gcode` |
| Desktop slicer (Bambu Studio, OrcaSlicer ...) | Solid for Slicer | `SOLID_....stl` |
