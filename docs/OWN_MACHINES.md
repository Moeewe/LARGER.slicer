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

The templates lie in `EXAMPLE FILES/Machines/`: `Template Gantry.machine` + `Template Gantry.3dm`
(a 300 x 300 mm filament gantry with frame, bed, Z rails, beam and head), `Template Bed Slinger.machine`,
`Template Pellet Gantry.machine` (a 1 m pellet printer like the Ginger One, extrusion as a volume),
`Template Robot Cell.machine` (see 4) and the tools `Template Tool.tool` and `AE20 Extruder.tool`.
There is no template yet for `delta`, `belt 45` or a CNC mill.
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
| `axes` | `X head, Y beam, Z bed` | Gantry and bed slinger: which part each axis moves: `head`, `beam`, `bed` or `gantry` (the frame that carries the beam up). `X head, Y beam, Z bed` = CoreXY box, the bed goes down (Bambu X1, P1, H2); `X head, Y bed, Z gantry` = bed slinger (Bambu A1); `X head, Y beam, Z gantry` = the bed stands, the frame with the beam rides up (Voron 2.4); `X beam, Y head, Z gantry` = the same with the beam along Y, travelling in X (Ginger One). `X head, Y gantry, Z beam` = a portal on floor rails: the whole portal travels in Y, the print beam rides up it in Z, the head runs along it in X (Demo Portal 45; `X gantry, Y head, Z beam` with the rails along X). Printer Simulation, the collision check and Plate Sequence move the model by it; without a 3D model Printer Simulation shows a stand-in of boxes. Default: what the kind does (`bedslinger`: `X head, Y bed, Z gantry`; `gantry`: `X head, Y beam, Z gantry`) |
| `nozzle angle` | `45` | Gantry with a nozzle fixed at an angle: degrees from vertical, 0 to under 90. The nozzle leans towards -Y, as Slice leans its layers with `Angle` (Plane unturned). Machine G-code then expects layers that lean by the same angle and gives UNUSUAL for flat, non-planar or other angles; the collision check measures the zone round the tip along the leaning nozzle. Default 0 (vertical). A nozzle whose **face** is bevelled (the nozzle stays vertical) is set with `nozzle tip`; both add up |
| `nozzle tip` | `45` | The nozzle the machine carries as standard has a **bevelled face**: degrees from a square end, 0 to under 90. The nozzle itself stays as the machine holds it (vertical on a gantry), only its face is slanted, so a gantry prints angled layers without a robot. Machine G-code then expects layers that lean by this angle (Slice `Angle` the same) and gives UNUSUAL for others; the collision zone still runs along the nozzle body. An Installed Nozzle chosen in Print Settings ("... bevelled 30 degrees", or a square one) wins. On a robot it gives a warning (Robot Program does not yet turn the tool back by the bevel). Default 0 |
| `nozzle tip direction` | `-Y` | Where the bevelled face looks: `-Y` (default), `+X`, `+Y`, `-X`, or degrees about Z from -Y, counter-clockwise seen from above (`90` = `+X`). Slice leans its layers towards -Y; for another direction turn its Plane by this angle about Z. The warning says the Angle and the turn to slice with |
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
| `extruder lag` | `0.3` | s: how far the flow lags behind the screw (pellet extruders). Used when Print Tuning sets no Extruder Lag; stops and starts are planned with it. 0 = none |
| `screw pull` | `200` | mm³: what the screw turns back at every stop and pushes forward again before the next bead. 0 = none |
| `max screw pull` | `200` | mm³: the most a Screw Pull may be on this machine. 0 = two bead widths of bead |
| `clearance radius` | `35` | mm: parts printed one after the other (Plate Sequence): the free circle round the nozzle that no other part may reach. 0 = known values or a careful guess |
| `clearance height` | `25` | mm: the height from the nozzle tip to the lowest moving bar (beam, X rod), for Plate Sequence. 0 = known values or a careful guess |
| `head` | `1 30 10 25` | The print head as Non-Planar Check sees it: tip radius, cone half angle (degrees), cone length, head radius |
| `max volume rate` | `21` | mm³/s the hotend melts at most. Machine G-code slows the moves that would ask for more (as Max Volume Rate of Continuous Path; the lower of the two counts) |
| `first layer min` | `1.8` | mm: the lowest first layer this machine takes; Path Check warns below it (pellet heads drag over the bed closer). 0 or left out = no limit (`min first layer` is read too) |
| `extrusion unit` | `mm3` | The unit shown next to E in reports. Left out: `mm filament` with a filament diameter, else `E` |
| `built-in model` | `GingerOne` | A 3D model that comes with the plug-in, drawn when `model` is empty. Today only `GingerOne` |
| `thumbnail` | `no` | `no` = no picture of the print in the file head (for firmware that shows none, as Marlin on the Ginger). Default yes |
| `nozzles` | `0.2 0.4 0.6 0.8` | mm: the nozzles the machine takes. Machine G-code stops a bead it cannot lay (a 5 mm pellet bead on a desktop printer: choose a Nozzle Preset) |
| `keep free` | `0 0 18 28` | A rectangle X0 Y0 X1 Y1 of the bed the path must stay out of (repeat the line for more); a warning names the points inside |
| `note` | `Load the filament first.` | Shown in the info of Machine and as a remark of Machine G-code |

**Keys of LARGER.app.** `elephant foot`, `elephant foot layers`, `stop time` and `tools` are read by the app. The plug-in reads
them without an error, keeps them and writes them back unchanged, so one file serves both; it does not act on them.
**A key nobody knows is an error** in both (`unknown key 'retrakt'`): a typo must not quietly leave a machine without its
retraction. Your own values go in `set <name> = …`.

| Block | Written |
|---|---|
| `[start]` | before the print |
| `[start short]` | a short start for Short Start on Machine: heat, home, load, purge line; no levelling, wiping or checks. Empty = the machine has none |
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
| `gantry` + `nozzle angle = 45` | UNUSUAL | UNUSUAL | only at its nozzle angle (layers lean, the nozzle does not turn) | as its `axes` say (Demo Portal 45: the portal in Y, the beam in Y and Z, the head in X, Y and Z) |
| `gantry` + `nozzle tip = 45` or Installed Nozzle "bevelled 45 degrees" | UNUSUAL | UNUSUAL | only at the bevel angle (layers lean, the head stays vertical) | as its `axes` say |
| `belt 45` | yes, at the belt angle | **no** | only at its belt angle | as a gantry |
| `robot` | yes | yes | yes | not by Printer Simulation: use the Robot tab (see 4) |

`Machine G-code` checks every layer of the path: a layer in one tilted plane needs a tilting tool,
a curved layer can be printed with a vertical nozzle. What goes beyond what the machine usually prints is a
**warning** ("UNUSUAL on Template Gantry [Gantry (X, Y, Z)]: 12 layer(s) lean up to 45 degrees ... take extra care"):
nothing is impossible, but look closely in `Printer Simulation` before you run it. Non-planar layers on a gantry get a
grey remark (allowed, worth knowing): check the head against the part in `Printer Simulation`.

---

## Built-in desktop printers: Bambu Lab

For printing a large part scaled down on a desktop printer (0.4, 0.6 or 0.8 mm nozzle, flat or gently
non-planar), `Machine` lists **Bambu Lab · P1S, P1P, X1 Carbon / X1E, A1, A1 mini, P2S, H2S, A2L**, and the
multi-nozzle printers on one nozzle (**H2D, H2D Pro, H2C, X2D, H3C, P3C**, see below). They are
`.machine` files inside the plug-in (`LARGERslicer/Resources/Machines`, read like your own files;
since 2.0.21 the Ginger One (Marlin and Klipper), the plain G-code machine and the Weber DXR25 cell too;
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
file (error 07FF-2000-0002-0004): unplug the AMS. None of the files has run on a printer yet: stay
at the printer for the first layer of the first print.

**Multi-nozzle printers on one nozzle** (H2D, H2D Pro, H2C, X2D, H3C, P3C). Nobody has published
start code for them outside Bambu Studio, so their files are Bambu Studio's own templates (2026),
filled in the way Bambu Studio fills them for a print with one filament (filament 0, hotend -1; the
nozzle by `filament_map`: physical nozzle 0 = right, 1 = left). The nozzle offset calibration is
left off (the printer uses its stored offsets), so the second nozzle only gets its standby heat.

| | prints with | reaches | kept free |
|---|---|---|---|
| H2D, H2D Pro (350 × 320 × 325) | right (main) nozzle | X 25 to 350 | X 0 to 25, load line X 248 to 292 |
| H2C (330 × 320 × 325) | the fixed left nozzle; the Vortek hotends stay in the rack | X 0 to 325 | X 325 to 330, load line |
| X2D (256 × 256 × 261) | left main nozzle (direct drive); the Bowden nozzle stays cold | the whole bed | load line X 98 to 142 |
| H3C (330 × 320 × 325), P3C (256 × 256 × 260) | the hotend the printer takes for filament 0; no change during the print | the whole bed | load line |

Open, to try on the printer: whether these printers start a plain `.gcode` at all (every other tool
found wraps it in a `.gcode.3mf`; an X2D cancels a 3MF whose slice info is incomplete), which nozzle
gets filament 0 without the mapping of the print dialog, and on H3C/P3C which hotend is used. The
files carry the Bambu model ids (`set bambu model`, `set bambu printer`, `set filament map`, `set nozzle
count`). To get a `.gcode.3mf` instead of a plain file, set `AMS Slot` 5 on `Machine`: the package then
names the printing nozzle (`filament_maps` 2 = right for the H2D, 1 = left) and lists both nozzles of the
two-nozzle printers, as Bambu Studio does. It has no object and layer lists in its slice info, which an
X2D is reported to need.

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
   | `Bed` | the axes that `axes` gives to `bed` (a bed slinger: Y; a CoreXY box: Z), else nothing | the bed plate and what holds it |
   | `Z` | Z, when `axes` says `Z gantry` | the gantry frame on the vertical axes, the rails of the beam; a bed slinger: the X arm |
   | `Y` | its axis (`beam`) and Z with the gantry | the beam that carries the head (on a bed slinger without a beam: goes with the bed) |
   | `X` | every axis the bed does not make | the head: carriage, extruder, hot end, nozzle (also `Head` or `Effector`) |
   | `TCP` | – | **one point** exactly at the nozzle tip in the pose you drew |

   Sublayers count by their last name (`Template Gantry::X` is `X`).
4. **Colours.** Every object keeps its object colour (or its layer colour); the model is drawn
   matte in these colours, like the robot. Edges sharper than 35 degrees are kept crisp.
5. Save it next to the `.machine` file with the same name (`Template Gantry.3dm`), or write
   `model = Template Gantry.3dm` into the file. An `.obj` with one group (`g X`, `g Y` ...) per layer
   works too.

**How it moves.** For the nozzle at the path point (x, y, z) and the TCP point at (x0, y0, z0):
With the default axes (`X head, Y beam, Z gantry`) Z moves by (0, 0, z - z0), Y by (0, y - y0, z - z0), X by (x - x0, y - y0, z - z0); with `X beam, Y head` the beam (Y) moves by (x - x0, 0, z - z0) instead; Frame and Bed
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

### The whole cell in one file

Instead of wiring `Robot`, `Cell Geometry`, `External Axis` and `Robot Cell`, a `.machine` file with
`kind = robot` can hold the cell. Connect its path (or its name in `Documents/LARGER/Machines`, or
`Machine` with it chosen) to the **Machine** input of `Robot Cell`. Template:
`EXAMPLE FILES/Machines/Template Robot Cell.machine`. Built in: **Weber DXR25 (FH Muenster)** (KR120 R2700-2,
cell FH Muenster, AE20, factor 1.0): give its name at Machine, or choose it in `Machine`.

The extrusion keys of the file (`extrusion factor`, `section`, `extrusion unit`, `extruder lag`, `screw pull` ...)
go with the cell to `Robot Program`: it writes the XE values with them, as `Machine G-code` takes the profile of
its machine. Robot Program's report says so when the toolpath carries another profile.

| Key | Example | Meaning |
|---|---|---|
| `arm` | `FH Muenster MSA.xml : KR120_R2700_2` | The arm from a library file of the Robots plug-in, `: name of its cell` if it has several. Looked for next to the `.machine` file, then in the library folders. Or a built-in KUKA arm by name: `KR120_R2700_2`, `KR6-R900`, `KR10-R1100`, `KR150-2`. No line = KUKA KR120 R2700-2 (built in) |
| `arm model` | `FH Muenster MSA.3dm` | Its 3D model, if it is not the `.3dm` of the same name next to the `.xml` |
| `cell` | `My cell.3dm` or `FH Muenster` | The cell around the robot: a `.3dm` with the layers of `Cell Geometry` (Bed, Robot Base, Work Base, Floor, Fence ...), or the name of a cell in its list. Gives the bodies of the collision check, where the robot stands and the work base |
| `base` | `0 0 0 0 0 0` | Where the robot foot stands: x y z in mm, then KUKA A B C in degrees. Wins over the cell's Robot Base |
| `work base` | `1500 0 800 0 0 0` | The frame the program counts from ($BASE). Wins over the cell's Work Base |
| `base name` | `Bed` | Name of the work base in the report |
| `mounted` | `floor`, `ceiling` or `wall` | How the foot is mounted, on top of `base`. `wall`: the arm sticks out from the wall along its front, the front points down |
| `base turn` | `90` | The foot turned about the vertical, in degrees: where the robot's front (its X) points. 0 = +X, 90 = +Y |
| `base tilt` | `15` | The foot tipped forward, in degrees (front down) |
| `home` | `0 -90 90 0 0 0` | The home position: six axis angles A1 ... A6 in degrees, as on the pendant (KUKA HOME). The print starts in the pose nearest to it, and the KRL program drives there first and last |
| `start config` | `wrist` | How the arm starts, as the flags of the Robots plug-in: `none`, `shoulder` (A1 turned round, the arm reaches over its back), `elbow` (elbow down), `wrist` (A5 negative), several with spaces, or `0` ... `7`. Empty = free |
| `tool` | `AE20 Extruder` | A `.tool` file (see below), next to the `.machine` file or in `Documents/LARGER/Tools` |
| `axis E2` | `rail dir 1 0 0 range 0 6000 speed 1000` | A rail: the way the robot moves, range in mm, speed in mm/s; optional `offset`, `smoothing`, `size`. The name after `axis` is the axis of your controller that drives it (KUKA `E1` ... `E6`) |
| `axis E3` | `turntable at 2000 0 700 range -360 360 speed 90 coupled` | A turntable: centre, optional `up x y z` (its axis), range in degrees, speed in degrees/s; optional `endless`, `coupled`, `machine 2`, `offset`, `smoothing`, `size` |
| `controller axis E1` | `AE20 extruder screw` | An axis of the controller that something else already drives. No rail or turntable may take it: Robot Cell stops with an error. On the Weber DXR25 (KUKA KRC5) `E1` drives the screw of the AE20 |

LARGER never assumes which controller axis drives a rail or turntable. On many cells `E1` is already the
extruder, so a rail that silently took `E1` would turn the screw. A rail or turntable without a name (empty
`Name` on `External Axis`) can be shown and simulated, but `Robot Program` writes no KRL program for it and
says which axis is missing. Two axes with the same name, or one on a `controller axis`, stop `Robot Cell`.

Every key is optional; what is missing is taken as `Robot Cell` takes it without the file, and
`Info` says where each part came from. `Info` also says in words where the robot's front and top point,
the same place as a `base = x y z a b c` line you can copy, and, with `home`, where the tool tip is at home.

#### Setting up a robot so it fits, step by step

The angles of a robot are the part that goes wrong most often (UR and KUKA alike). Set them once,
in this order, and compare with the real robot after each step:

`Robot Cell` draws what you set, so you see it at once in Rhino: the arm with its tool at home
(see-through; at `home` of the file, else A2 -90, A3 90), an axis cross at the robot's foot and a
smaller one at the work base (X red, Y green, Z blue, as in Rhino), an arrow from the tool tip the way
the tool points, and the cell around it. Without a 3D model of the arm it is a line through its joints.
A UR is drawn at its start pose. Turn the preview of `Robot Cell` off to see only `Robot Simulation`.

1. **Where it stands.** `base = x y z` (mm, in your Rhino model). Leave out the angles.
2. **How it stands.** Only if it is not upright on the floor facing +X: `mounted = ceiling` or `wall`,
   `base turn` (where its front points), `base tilt`. Check `Info`: "The robot's front (X) points …,
   its top (Z) points …" must match the cell. (Angles in KUKA A B C on `base` do the same; use one way only.)
3. **Its home.** `home` = the axis angles of HOME on the pendant (KUKA: usually `0 -90 90 0 0 0`).
4. **The tool.** `tool = …` (a `.tool` file, see below). Then drive the robot to HOME on the pendant
   with this tool and base 0 and read the position: `Info` (line "Home: …") must show the same
   X Y Z and the same direction of the tool. If not, the TCP of the tool is turned or mirrored.
5. **The start configuration.** Only if the robot should start in another configuration than it does now.
   `Robot Program` says in its report which configuration the print starts in. The FH Muenster DXR runs as it is,
   without `home` and `start config`.

The values of the FH Muenster KUKA as they were set in the Robots plug-in before LARGER.slicer had its
own robot part (`EXAMPLE FILES/99 - ARCHIVE/LARGERslicer Weber Robot and Ginger V1 (Robots plug-in).gh`):
robot foot at `651.5 -1448 211.107`, upright, not turned; tool AE20 with TCP `-460 3 108` as a YZ plane
(`tcp = -460 3 108 90 0 90`), 46 kg, centre of mass `-61 -28 113`; configuration `Wrist` (4); target
planes not turned. The DXR runs without `home` and `start config`; the DXR lines carry X Y Z A B C only, so
the controller picks the configuration itself. Whatever is connected to `Robot`, `Tool`, `Environment` or
`External Axes`, and a `Work Base` other than World XY, wins over the file.

### The tool as a file

A tool that is used on several cells is a small text file, `Documents/LARGER/Tools/My Extruder.tool`
(or next to the `.machine` file that names it). Connect its name or path to **File** of `Robot Tool`,
or name it in the cell with `tool = My Extruder`. Templates: `EXAMPLE FILES/Machines/Template Tool.tool`
and `AE20 Extruder.tool` (the values of the AE20 Preset).

| Key | Example | Meaning |
|---|---|---|
| `name` | `AE20_Extruder` | Name of the tool (required) |
| `kind` | `extruder` | `extruder`, `spindle`, `pen`, `knife`, `camera` or `other` |
| `weight` | `46` | kg |
| `centroid` | `-61 -28 113` | Centre of mass from the flange, mm |
| `tcp` | `-460 3 108 90 0 90` | The tip from the flange: x y z in mm, then KUKA A B C in degrees of the TCP frame (Z from the tip back into the tool, as in the Robots plug-in). Only x y z = a straight tool |
| `model` | `My Extruder.3dm` | The tool drawn on the flange (flange = world XY at the origin, the tool along +Z): layer `Tool` (or every layer), one point on layer `TCP` at the tip. A name without a file = a model that comes with the plug-in (`AE20_Extruder`) |
| `note` | | Shown in Info |
| `[start]`, `[on]`, `[off]` | URScript | Universal Robots: before the print, extruder on, extruder off |

Without `tcp` the point on layer `TCP` of the model is the tip of a straight tool. With both, they must
lie within 0.5 mm of each other, or `Robot Tool` warns: the model would be drawn and checked somewhere
else than the robot moves the tip to. A connected Name, TCP, Weight, Centroid or Mesh wins over the file.

A `.machine` file with `kind = robot` says what the machine can print (everything); its
G-code holds positions only. The robot program comes from `Robot Program`.

---

## Checklist

- [ ] `name` and `kind` set, `bed` in mm from the front left corner
- [ ] start code homes the machine, sets absolute positions (`G90`) and relative extrusion (`M83`)
- [ ] extrusion factor checked with a test wall (`Material Factor`)
- [ ] model: layers `Frame`, `Bed`, `Z`, `Y`, `X`, one point on `TCP` at the nozzle tip
- [ ] `Printer Simulation` plays the whole print without red parts
- [ ] first print at reduced speed, hand on the stop button
