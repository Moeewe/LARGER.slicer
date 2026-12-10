# BOAT – 45 Degree Printing

A 5.8 m open boat printed on layers that lean 45 degrees, for a large pellet machine (robot or portal with the nozzle fixed at 45°). Bead 13 mm, layer 5 mm.

## Files

| File | What it is |
|---|---|
| `LARGERslicer - Boat 5.8 m (model).3dm` | Three solids: the hull (deck, bench and motor well in one), the aft seat and the steering console as inserts. It stands upright on its keel; the layers run from the transom to the bow. |
| `Keiltest/Keiltest 45 (model and path).3dm` | Wedge test: 9 small blocks, each with one underside that hangs, and their path. |
| `Keiltest/DXR_..._Keiltest45_....dxr` | The wedge test for the Weber DXR25 (KUKA KR120, AE20, PETG 230 °C, bed 80 °C, bead 5, layer 2). The blocks lie turned 180° on the bed: only so the arm reaches every point within its axis ranges. |
| `Keiltest/prediction.txt` | What the support check predicts for every block, and the robot check. |

## How a leaning layer is carried

On a 45° layer the nozzle steps sideways from layer to layer. Whether the bead hangs depends on how far it reaches over the layer below, and on the side: downhill (where the layers step out over the one below) is the critical one. How much gravity pulls a fresh bead down on such a layer is not known yet: the support check takes it as a factor from 0 (as flat layers) to 1 (straight down).

The wedge test settles that factor. Print it and look which blocks hold:

| Block | Underside | Holds at gravity 0 / 0.5 / 1 (prediction) |
|---|---|---|
| A5 … A30 | rises sideways 5 … 30° (as the boat's V-bottom next to the keel) | yes / yes / no |
| A45 | 45° | yes / yes / yes |
| B55 | against the print direction, 55° | no / no / no |
| B65 | 65° | no / no / no (just) |
| B75 | 75° | no / yes / yes |
| B85 | 85° | yes / yes / yes |

Row A tells whether the factor is 1, B75 whether it is 0, B65 where it lies between 0.5 and 1.

## Which way the boat stands

Checked with the support check, hanging area in cm² at gravity 0 / 0.5 / 1:

| Placement | 0 | 0.5 | 1 |
|---|---|---|---|
| upright, transom first | 61 | 6 237 | 34 216 |
| upright, across | 1 784 | 10 562 | 38 640 |
| upside down, transom first | 987 | 19 868 | 56 547 |
| upside down, across | 262 | 18 249 | 55 007 |

Upside down the gunwale stands on the bed, but the cockpit floor, the deck and the bench become ceilings. Upright, transom first, is the best way; what is left is the flat bottom next to the keel, and the wedge test shows whether it needs a steeper V.

## Modelled as a shell

A boat for this way of printing is a shell, not a solid. Printed with one wall a solid is hollow inside, and every opening that starts at an inner corner (the step from the cockpit floor up to the aft deck, the transom above the deck) begins over that hollow and hangs. So the hull, the floor, the aft deck and the bench are walls of 24 mm (two fused beads of 13 mm, parameter `shell`), and the space under the floor, under the aft deck and under the bench are three hollows kept apart. Joined, the floor would start at the foot of the deck's front wall over the hollow below: a corner that points against the print direction, so a whole edge starts in the air at once.

`BoatModel.cs` builds this shell; the 3dm in this folder is still the solid model until it is built again from it.

What else the boat taught, and what LARGER.app does with it:

| Found on the boat | Rule for the model | In LARGER.app |
|---|---|---|
| Hollow solid, openings hang | Shell with walls of two beads | The support card names the cause of every place that hangs and what helps |
| Inner skin drawn in the sections is thinner where the hull turns (round bow) | Offset along the surface, not in the section | Walls the offset lost are found again (exact offset) |
| A round of 35 mm on a 24 mm wall eats the wall at the gunwale | Rounds at most a fifth of the wall | |
| Hollows joined in an L: one corner points against the print direction | Keep hollows apart | Cause "a new piece starts in the air" |
| The transom's lower edge is nearly level: it starts a little above the bed, far sideways each layer | | Start ramps stand on the bed beside the part and rise to where it begins |

LARGER.app has the hull and the wedge test as demos (*Boat 5.8 m* on the Demo Portal 45, *Wedge test 45°* on the DXR25).

Source of the model and the checks: `tests/BoatBench` (`BoatModel.cs` parametric boat, `Loop.cs` optimisation loop, `KeilTest.cs` wedge test) and `LARGERslicer/Toolpaths/SupportCheck.cs`. Not printed yet.
