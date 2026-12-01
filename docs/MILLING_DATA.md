# Cutting data for milling (Zünd G3 L-2500)

**English** · [Deutsch](MILLING_DATA.de.md)

How fast a cutter turns and moves, how deep one level goes and how far the paths lie apart depends on the
material and on the cutter. LARGER.slicer keeps these values as **data files** (`.mill`), not in the code
(rule G-04, as the machines in `.machine` files). The values that come with the plug-in are the router table
of the Zünd G3 L-2500 (1 kW router RM-A) at the FH Münster, December 2026.

## What uses them

- `CNC - Plate` → **Material** chooses the table: 0 foam (XPS, EPS), 1 PU board, 2 MDF, 3 plywood/softwood,
  4 hardwood, 5 HDF, 6 acrylic (PMMA), then your own.
- `CNC - Rough and Finish` and `CNC - Easy Mill` fill in for each cutter, from its line in the table:
  spindle speed (`XX150`), feed (`VS`, written in cm/s as the Zünd counts: 62.5 mm/s = `VS6.25`), plunge
  (`VW` going down), the finishing feed of the finishing passes, **Step Down** (how deep one level goes) and,
  for the roughing cutter, **Stepover** (how much it takes at the side).
- The levels (passes) of roughing and cutting out are laid out evenly from the plate down, none deeper than
  Step Down: 20 mm of MDF cut out with the R206-A (2.2 mm per level) = 10 levels of 2 mm.
- **Depth per pass** (`[depth per pass]`): no level goes deeper than the cutter can go in one pass (as long as
  its cutting edge): 2 mm → 5 mm, 3 mm → 11 mm, 4 mm → 14 mm, 6 mm → 22 mm. A diameter between two lines takes
  the smaller one (5 mm → 14 mm). Within it, Step Down of the material decides: a 45 mm block taken down by 40 mm
  in MDF gets 18 levels of 2.16 mm, in foam 3 levels of 12.95 mm.
- **Reach** (`[reach]`): how deep the cutter goes into the plate at all, level after level, before the holder or
  the suction bell is in the way. Every cutter has to be able to cut a part out, so the built-in reach is 50 mm
  (the thickest plate of `CNC - Plate`) for 2, 3, 4 and 6 mm. Deeper than its cutting edge the cutter goes level by
  level; the report then says how far it must stick out of the holder (cut + 3.3 mm for the suction bell). Not yet
  measured at the machine: if a cutter sticks out less, lower its line (`CNC - Cutting Data` → Copy, then the
  `[reach]` lines of the depth file). A cut deeper than the reach is refused with a message.
- **Cutting out with a thin cutter**: the 2, 3 and 4 mm cutters sit on a 6 mm shank. Deeper than their cutting
  edge the shank would rub in a slot one cutter wide, so the slot is first widened outwards, into the waste, to the
  shank + 1 mm (7 mm), down to where the shank goes. Measured on a 45 mm MDF plate: R206-A 21 levels of 2.14 mm,
  no widening; R204-A 1 extra loop, 30 levels of 1.5 mm; R202-A 4 extra loops, 57 levels of 0.79 mm (about 2 hours).
- `CNC - Cutting Data` shows the table of a material, the depth per pass, and what a connected cutter gets.
- The Info of `CNC - Rough and Finish` says for each cutter which line it took and every value it took.

- `CNC - Own Path` uses them as well for paths of your own: feed, plunge, RPM and the levels of a curve with a
  Depth, unless the curve has its own Feed or Point Feeds.

## Which line a cutter takes

1. The line that names it (`R208-A/R133-A` is for both).
2. Otherwise the **flat** line of its diameter. A **ball cutter** takes the flat line of its diameter with
   Step Down x `ball depth` (0.5: "keep the depth low", as the table says).
3. No line: its own feed and RPM; Step Down = `step share` x diameter.

A range (`50-75`) is used at its middle.

## Setting a value yourself (wins over the table)

- `CNC - Cutter`: **Feed**, **Step Down**, **Stepover** (0 = from the table). An own cutter (Cutter 6 or 7)
  keeps its own **Spindle Speed**.
- A saved cutter (`Documents/LARGER/Cutters/*.cutter`): `feed`, `spindle speed`, `plunge`, `finish feed`,
  `step down`, `stepover` - 0 = from the table, any other number wins.
- `Step Down` deeper than the depth per pass stops the job with a message; a table value that is too deep
  is cut to the depth per pass (a remark says so).

## Changing or adding values

Your own `.mill` files lie in **Documents/LARGER/Milling**. `CNC - Cutting Data` → **Copy** copies the
built-in file of a material (and the depth per pass) there; open it with any text editor.

- A file with the `name` of a built-in material **replaces** it (keep `number` so old files keep their choice).
- A new `name` **adds** a material; it comes after the built-in ones in the list of `CNC - Plate`.
- A `[depth per pass]` block replaces the lines of the same diameter; a cutter name (`R219-A = 40`) wins over
  its diameter.

A material file:

```
name = MDF
number = 2                 # its place in the list of CNC - Plate
machine = Zünd G3 L-2500
source = where the values come from
step share = 0.5           # cutters not in the table: one level = this x the diameter
ball depth = 0.5           # ball cutters: the flat line of their diameter, step down x this
note = shown in the Info

[cutters]
# cutter          shape  diameter  rpm    feed    step down  stepover  plunge  finish
R206-A/R136-A     flat   6         20000  50-75   2.2        2-3.5     20-30   35-65
```

Columns: `cutter` (names, divided by `/`), `shape` (`flat` or `v`), `diameter` mm, `rpm`, `feed` mm/s,
`step down` mm, `stepover` mm, `plunge` mm/s, `finish` mm/s. `-` = not known. Lines starting with `#` are
comments.

The depth per pass and the reach:

```
[depth per pass]
# diameter mm = mm in one pass
2 = 5
6 = 22
R219-A = 40

[reach]
# diameter mm = mm into the plate at most, over several levels
6 = 40
```

The built-in files are in `LARGERslicer/Resources/Milling`; the cutters of the table that were not in the
plug-in before (R205-A, R133-A, R134-A, R136-A, R219-A, R220-A) are `.cutter` files in
`LARGERslicer/Resources/Cutters` and appear in `CNC - Cutter Library`.

## Updates, removing, going back

- **Updates do not touch your files.** They lie in Documents/LARGER/Milling, outside the plug-in. A new version brings new built-in values, but a file of yours with the name of a material still wins. `CNC - Cutting Data` says so in its Info ("Your own file replaces the built-in values").
- **Copy never overwrites** a file that is already there. With Overwrite (in code) the old file is first moved to `Removed`.
- **Remove** (button on `CNC - Cutting Data`) takes your own file of the chosen material out: it moves to **Documents/LARGER/Milling/Removed**, with the date and time in its name. Nothing is deleted for good.
  - A built-in material then has its built-in values again.
  - Your own new material leaves the list of `CNC - Plate`.
  - Built-in materials cannot be removed.
- **Going back:** move the file from `Removed` back into Documents/LARGER/Milling (and give it back its old name). Deleting a file in Documents/LARGER/Milling by hand works too; the plug-in reads the folder again when it changes.

## Open points of the table (December 2026)

- The column "Bearbeitungsgeschwindigkeit" has the unit "mm" in the table; it is read as **mm/s** like the other speeds.
- Styrodur: the table gave **100** as the speed of the foam bits R219-A and R220-A; the right value is **9000 RPM** (corrected 01.12.2026).
- R134-A and R220-A have article numbers with one digit too many in the table (52211745, 52211735); kept as given.
- The cutting length of R133-A, R134-A, R136-A, R205-A, R219-A and R220-A is not known: the depth per pass of
  their diameter is used. The foam bits are 85 and 90 mm long and may cut deeper: measure them and add a
  line `R219-A = ...` under `[depth per pass]`.
- E6-A and R141-A (engraving, V-groove) are in the table but are not used for reliefs.
- Only the Zünd G3 L-2500 has milling data so far. Each file names its `machine`; other HP-GL machines can get
  their own files later.
