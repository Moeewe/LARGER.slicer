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
