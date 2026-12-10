# Two ways to model a part for printing

**English** · [Deutsch](MODELLING.de.md)

## 1. Outer skin model (solid model)

The surface is the outer skin of the finished part. Close it at the top and bottom with `_Cap`: it becomes a closed solid. A slicer (Cura, Orca, LARGER) lays the walls inside it by itself; you only say how many walls and which bead width. The toolpath therefore does not lie on your surface but half a bead width further in.
From the distance between the surfaces you can read roughly the wall thickness.
In LARGER: `Slice` → `Walls` → `Continuous Path`.

## 2. Centre surface model

The surface is the middle of the printed bead: half a bead width of material lies on either side of it. The surface stays open (no `_Cap`, no solid). The path comes straight from it: cut the surface, and the section curve is the toolpath.
The surfaces lie as close together as the beads will lie side by side later.
This model is better for turning it straight into G-code or robot paths and for structural analysis, because the material sits symmetrically to the surface.
In LARGER: `Slice` → **`Model Check`** → `Walls` (one wall, centred) → `Continuous Path`.

## Questions students ask

- **Two walls?** In the centre surface model, yes: offset the surface by 0.8 to 0.9 bead widths (centre to centre), always along the normal of the surface at that place, and join the ends so it stays one line. At 0.8 to 0.9 the two beads fuse a little; from two bead widths on they stay separate.
- **Order?** The order is not in the geometry. The slicer or the path generation sets it (per layer inside first, then outside, or one continuous spiral). The model only says where material goes, not when. The `Seam` sets where the spiral or the step to the next layer starts.
- **Closed?** The outer skin model must be a closed solid. The centre surface model stays open at the top and bottom (it may be closed). To test it, `_Cap` it anyway: if a closed body comes out, it is ready to print. Model with a bead width of 5, 6 or 7 mm and 2 mm layers.

**Which one to take:** for the robot, the centre surface model. You see in Rhino exactly where the nozzle runs, and you can work non-planar too. The outer skin model is worth it only when the part goes into a normal slicer and the walls do not matter to you.

## Continuous Toolpath Model with self-support

For the robot (Weber DXR, pellets) the centre surface should be one **Continuous Toolpath Model**: the path snakes through the model as one never-ending line that rises steadily, with half a bead width (2.5 mm at a 5 mm bead) of room to the next surface on either side. Inner walls are folds of that one line (in and back out, or a triangle in a corner), never T-joints, crossings or holes.

`Model Check` reads the layers of `Slice` and says, with the places (X Y Z) and what to change:

| Finding | What it means | What to do |
|---|---|---|
| surfaces cross (X) | two surfaces cross: the bead crosses itself in every layer | let one end a bead width before the other, or draw both as one line that turns there |
| a surface ends on another (T) | an open end lies within 0.4 bead widths of another surface | end it at least half a bead width before the other, or let it turn into the other as one line |
| surfaces too close | closer than 0.8 bead widths, centre to centre: the beads lie on each other | 0.8 to 0.9 bead widths apart for two beads that fuse, at least 2 bead widths for separate ones (offset along the normal), or one surface |
| more than one piece in a layer | the nozzle travels and starts again | connect the surfaces into one path |
| small hole | the bead stops and starts at the hole in every layer | close it in the model, or `Close Holes`: the curves bridge it with a dent of 0.4 bead widths to drill at afterwards |

The red points in the viewport show the places; the outputs `Crossings`, `T-Joints`, `Too Close`, `Pieces` and `Holes` give them as points. The same rules run in the LARGER app (its `MODEL:` notes).

## 3. Cavities and shells, without mid-surfaces

In parts curved in both directions it is close to impossible to model mid-surfaces or wall offsets cleanly: offsets fold, cut themselves or flip at tight radii. You do not have to. **Model the outside only**, as a closed body (outer skin model). Walls, cavities and roofs are made in the slicer, layer by layer in 2D, and a 2D offset of a section is always clean, however strongly the part is curved.

In LARGER: `Slice` → **`Cavities`** → `Walls` → `Continuous Path`.

- **Your own cavities:** put any rough closed bodies into the part (sphere, blob, SubD, box) and connect them to `Cavities`. They may poke out of the part: they are cut back to the **minimum wall**, to the side, above and below.
- **Let the cavities be drawn:** `Cavity Rooms` puts a grid of rooms into the part (or rooms along curves, at points, channels along curves). The rooms stand so that exactly one rib of two fused beads stays between two of them. Shape *Diamond* or *Drop* carries its own roof.
- **A shell only:** set **Max Wall** on `Cavities` (for example 20 mm) and connect no body. Everything thicker is hollowed out: an even shell from any shape. Together with rooms, Max Wall makes sure no thick material is left; then 3 walls in `Walls` are enough and no infill is needed.
- **Self-supporting:** a ceiling that closes faster than the overhang allows (45°, at most half a bead width per layer) is raised into a pointed roof. Where the minimum wall does not let it, the cavity is filled from below. No layer is printed into the air.
- **Foot and lid:** the minimum wall holds downwards and upwards as well; those layers are full. Fill them with `Bottom Fill` (Bottom Layers and Top Layers = minimum wall / layer height, 5 for 9.25 mm and 2 mm).
- Look at the `Cavities` output of `Cavities`: it shows the cavities as they are cut, with their roofs.

Example: **Quick Start → Example 12** places the whole chain with a curved stool on the canvas.

## From separate surfaces to one model: `Continuous Model`

Draw the skin and the inner walls (ribs) as single centre surfaces, each rib up to the skin (or through it) or up to another rib. `Continuous Model` turns every rib into a fold of the skin: two surfaces 0.8 to 0.9 bead widths apart (`Fold`) that run into the part and turn back at the free end. The line then runs along the skin, into each rib, around its end and back, in every layer. Ribs on ribs become branched folds; crossing ribs are split into two folds; a rib from skin to skin, or a ring of ribs (a cell), would cut the part in two, so one end is pulled back by `End Gap`. Info says whether every layer is one line; `Section` shows one. Then `Slice` → `Model Check` → `Walls` (one wall, centred) → `Continuous Path`.

To put a second skin beside a surface, or a wall face at a fixed distance, use `Offset Along Normals`: it moves the surface square to itself, along its normals.

## From the print path back to mid surfaces: `Mid Surfaces`

The other way round: `Mid Surfaces` takes the finished print path (`Continuous Path`) and gives back the mid surfaces of its walls and infill webs as smooth NURBS, one per wall piece between corners and web joints and one per web, u along the bead, v over the layers. Each comes with its thickness from the bead width (`Thickness From`: the bead width, the same volume with round sides, or the narrowest place where two layers meet). `Joints` are the common edges, `Touch A`/`Touch B` the places where two walls lie against each other. Use them for a structural calculation of the printed part (FE or shell analysis: surfaces + thickness), a section drawing, or a light model. `Print Plane` and `Use Plane` turn the part from the bed into the position in which it is used. Dense infill and lines that come and go from layer to layer are left out; Info says how much of the path is in the model.
