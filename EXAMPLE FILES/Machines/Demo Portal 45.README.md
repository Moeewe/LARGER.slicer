# Demo Portal 45: a large pellet portal with its nozzle fixed at 45 degrees

A demo machine to try large parts on leaning layers (the 5.8 m boat, `EXAMPLE FILES/03 - BOAT - 45 Degree Printing`)
in the Grasshopper plug-in (Machine, Machine G-code, Printer Simulation) and in LARGER.app (built in as *Demo Portal 45*).
Drawn after photos of a portal in a hall; **all sizes are estimates**. It is not that machine and has no real controller.

Made by `tools/portal45_model.csx` (run it in Rhino's script editor): writes `Demo Portal 45.3dm` and
`Demo_Portal_45.obj` + `.mtl` (LARGER.app: `assets/DemoPortal45.obj`). Meshes only, millimetres, about 14,800 triangles,
one mesh per colour per layer, the colour as the object colour.

## Coordinates

- **Origin**: the front-left corner of the 4500 x 10000 mm print floor, on the floor (bed top Z 0). The G-code counts from here.
- X to the right (along the beam), Y along the rails, Z up.
- Drawn with the nozzle tip at (2250, 1500, 1000).
- Build height 2800 mm: above it the hopper meets the gusset plates under the top beam.
- The nozzle is flat at the bottom. At 45 degrees, the low edge of its face lies 8.5 mm below the tip. It sits inside
  the nozzle zone, which the collision check leaves out.

## Layers (moving groups)

| Layer   | Moves with  | What is on it |
|---------|-------------|---------------|
| `Frame` | nothing     | floor rails with end stops, cable trays |
| `Bed`   | nothing     | the print floor |
| `Z`     | Y           | the portal: two double towers on their carriages, blue gusset plates, top cross beam, dryers on top |
| `Y`     | Y and Z     | the print beam (truss) with its end carriages riding up the towers, the rails of the head |
| `X`     | X, Y and Z  | the head: a flat nozzle with an air ring, a barrel with brass heater bands, the feed housing, gearbox and motor, a hopper on +X, and the carriage with its runner blocks; all tilted 45 degrees about X |
| `TCP`   | (X, Y, Z)   | one point: the nozzle tip |

## How it moves

`axes = X head, Y gantry, Z beam`: the portal travels on its floor rails in Y, the print beam rides up the towers in Z,
and the head runs along the beam in X. `nozzle angle = 45`: the tool axis is Z turned by 45 degrees about X, (0, -0.707, 0.707).
This is the normal of the layers that Slice makes with `Angle 45` and the Plane unturned.

## Checked (09.12.2026, Rhino 8, build of this branch)

- The groups do not clash at the corners of the build volume (only the runner blocks touch their rails, as they should).
- The boat (2075 x 5799 x 1092 mm, upright, bow towards +Y) was sliced at Angle 45 with a 15 mm bead, 6 mm layers and 2 walls.
  - Result: 702 layers, 641,000 points.
  - The path normals lie on the tool axis (0 degrees).
  - Machine G-code's path check: no errors, no warnings.
  - The same boat sliced flat: UNUSUAL, as it should be.
- Printer Simulation's collision check along the whole path: no collision.
  - Checked: the head and the beam against the printed part and the bed, and the head against the frame.
  - 2133 poses, plus places between the points of long moves.
