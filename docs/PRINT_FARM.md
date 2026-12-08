# Series, eject and print queue

Research of 2 December 2026 and what LARGER.slicer does with it. **[S]** = a source says so, **[I]** = our inference. No manufacturer publishes a push-off sequence: every eject macro below comes from the community or from farm software vendors.

## What is built

| Piece | Where | State |
|---|---|---|
| Several parts on one plate, one after the other, head and bar kept clear | `PlateSequence` (core), Rhino *LargerSlice* (box "one after the other"), Grasshopper 1 and 2 *Plate Sequence* | tested in Rhino 8 (P1S, A1) |
| Copies, scale, turn and arrange on the plate; printed together layer by layer; robots | `PlateLayout`, `PlateSequence` (Mode, Robot Tool), Grasshopper 1 and 2 *Plate Layout*, *Plate Sequence* | tested in Rhino 9 (`tests/PlateBench`); not printed yet |
| Eject block after the end code (cool down, push the part off) | `Eject` (core), Rhino *LargerSendToPrinter* (box in the window) | G-code checked; **not yet run on a printer** |
| Print queue over several printers (state per protocol, distribution, safety rules) | `PrintFarm`, `PrinterLink.Status` (core) | tested against simulated Moonraker, OctoPrint, PrusaLink (`tools/printfarm-test`); no window yet |

### One after the other

Parts keep the free circle round the nozzle apart, and only the last part may be taller than the bar over the nozzle (gantry beam, X rod). The values come from the printer profiles of Bambu Studio (installed with it, `profiles/BBL/machine/*.json`: `extruder_clearance_radius`, `extruder_clearance_height_to_rod`):

| Printer | Free circle | Bar over the nozzle |
|---|---|---|
| X1, X1 Carbon, X1E, P1S, P1P | 57 mm | 34 mm |
| A1, A1 mini, A2L | 57 mm | 25 mm |
| H2D, H2D Pro, H2C | 49 mm | 47.4 mm |
| H2S | 30 mm | 33 mm |
| H3C | 30 mm | 26 mm |
| P2S | 72 mm | 32.5 mm |
| X2D | 57 mm | 32.8 mm |

Other machines take `clearance radius` and `clearance height` from their `.machine` file; without them a careful guess is used and the report says so. On top, every order is run through the collision check of the machine (`GantryCollision`). That check samples the head surface about every 6 mm, so on thin desktop walls the rule above is what catches a crash.

### Together, layer by layer, and robots

| | One after the other | Together |
|---|---|---|
| Starts and stops | one per part | one per part and layer, at the part's own seam (where its layer changes anyway) |
| Vase mode | yes | no (it would stop on every turn) |
| Room between parts | gantry: the free circle round the head; robot: the width of its tool at the height of the finished part | room for skirt and brim (3 bead widths, at least 10 mm) |
| Tall parts | gantry: only the last above the bar over the nozzle; robot: any | any |
| Cooling | each part prints without a pause | each part waits for the round over the others |

A robot has no beam sweeping the plate. Between two parts it lifts above everything printed and comes down from above, so only its tool must pass the finished part. `PlateLayout.ToolRadius` measures the tool's 3D model: how far it reaches round the nozzle at each height above the tip. Low parts may stand close: the AE20 reaches 5 mm round the nozzle up to 20 mm above the tip, 92 mm at 100 mm and 107 mm at 300 mm. Arm, axes and cell are still checked with Robot Program.

Machines without `clearance radius` / `clearance height` in their file get both from their 3D model when it has layers X, Y and TCP: the bar height is the lowest point of the beam above the nozzle tip, the free circle the farthest point of the head below it (Ginger One: 77 mm, 187 mm).

Auto picks one after the other when that keeps everything clear (and always for vases), else together.

### Eject

Only for bed slingers (Bambu A1, A1 mini, Prusa MK4, other Marlin/Klipper bed slingers) and open gantries with a filament nozzle. Sequence:

1. Heaters off, part fan full.
2. Wait. Marlin, Prusa and Klipper wait with `M190 R28` until the bed has cooled to the release temperature. Bambu firmware has no documented wait for a falling temperature, so a fixed wait of 20 min is used, as in the published A1 macro.
3. Three strokes across the part: from behind it at Z 0.6 mm, 10 mm/s, past the front edge.

No eject block for:

- enclosed printers (X1, P1S, H2D, P2S, Core One …): the door would have to be open, or a plate changer used;
- pellet machines;
- robots, belts and deltas.

**Run it first while watching.** Use PLA on textured PEI, leave the front of the bed free, put a bin in front, and keep the purge line out of the push.

Sources:

- Bambu A1 push-off with a 20 min wait, Z 0.2, F500 and four strokes, plus warnings about stalled axes [S]: https://forum.bambulab.com/t/automatically-remove-prints-with-the-toolhead/54872
- P1S concept (door open, `M190 S25`, reduced motor current, untested) [S]: https://forum.bambulab.com/t/auto-eject-repeat-print-concept/72761
- Generic Klipper macro: `M190 S30`, push from the back at Z1, F2400; PLA and PEI only, no ABS/ASA/PETG [S]: https://www.3djake.com/info/guide/fully-automate-your-3d-printer-auto-ejection-queues-and-loops
- Release temperature 25–35 °C plus a timeout, tuned per plate [S]: https://smartin015.github.io/continuousprint/managed-bed-cooldown, https://help.simplyprint.io/en/article/autoprint-put-your-3d-printer-on-autopilot-1hssb9u
- Hardware instead of pushing: SwapMod, JobOx, AutoSwap, PlateCycler, FarmLoop, 3DQue and others [S]: https://help.simplyprint.io/en/article/autoprint-clearing-methods-every-way-to-clear-the-bed-607clg/

### Print queue

States per protocol, all mapped to Idle / Busy / Finished / Failed / Attention / Offline:

| Protocol | Read | States |
|---|---|---|
| Moonraker | `GET /printer/objects/query?print_stats&heater_bed&display_status` | `standby`, `printing`, `paused`, `complete`, `cancelled`, `error` [S] https://moonraker.readthedocs.io/en/stable/printer_objects/ |
| OctoPrint | `GET /api/printer` (state flags), `GET /api/job` (completion) | flags `printing`, `paused`, `error`, `ready` … [S] https://docs.octoprint.org/en/main/api/printer |
| PrusaLink | `GET /api/v1/status` (digest auth, user `maker`) | `IDLE`, `BUSY`, `PRINTING`, `PAUSED`, `FINISHED`, `STOPPED`, `ERROR`, `ATTENTION`, `READY` [S] https://raw.githubusercontent.com/prusa3d/Prusa-Link-Web/master/spec/openapi.yaml |
| Bambu LAN | MQTT TLS 8883, `device/<serial>/report` after `pushall` | `gcode_state` `IDLE`, `PREPARE`, `RUNNING`, `PAUSE`, `FINISH`, `FAILED`, plus `print_error` (community, not documented by Bambu) [S] https://github.com/Doridian/OpenBambuAPI/blob/main/mqtt.md |
| Creality, Elegoo, Bambu Connect | not read | confirm by hand |

Rules in `PrintFarm`:

- A job goes to the first printer that is idle, has a clear bed, is not held, and is of the job's machine.
- Copies of a job are spread over all fitting printers.
- After a failure or a pause the printer is held, and is never restarted on its own.
- A finished print counts as a clear bed only when the file ejected the part; otherwise someone confirms it.
- A print that was sent but never seen running within 3 minutes holds the printer.

This follows what SimplyPrint, Printago FabMatic and OctoPrint Continuous Print do [S]: https://printago.io/features/fabmatic, https://smartin015.github.io/continuousprint/gcode-scripting

**Bambu:**

- Since 2025, starting a print over LAN needs Developer Mode or Bambu Connect: https://wiki.bambulab.com/en/software/third-party-integration
- The printers allow only a few MQTT clients at a time. Too many clients give "421 too many connections", so each reading uses one short connection.
- On P1 printers, do not send `pushall` more than about every 5 minutes [S].

**Prusa:**

- The local API has no "set ready". After a finished print the bed has to be confirmed on the printer or in Prusa Connect [S]: https://help.prusa3d.com/article/lcd-menu-mk4-s-mk3-9-s_413171

### Not done yet

- A window for the queue (printers, jobs, "bed clear" and "release" buttons) in Rhino. The core and its test are ready.
- Eject on a real printer. Watch the first runs and tune the wait time, the push height and whether the part releases.
- Bambu state read over MQTT against a real printer. Only the parsing is tested.
- Fire safety for unattended series: smoke detector with a relay or smart plug, camera, and a limit on cycles [S]: https://forum.prusa3d.com/forum/english-forum-general-discussion-announcements-and-releases/fire-and-other-safety-hazards-what-is-the-risk-and-what-mitigations-have-users-implemented
