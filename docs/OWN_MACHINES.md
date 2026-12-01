# Your own machine in LARGER.slicer

LARGER.slicer knows the Ginger One, the Weber DXR on a KUKA robot and the Bambu Lab desktop printers
([below](#built-in-desktop-printers-bambu-lab)). Any other machine is added
without code: a small text file (`.machine`) for the G-code, and, if you want to see it move, a
Rhino file (`.3dm`) with its 3D model. A robot arm comes from the library of the Robots plug-in.

This guide takes you through four cases:

1. [A G-code printer, no model](#1-a-g-code-printer-no-model) – five minutes
2. [A bed slinger](#2-a-bed-slinger)
3. [A gantry with its 3D model](#3-a-gantry-with-its-3d-model) – it moves in Printer Simulation and is checked for collisions
4. [A robot (Robots library)](#4-a-robot-robots-library)

Three templates lie in `EXAMPLE FILES/Machines/`: `Template Gantry.machine` + `Template Gantry.3dm`
(a 300 x 300 mm filament gantry with frame, bed, Z rails, beam and head), `Template Bed Slinger.machine`
and `Template Pellet Gantry.machine` (a 1 m pellet printer like the Ginger One, extrusion as a volume).
Copy one, rename it to your printer and change the values; every line is explained in the file.

---

## Where the files go

| File | Folder |
|---|---|
| `My printer.machine` | `Documents/LARGER/Machines` (macOS: `~/Documents/LARGER/Machines`, Windows: `Documents\LARGER\Machines`) |
| `My printer.3dm` (optional) | next to it, **same name** – or named in the file with `model = ...` |

Every `.machine` file in that folder appears in the list of every **new** `Machine` component (as
"Manufacturer · Name"). A file anywhere else can be used with the `File` input of `Machine`.
Pass the folder on as it is: the model is found by its name.

---

## The `.machine` file

Plain text, one `key = value` per line, then the code blocks. Lines that begin with `#` are
comments. Keys and blocks:

| Key | Example | Meaning |
|---|---|---|
| `name` | `Template Gantry` | Name of the machine (required) |
| `manufacturer` | `Me` | Shown before the name in the list |
| `kind` | `gantry` | How it moves: `gantry`, `bedslinger`, `delta`, `belt 45`, `robot` (see below). Default `gantry` |
| `prefix` | `TPG` | Start of the file names (at most 6 letters) |
| `extension` | `.gcode` | File ending |
| `bed` | `300 x 300 x 300` | Print area X x Y (x height) in mm, from 0, 0 in the front left corner of the bed |
| `extrusion factor` | `1` | E = bead width x layer height x length x flow x this factor |
| `first layer factor` | `1` | Extra factor on the first layer |
| `filament diameter` | `1.75` | 0 = E is a volume (pellet extruder); larger = E is a length of filament of this diameter |
| `section` | `bead` | `rectangle` (width x height) or `bead` (squashed bead with round sides) |
| `travel speed` | `6000` | mm/min for moves without extrusion; 0 = the highest speed of the print settings |
| `min move time` | `50` | ms. Printing moves shorter than this are joined where the path stays within 2 % of the bead width, so a Marlin board keeps up (its buffer runs dry on very short moves and it stutters). 0 = off (default); Ginger One (Marlin): 50. Not needed for Klipper |
| `material` | `PLA` | Written where a code says `{material}` |
| `bed temperature` | `60` | Written where a code says `{bed}` |
| `nozzle temperature` | `210` | Written where a code says `{nozzle}` |
| `fan` | `100` | Percent; written as 0..255 where a code says `{fan}` (Marlin `M106 S{fan}`), as the percent where it says `{fan %}` |
| `set <name>` | `set purge length = 40` | Any value of your own, written where a code says `{purge length}` |
| `model` | `Template Gantry.3dm` | The 3D model (`.3dm` or `.obj`), relative to the `.machine` file |
| `retract` | `0.8` | Filament printers: E pulled back before a travel of 1 mm or more, pushed forward before the next bead. 0 = off (default; pellet machines use Coasting and Prime instead) |
| `retract speed` | `1800` | mm/min of the retraction |
| `max volume rate` | `21` | mm³/s the hotend melts at most. Machine G-code slows the moves that would ask for more (as Max Volume Rate of Continuous Path; the lower of the two counts) |
| `nozzles` | `0.2 0.4 0.6 0.8` | mm: the nozzles the machine takes. Machine G-code stops a bead it cannot lay (a 5 mm pellet bead on a desktop printer: choose a Nozzle Preset) |
| `keep free` | `0 0 18 28` | A rectangle X0 Y0 X1 Y1 of the bed the path must stay out of (repeat the line for more); a warning names the points inside |
| `note` | `Load the filament first.` | Shown in the info of Machine and as a remark of Machine G-code |

| Block | Written |
|---|---|
| `[start]` | before the print |
| `[layer]` | at every layer change; `{layer}` = number of the layer (1, 2 ...), `{layer0}` = the same counted from 0, `{z}` = its height, `{percent}` = share of the layers done |
| `[after layer 2]` | once, when layer 2 is done (e.g. the fan on); any number |
| `[end]` | after the print |

In every block `{layers}` is the number of layers; `{top z}` is the highest point of the path + 0.5 mm
and `{park z}` 100 mm above it (at most the build height minus 2 mm), for lifting the nozzle off the
part in the end code. `{layer1 x}`, `{layer1 y}`, `{layer1 w}`, `{layer1 d}` are the corner, width and depth of
the first layer (for a bed mesh of the print area only), `{time}` / `{minutes}` the print time, and in
`[layer]` `{remaining}` the minutes left. Any number value works with a plus or minus: `{nozzle-20}`, `{top z+2}`.

AMS (Bambu Lab): a line that starts with `{ams}` is written only when `AMS Slot` is set on `Machine`, one that starts with `{no ams}` only when it is not; `{ams slot}` is the slot counted from 0 (`AMS Slot` 4 = `T3`). The built-in P1S, P1P and X1 use it to load the filament of the slot at the start (`M620 S{ams slot}A` … `T{ams slot}` … `M621`) and to pull it back at the end (`T255`). `AMS Slot` 5 = choose on the printer: the G-code loads filament 1 (`T0`, with `M620 M` remap on) and `Machine G-code` writes a Bambu print file `.gcode.3mf` (G-code, its MD5, slice info with the filament, plate and model settings, placeholder thumbnails); started from the microSD card, the printer asks which AMS slot to use. For it the machine file sets `bambu model` (X1: BL-P001, P1S: C12, P1P: C11), `bambu printer` and `filament colour`.

The same file works in LARGER.app (`kind`, `bed` with height, `model`); the app ignores the keys
it does not use.

### What the kind decides

| kind | flat layers | non-planar, nozzle vertical | angled / multi-axis (tool tilts) | How its model moves |
|---|---|---|---|---|
| `gantry` | yes | yes | **no** | Z, then Y with Z, then X with Y and Z |
| `bedslinger` | yes | yes | **no** | the bed (and layer Y) moves in Y, the head in X and Z |
| `delta` | yes | yes | **no** | only the effector (layer X) |
| `belt 45` | yes, at the belt angle | **no** | only at its belt angle | as a gantry |
| `robot` | yes | yes | yes | not by Printer Simulation: use the Robot tab (see 4) |

`Machine G-code` checks every layer of the path: a layer in one tilted plane needs a tilting tool,
a curved layer can be printed with a vertical nozzle. What the machine cannot print is an **error**
("NOT PRINTABLE on Template Gantry [Gantry (X, Y, Z)]: 12 layer(s) lean up to 45 degrees ..."); the G-code
is still written, so you can look at it, but do not run it. Non-planar layers on a gantry get a
grey remark (allowed, worth knowing): check the head against the part in `Printer Simulation`.

---

## Built-in desktop printers: Bambu Lab

For printing a large part scaled down on a desktop printer (0.4, 0.6 or 0.8 mm nozzle, flat or gently
non-planar), `Machine` lists **Bambu Lab · P1S, P1P, X1 Carbon / X1E, A1, A1 mini, P2S, H2S, A2L**. They are
`.machine` files inside the plug-in (`LARGERslicer/Resources/Machines`, read like your own files;
the `Definition` output of `Machine` shows the text, so you can save a copy and change it).

**How to use them**

1. Scale your part to the size you want on the desktop bed (Rhino `Scale`), put it on the bed:
   0, 0 is the front left corner of the plate.
2. `Print Settings` → `Nozzle Preset`: choose the filament nozzle that is screwed in
   ("0.4 mm nozzle, filament printer ..."): bead 0.42 / 0.62 / 0.82 mm and layer 0.2 / 0.3 / 0.4 mm as
   in Bambu Studio's standard profiles; Resolution becomes 0.3 mm. Speed 50 mm/s (the default) is a
   good start; `Min Layer Time` (Continuous Path) about 8 s for small layers.
3. Slice as usual, `Machine` → the Bambu model, `Machine G-code` → `Save G-code`.
4. Copy the `.gcode` file to the **top folder of the microSD card**, put it into the printer and start
   it on the screen. Load the filament on the spool holder by hand first.

**What the files do** (values from the Bambu Studio profiles on GitHub, `resources/profiles/BBL`):

| | P1P / P1S / X1 Carbon / X1E | A1 | A1 mini |
|---|---|---|---|
| Build volume | 256 × 256 × 250 mm, CoreXY (`gantry`) | 256 × 256 × 256, `bedslinger` | 180 × 180 × 180, `bedslinger` |
| Start | Bambu Studio's start template, condensed: homing, nozzle wipe and scrub, mechanical check, bed mesh **of the first layer**, load line on the bed at the front (Y 1 to 11) | the same for the A1: purge at the left, wiper brush, bed mesh, prime line on the front edge | as the A1, with the A1 mini coordinates |
| Kept free | the cutter corner (0 to 18 × 0 to 28 mm) and the load line strip (Y 0 to 12): a warning names points inside | – | – |
| Extrusion | filament 1.75 mm, factor 1, bead section, relative E (`M83`, Bambu needs it), 0.8 mm retraction before travels of 1 mm or more | same | same |
| Limits | 15 mm³/s (between generic PLA 12 and Bambu PLA Basic 21), travel 200 mm/s | same | same |
| Temperatures | PLA 220 / bed 55 (Textured PEI), part fan 100 % from layer 2 | bed 65 | bed 65 |
| Plate | `set plate z trim = -0.04` for the Textured PEI plate; 0 for smooth PEI and cool plate | -0.02 | -0.02 |
| Progress | header with time and layer count, `M73 L`, `M991` (layer notify), `M73 P R` at every layer | same | same |

**P2S, H2S, A2L** (the newer single-nozzle printers) use Bambu Studio's templates of 2026 as they are,
resolved for one PLA spool in **filament slot 0** (the way Bambu Studio writes a one-spool file): the
firmware macros for homing, wipe (`G150`) and load line (`G130`), the material load (`M620 S0A` … `T0` …
`M621 S0A`), the chamber cooling for PLA (H2S), the bed mesh of the first layer. Left out: calibration,
buzzer, timelapse, air purification, the obstacle scan under the bed for prints over 145 mm, the
special branches for 0.2 and 0.8 mm nozzles (a slightly different flush) and the per-layer fan ramp of
the P2S. `{nozzle diameter}` is the nozzle of the print settings.

| | P2S | H2S | A2L |
|---|---|---|---|
| Build volume | 256 × 256 × 256, CoreXY | 340 × 320 × 340, CoreXY | 330 × 320 × 325, `bedslinger` |
| Kept free | load line, X 98 to 142, Y 0 to 3 | X 248 to 292, Y 0 to 3 | X 143 to 187, Y 0 to 3 |
| Plate trim (textured / smooth) | 0.01 / 0.03 | -0.01 / 0 | -0.04 / -0.01 |
| File | USB drive | USB drive | microSD card or USB drive |

Left out of the start code (P1, X1, A1): the AMS (filament change, `M620`/`M621`), the X1 lidar and flow
calibration, the buzzer, timelapse. **Min Move Time is off**: the Bambu firmware takes the short moves
Bambu Studio itself writes; no stutter was reported for the speeds used here (a forum report of an A1
stuttering on circles of very short travel moves at high speed is the only one found).

**Non-planar.** The nozzle stays vertical; the files carry `head = 0.5 40 4 30` (nozzle tip radius,
cone angle, cone length, head radius: about 4 mm of nozzle below a head of 30 mm radius, **estimated,
not measured**). With it, `Machine G-code` runs the head check of `Non-Planar Check` itself: layers
whose height changes by more than about 4 mm within 30 mm (roughly 7 degrees between neighbouring
beads) are **NOT PRINTABLE**. Tested: a head sliced along its own surface collides everywhere (as
expected for a desktop head); a saddle-topped hull with a gentle top (about 5 degrees) passes.
Measure your hotend (how far the nozzle tip stands below the fan duct) and set `head` in your copy.

**Known limits.** Plain `.gcode` is documented by Bambu only through the `.gcode.3mf` of Bambu
Studio; plain files start from the screen of the X1, P1 and A1 (forum and staff reports). Bambu Studio
cannot send a plain `.gcode` over the network. A P1 with an AMS attached may refuse an external-spool
file (error 07FF-2000-0002-0004): unplug the AMS. **Not included:** the two-nozzle printers **H2D,
H2D Pro and X2D** (their start code maps the filament to one of two nozzles, heats, wipes and
calibrates both: one nozzle alone cannot be set up safely without a printer to test on) and the
hotend changers **H2C, H3C, P3C**. None of the files has run on a printer yet: stay at the printer
for the first layer of the first print.

---

## 1. A G-code printer, no model

Easiest way, in Grasshopper:

1. Place `Machine`. Choose "Generic · G-code machine (Marlin, Klipper)" as a start.
2. Type a `Name`, your `Start Code`, `Layer Code`, `End Code` (one line per item, or a panel
   with several lines), the `Extrusion Factor` and, for filament, the `Filament Diameter`.
   Choose the `Kind`.
3. Press `Save machine`. The file is written to `Documents/LARGER/Machines/<Name>.machine`.
4. Connect `Machine` → `Machine` of `Machine G-code`, your toolpath → `Toolpath`, press
   `Save G-code`.

Or write the file by hand – the smallest one that works:

```text
name = My printer
kind = gantry
bed = 500 x 500
extrusion factor = 1
[start]
G21
G90
G28
M83
[end]
M84
```

Without a model, `Machine` and `Printer Simulation` draw the bed as a grey plate, and the
collision check takes the head as a round body (radius twice the bead width, at least 50 mm across, 150 mm
high) over the nozzle.

## 2. A bed slinger

Write `kind = bedslinger` (see `EXAMPLE FILES/Machines/Template Bed Slinger.machine`). The G-code is
the same as for a gantry: the path is in the coordinates of the bed. What changes:

- `Printer Simulation` moves the **bed** (layer `Bed`, and layer `Y` if you have one) by -Y, so the
  part rides on it, and the head (`X`) only in X and Z. The printed path (`Printed`) moves with
  the bed.
- For the model use the layers `Frame`, `Bed`, `Z` (the X beam that goes up and down), `X` (the
  head) and `TCP` – see 3.

## 3. A gantry with its 3D model

Start from `EXAMPLE FILES/Machines/Template Gantry.3dm` or draw your own in Rhino:

1. **Units and origin.** Millimetres. The origin is the point the G-code counts from (X0 Y0 Z0),
   on the top of the bed – usually its front left corner. X to the right, Y to the back, Z up.
2. **Draw the machine in one pose**, any pose, e.g. the head in the middle of the bed. Meshes,
   surfaces, polysurfaces, extrusions or SubDs all work (blocks do not: explode them).
3. **Put every part on the layer of the axis it moves with:**

   | Layer | Moves with | Put on it |
   |---|---|---|
   | `Frame` | nothing | posts, rails of the frame, electrics, everything that stands still (any other layer counts as Frame) |
   | `Bed` | nothing (bed slinger: Y) | the bed plate and what holds it |
   | `Z` | Z | the gantry frame on the vertical axes, its rails for Y |
   | `Y` | Y and Z | the cross beam |
   | `X` | X, Y and Z | the head: carriage, extruder, hot end, nozzle (also `Head` or `Effector`) |
   | `TCP` | – | **one point** exactly at the nozzle tip in the pose you drew |

   Sublayers count by their last name (`Template Gantry::X` is `X`).
4. **Colours.** Every object keeps its object colour (or its layer colour); the model is drawn
   matte in these colours, like the robot. Edges sharper than 35 degrees are kept crisp.
5. Save it next to the `.machine` file with the same name (`Template Gantry.3dm`), or write
   `model = Template Gantry.3dm` into the file. An `.obj` with one group (`g X`, `g Y` ...) per layer
   works too.

**How it moves.** For the nozzle at the path point (x, y, z) and the TCP point at (x0, y0, z0):
Z moves by (0, 0, z - z0), Y by (0, y - y0, z - z0), X by (x - x0, y - y0, z - z0); Frame and Bed
stand. Nothing turns. On a delta only X moves; arms and carriages stay as drawn.

**Watch it.** Connect `Simulation` of `Machine G-code` to the first input of `Printer Simulation`
(one wire, as `Program` of `Robot Program` goes to `Robot Simulation`). Move `Pose` (0 = start,
1 = end, following the print time of the G-code) or click `Play`; `Film Length` sets how many
seconds one run takes on the screen. Instead of the `Simulation` wire you can connect a
`Machine` and a `Toolpath`.

**Collisions.** With `Check collisions` on, `Printer Simulation` checks (as LARGER.app does):

- the head (`X`) and the beam (`Y`; on a bed slinger `Z`) against the part printed so far and
  against the bed (top at Z 0),
- the head against the frame (each connected piece of `Frame` on its own; pieces the head
  touches in the pose you drew are taken as built onto it, e.g. a cable chain),
- leaving out the zone round the nozzle tip (two layers high, as wide as the nozzle there plus
  half a bead), where the nozzle sits on the beads by design.

What collides at the moment shown turns **red** (head, beam, frame pieces, a ball where it
touches). `Collisions` reports the check along the whole print (about 300 poses, plus both ends
of every travel move and the end of every layer) with the first move and suggestions. The check is
a sample check like the robot's: it can miss a collision between two checked poses.

Tips: give the head its real hull (hot end, fan duct, sensors); keep the model small
(a few 10 000 triangles); check that the TCP point is really at the nozzle tip – a head that dips
into the bed at every pose means it is not.

## 4. A robot (Robots library)

Robot arms come from the library of the
[Robots plug-in](https://github.com/visose/Robots) (no `.machine` file needed for the arm):

1. Put the robot library into `Documents/RobotSystems` (`Documents/Robots` and `~/Robots`, where the installers copy it, are searched as well): an `.xml` file (the arm: its axes,
   ranges, speeds) and a `.3dm` of the **same name** next to it with a layer
   `RobotArm.MANUFACTURER.MODEL` that holds seven meshes – the base and the six links, in the
   home pose of the arm (A2 -90, A3 90) – in that order, or on sublayers named `0` ... `6`.
2. `Robot`: `Library` = the path of the `.xml` (or its text), `Cell Name` = the name of the cell
   in it. The 3D model is found beside the `.xml`, in one of these library folders, or at
   `Geometry File`.
3. `Robot Tool`: TCP plane (origin at the nozzle tip, Z from the tip back into the tool), weight,
   and your extruder as a mesh at `Mesh`, drawn where it sits on the flange (the flange is world
   XY at the origin, as in Robots).
4. `Robot Cell` (+ `Cell Geometry` for the floor, fence and walls: your own cell as
   `Documents/LARGER/Cells/My cell.3dm`), then `Robot Program` → `Program` → `Robot Simulation`.

`Robot Simulation` plays it like `Printer Simulation` (same clock, `Play`, `Film Length`).
`Show cell` (off by default) draws the cell around the robot; the collision check always uses it,
and what collides is drawn red even when the cell is hidden.

A `.machine` file with `kind = robot` only says what the machine can print (everything); its
G-code holds positions only. The robot program comes from `Robot Program`.

---

## Checklist

- [ ] `name` and `kind` set, `bed` in mm from the front left corner
- [ ] start code homes the machine, sets absolute positions (`G90`) and relative extrusion (`M83`)
- [ ] extrusion factor checked with a test wall (`Material Factor`)
- [ ] model: layers `Frame`, `Bed`, `Z`, `Y`, `X`, one point on `TCP` at the nozzle tip
- [ ] `Printer Simulation` plays the whole print without red parts
- [ ] first print at reduced speed, hand on the stop button
