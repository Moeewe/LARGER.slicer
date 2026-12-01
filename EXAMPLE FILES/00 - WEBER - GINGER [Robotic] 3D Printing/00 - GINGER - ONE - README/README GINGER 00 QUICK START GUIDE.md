# Ginger V1.3 Beta LFAM 3D Printer Handbook & Cheat Sheet

**Large-Format Additive Manufacturing (LFAM)** with the Ginger V1.3 Beta requires careful setup, design considerations, and process control. This guide collects all the essential steps, rules, and tips—from geometry preparation to troubleshooting—to help you achieve reliable, high-quality prints.

---

## Table of Contents

1. [Introduction](#introduction)  
2. [Quick Start Guide](#quick-start-guide)  
3. [Prerequisites & Setup](#prerequisites--setup)  
   - [Power & Safety](#power--safety)  
   - [Pre-Print Checks](#pre-print-checks)  
   - [Heating System](#heating-system)  
4. [Print Process Overview](#print-process-overview)  
5. [Geometries & Design Guidelines](#geometries--design-guidelines)  
6. [Slicing Guidelines](#slicing-guidelines)  
   - [Software Overview](#software-overview)  
   - [Layer & Flow Rules](#layer--flow-rules)  
   - [General Slicing Tips](#general-slicing-tips)  
7. [Grasshopper-Based Custom Slicing](#grasshopper-based-custom-slicing)  
8. [Printer Integration & Grasshopper Workflow Tips](#printer-integration--grasshopper-workflow-tips)  
9. [Material Handling & Settings](#material-handling--settings)  
10. [Pellet Extrusion Fundamentals & E-Value Conversion](#pellet-extrusion-fundamentals--e-value-conversion)  
11. [Troubleshooting During Printing](#troubleshooting-during-printing)  
    - Maintenance (Z axis, levelling, temperatures, saving settings): `README GINGER 01 MAINTENANCE GUIDE ENGLISH.md` / `GERMAN.md`  
12. [Start & End G-Code](#start--end-g-code)  
13. [Credits](#credits)  

---

## Introduction

Large-scale 3D printing introduces unique mechanical, thermal, and material challenges. The Ginger V1.3 Beta printer, with its pellet extruder and wide-format build area, empowers complex, structural parts—but only when carefully configured. This handbook consolidates:

- Printer start-up & shutdown  
- Geometry preparation & design rules  
- Slicer choices & parameter guidelines  
- Grasshopper workflows for non-planar/custom slicing  
- Material recipes & drying requirements  
- Troubleshooting common issues  

Use it as both a step-by-step guide and a quick reference during your print runs.

### LARGER Slicer Script Overview

**LARGE FORMAT 3D PRINTING ALGORITHM**  
**BY MORITZ WESSELER - FH MÜNSTER 2025**

Inspired by Ginger.Additive.

The house definition [`LARGERslicer Weber Robot and Ginger V2.gh`](<../../../SETUP/LARGERslicer Weber Robot and Ginger V2.gh>) (in the `SETUP` folder, LARGER.slicer 2.0 or newer, no other plug-in) has three ways to prepare a part for a Ginger 3D printer or a Weber DXR 3D printing robot:

1. **Easy Ginger and Robot Slicer**  
   One set of sliders: row A with the Ginger profile to G-code, row B with the DXR25 profile to the robot.
2. **Advanced Multiaxial Robot Slicer**  
   Slice angle and an optional guide; checks reach and collisions of the robot.
3. **Custom Robot Path Creator**  
   Your own curves, lifted by the layer height and turned into layers (`Curves to Layers`).

For the Ginger One, the G-code is written by **Machine** (choose the Ginger One) → **Machine G-code**; it uses the extrusion profile of the machine and warns when it replaces a Machine Profile set in Print Settings. The old component `Ginger G-code` is no longer on the toolbar from 2.0.5 (old files still open it). Quick Start (LARGER > Slicer) writes its Output A the same way. Optional: **Print Tuning** between Print Settings and the slicer components gives each kind of line its own speed and adds Coasting, Prime and Travel Lift (Z-hop). Non-planar examples: `LARGERslicer - Head (Ginger One Marlin, non-planar).gh` and `LARGERslicer - Head (Ginger One Klipper, non-planar).gh` in the folder above.

The first house definition (V1, with the Robots plug-in) is archived in `EXAMPLE FILES/99 - ARCHIVE/`.

### General Additional Instructions (Grasshopper Workflow)

1. Open the house definition and duplicate the workflow section you need into a new Grasshopper file.
2. Make sure LARGER.slicer is installed: run the installer in the [`SETUP`](<../../../SETUP/README.md>) folder once per computer (it can be run again at any time).
3. Select the correct machine and set machine/print parameters.
4. Connect your geometry and validate accepted input types (for example, surfaces where required).
5. Prepare and slice, then export via the corresponding save/export button.
6. Validate the generated DXR/G-code in a text editor before printing (especially Z values, empty sections, or impossible moves).

### Practical Tips

- Large text panels and extensive point previews can slow down Rhino/Grasshopper significantly.
- Large models may take longer to calculate.
- Improvements are welcome; feel free to submit workflow optimizations.

---

## Quick Start Guide

### Schaltschrank Print Sheets (DXR / GCode)

- Printable GO/NO-GO checklist: `LARGERslicer/documentations/SCHALTSCHRANK_ZETTEL_DXR_GOCHECK_DE.md`
- Printable NO-GO immediate help: `LARGERslicer/documentations/SCHALTSCHRANK_ZETTEL_NOGO_HILFE_DE.md`

1. **Power On** the printer via the power box with multiple sockets.
2. **Remove** all red emergency safety knobs.
3. **Preheat** bed & extruder to your material's recommended temperatures.
4. **Purge** material until the nozzle is clean.
5. **Home** all axes to ensure proper positioning.
6. **Load File** via micro-SD.
7. **Set Mixer Ratio** (default **93 % base / 7 % additive**).
8. **Adjust Flow** for initial layers.
9. **Start Print**.

---

## Prerequisites & Setup

### Power & Safety
- **Heatbed Power**: The heatbed requires a separate power cable and **must be connected to a different circuit**. It consumes up to **4 x 800 W**, so never plug it into the same circuit as the main machine.
- **Main Power-On**: The machine is turned on via a **power box with multiple sockets**. Look for a small switch (usually on top of the box).
- **Emergency Buttons**: Ensure **all red emergency safety knobs** are removed before starting the system.

### Pre-Print Checks
1. **Nozzle Size** matches your layer-height and flow settings.  
2. **Nozzle Cleanliness** — wipe or purge any residue **before** homing.  
3. **Power Setup** — bed and printer on separate circuits to avoid brown-outs.  
4. **Bed Leveling & Z-Offset** — auto-level and save in EEPROM; adjust Z-offset for proper first-layer squish.  
5. **Bed Adhesion** — apply glue stick, tape, or appropriate adhesive.

### Heating System
- **Extruder Heating**: On the **right-hand display**, set the target temperature using the rotary knob or touchscreen. 
- Activate the heating system and wait until the **target temperature is reached** before moving forward.
- The **upper zone** loses a lot of heat: set it to about **240–250 °C** so it really reaches **205–210 °C**. Below 205 °C the extruder motor loses steps and clicks. Do not set the other zones too hot, or the material gets too liquid (maintenance guide, section 7).

### Production Plate Template

_Print and keep this sheet next to the printer to track your test prints._

| Field         | Entry                              |
|--------------:|------------------------------------|
| **Date**      | __________                         |
| **Operator**  | __________                         |
| **File Name** | __________                         |
| **Mixer**     | __________                         |
| **Flow (%)**  | __________                         |
| **Slicer**    | ◻ Grasshopper ◻ Cura ◻ Prusa ◻ Orca |
| **Material**  | ◻ PLA ◻ PETg ◻ ABS ◻ ASA ◻ Other:__ |
| **Nozzle**    | ◻ Adapter ◻ 2 mm ◻ 3 mm ◻ 5 mm ◻ 8 mm |

| Zone | Material | Nozzle |
|:----:|:--------:|:------:|
|  1   |          |        |
|  2   |          |        |
|  3   |          |        |

---

## Print Process Overview

### Initial Setup
1. **Design & Slice**  
   - Model in CAD → export STL/OBJ → import into slicer.  
2. **Transfer File**  
   - Export your sliced G-code using **Larger Slicer**
   - Place the `.gcode` file on a **microSD card**
   - Insert it into the **rear-left slot of the controller box**

### Startup Sequence
1. **Home** the printer
2. Wait until **extruder temperature is reached**, then allow Z-homing to avoid material drag
3. **Clean leftover material** manually from the nozzle to avoid clogging or displacement during the start

### Print Monitoring
1. **Monitor Brim & First Layers**  
   - Ensure adhesion; adjust flow if needed
2. **Activate Cooling**  
   - After 4 solid layers, set fan to 60 – 100 % for overhangs
3. **Z-Offset & Flow Adjustments**
   - Can be changed during the print via the **Tune menu** on the printer
   - Ideally adjust these in the Grasshopper script before export

### Completion
1. **Wait for Cooling**
   - Once complete, let bed temperature drop before removal
   - This prevents damaging the surface or deforming the part

---

## Geometries & Design Guidelines

### Geometry Types

- **Polysurface**: joined surfaces; can be open or closed.  
- **BREP**: solid definition with faces & edges; must be watertight.  
- **Mesh**: vertex/edge/face network; ensure manifold.

### Characteristics

- **Open vs Closed**: close gaps for slicer compatibility.  
- **Surface Profiles**:  
  - **Top Open**: good for hollow or vented parts.  
  - **Top Closed**: airtight/sealed prints.  
  - **Angled & Undercuts**: require supports or custom slicing strategies.

### Design Rules

- **Continuous Toolpath**: avoid retractions and minimize seams.  
- **Include Brim/Skirt**: stabilizes base layers & improves adhesion.  
- **Avoid Excessive Bridges**: design features to minimize unsupported spans.

---

## Slicing Guidelines

### Software Overview

- **Cura**: convert STEP → STL/OBJ first.  
- **Orca**: delete default start/end G-code for full control.  
- **PrusaSlicer**: robust defaults; supports custom scripts.  
- **Grasshopper**: advanced, parametric slicing for non-planar parts.

### Layer & Flow Rules

- **Layer Width : Height ≥ 2 : 1** for good bonding.  
- **Max Layer Height ≤ 60 %** of nozzle diameter.  
- **Min Layer Width ≥ 150 %** of nozzle diameter.  
- **Double Beads**: use 0.8 – 0.9× layer width; set nozzle width to 1.2 – 1.4× diameter for strong walls.

### General Slicing Tips

- **Travel Moves**  
  - *Continuous Path*: reduces stringing & time.  
  - *Combine Multiple Parts*: fewer retracts.  
  - *Ooze Walls*: catch excess filament.

- **Support Structures**  
  - *Dynamic Z-Lift*: avoid collisions on complex prints.

- **Overhangs & Bridging**  
  - Standard limit 45 °; steep up to 90 ° with stepover rule.  
  - Avoid bridges when possible; design to minimize.

- **Infill**  
  - Integrate patterns directly into the model for strength & aesthetics.

- **Corners**  
  - Round or step-divide sharp corners.  
  - Corner radius ≥ 0.5× nozzle diameter.

---

## Grasshopper-Based Custom Slicing

### 1. Geometry Assessment

- Identify **Surface**, **Open/Closed Polysurface**.  
- Determine **Planar vs Non-Planar** surfaces → adaptive layer heights.

### 2. Model Preparation

- Seal open polysurfaces to create watertight solids.  
- Select bottom curves: **infill**, **brim**, **skirt**.

### 3. Curve & Contour Workflow

1. **Contour Slicing**: use the Contour component.  
2. **Order & Sort**: align curves along the Z-axis.  
3. **Divide & Join**: generate continuous spirals or seams.  
4. **Guide & Flip**: ensure consistent curve direction.

### 4. G-Code Generation

- **Non-Planar**: feed rate varies with point-to-point distance.  
- **Planar**: constant feed rate for uniform layers.

> **Slicing:** Try the [LARGER.slicer](https://github.com/Moeewe/LARGER.slicer) Grasshopper plugin for advanced workflows.

---

## Printer Integration & Grasshopper Workflow Tips

### Curve Direction & Path Optimization

- **Line Direction Matters**: The printer follows curves from start to end point. Incorrect line direction can cause unnecessary travel moves or direction changes.
- **Avoid Zigzag Patterns**: For parallel lines, flip every second line using the "Flip Curve" component in Grasshopper to create continuous paths.
- **Index-Based Flipping**: Use conditional logic based on curve index or layer to automatically reverse alternating curves.

### Uniform Point Distribution

- **Use "Divide Curve" Component**: Ensures consistent extrusion by creating uniform point spacing.
- **Guaranteed End Points**: Places points at curve start and end with equal spacing between.
- **Calculate Divisions**: Use formula `round(Curve.Length / desired_spacing)` for optimal point count.

### Nozzle Change Procedure

- **Temperature Requirements**: Only change nozzles when extruder is at operating temperature to prevent damage.
- **Removal Process**: Use the large wrench to carefully unscrew the hot nozzle.
- **Thread Preparation**: Wrap the new nozzle threads with **Teflon tape** to ensure proper sealing.
- **Installation**: Screw in the new nozzle while maintaining temperature.
- **Layer Width Adjustment**: **Critical** - Recalibrate layer width settings as layer width cannot be smaller than nozzle opening diameter.
- **Flow Calibration**: Re-test flow rates and extrusion settings for the new nozzle size.

### Virgin Material Base Layer Technique

- **First Layer Strategy**: Start prints with **virgin PLA material** for the first 2-4 layers.
- **Material Switch**: After establishing good bed adhesion, switch to **recycled material** for remaining layers.
- **Benefits**: 
  - Prevents warping with difficult-to-print recycled materials
  - Ensures reliable first layer adhesion
  - Enables successful printing with otherwise problematic materials
- **Implementation**: Plan material changes in slicer or adjust mixer settings during print.


## Material Handling & Settings

### Comprehensive Material Database

| Material                | Commercial Name | Zone 1 (°C) | Zone 2 (°C) | Zone 3 (°C) | Max Speed | Bed Adhesion            | Drying | Form          | Mixer Ratio |
|------------------------:|----------------:|------------:|------------:|------------:|----------:|-------------------------|:------:|:--------------|------------:|
| **Nateruworks PLA**     | —               |        220  |        210  |        205  |       —   | Heated Bed              |   No   | Pellets       |   93 / 7 %  |
| **QiTECH PLA**          | —               |        230  |        220  |        210  |       —   | Heated Bed              |   No   | Pellets       |   93 / 7 %  |
| **QiTECH PETg**         | —               |        260  |        260  |        240  |       —   | Heated Bed              |  Yes   | Pellets       |   93 / 7 %  |
| **PLA VIRGIN**          | INGEO 4043D     |        200  |        205  |        200  |      120  | Smooth + Hair Spray     |   No   | Virgin        |       —     |
| **PLA (CALDARA)**       | —               |        190  |        190  |        180  |      100  | Smooth + Hair Spray     |   No   | Flakes        |       —     |
| **PLA (RUSSO)**         | —               |        190  |        190  |        180  |       —   | Smooth + Hair Spray     |   No   | Regranulated  |       —     |
| **PLA + HEMP**          | —               |         —   |         —   |         —   |       —   | Smooth + Hair Spray     |   No   | Regranulated  |       —     |
| **PET-G VIRGIN**        | GENIUS 80       |        220  |        220  |        210  |       90  | MDF + Screws            |  Yes   | Virgin        |       —     |
| **PET-G**               | —               |        210  |        220  |        210  |       90  | MDF + Screws            |  Yes   | Flakes        |       —     |
| **BIODURA**             | —               |         —   |         —   |         —   |       —   | Smooth + Hair Spray     |   No   | Virgin        |       —     |
| **rPP**                 | —               |        200  |        200  |        190  |       —   | MDF + Screws / PP Plate |   No   | Flakes        |       —     |
| **rPP + GLASS FIBER**   | —               |         —   |         —   |         —   |       —   | MDF + Screws / PP Plate |   No   | Regranulated  |       —     |
| **TPU**                 | —               |        220  |        230  |        220  |       —   | Smooth + Hair Spray     |   No   | Virgin        |       —     |
| **EVA + CORK**          | SUGHERA         |         80  |        180  |        180  |       —   | Smooth + Hair Spray     |   No   | Regranulated  |       —     |
| **rPP + WOOD FIBER**    | —               |        200  |        220  |        200  |       —   | MDF + Screws / PP Plate |   No   | Regranulated  |       —     |

### E-Value Calibration Tables

> **Important:** LARGER Slicer works exclusively in **millimeter units** in Rhino/Grasshopper workflows.

#### Grasshopper E-Value Multipliers by Nozzle Size

The value to calibrate goes into **Extrusion Factor** of the **Machine** component when you write with Machine G-code (find it with **Material Factor** from a test print).

| Material              | 1mm   | 3mm   | 5mm   | 8mm   |
|----------------------:|:-----:|:-----:|:-----:|:-----:|
| **PLA VIRGIN**        | 0.21  | 0.21  | 0.21  | 0.21  |
| **PLA (CALDARA)**     | 0.7   | 0.7   | 0.7   | 0.7   |
| **PLA (RUSSO)**       |   —   |   —   |   —   |   —   |
| **PET-G VIRGIN**      |   —   | 0.5   |   —   |   —   |
| **PET-G**             |   —   | 0.5   |   —   |   —   |
| **EVA + CORK**        |   —   |   —   |   —   | 3.4   |
| **PLA FOAM**          |   —   | 0.25  | 0.25  |   —   |

#### Slicer E-Value Multipliers (Filament Diameter Simulation)

| Material              | 1mm   | 3mm   | 5mm   | 8mm   |
|----------------------:|:-----:|:-----:|:-----:|:-----:|
| **PLA VIRGIN**        | 2.5   | 2.5   | 2.5   | 2.5   |
| **PLA (CALDARA)**     | 2.9   | 2.9   | 3.4   | 3.4   |
| **PLA (RUSSO)**       | 2.5   | 2.5   | 2.5   | 2.5   |
| **PET-G VIRGIN**      |   —   | 3.4   |   —   |   —   |
| **PET-G**             |   —   | 3.4   |   —   |   —   |
| **EVA + CORK**        |   —   |   —   | 3.4   |   —   |

### Colorants & Additives

| Type                  | Percentage | Size    | Supplier | Price (€) |
|----------------------:|-----------:|--------:|---------:|----------:|
| **Liquid Colorants** |   0.1-0.2% |   30mL  |  GINGER  |        8  |
| **Lubricant**         |   0.1-0.2% |  100mL  |  GINGER  |       25  |

#### Available Color Options
**Transparent Colors:** Red, Yellow, Blue, Orange, Green  
**Opaque Colors:** Red, Yellow, Blue, Orange, Green, Black, White

### Material Requirements
- **Dry Materials**: PET-G, ABS, ASA, PC, PET (all require drying) PLA does not need to be dryed but its not bad when its to old.
- **Material Slicer Settings**: Each material has specific E-value multiplication factors
- **Forms**: pellets, flakes
- **Additives**: glycol for flakes, liquid colorants for color customization
- **Nozzle Swap**: wrap threads with Teflon tape to seal after swapping

### Material Feed System
- **Feed Connection**: The yellow hose leads from the extruder to the material box
- **Suction Tube Position**: Inside the box, place the **gray suction tube at the bottom** to ensure reliable pellet intake
- **Feed Quality**: Ensure pellets are dry and free-flowing to prevent feeding issues

### Material Suppliers

#### Primary Material Suppliers
- **GINGER**: Primary supplier for virgin materials and colorants
- **NATUREWORKS**: PLA VIRGIN materials
- **QiTECH**: Various polymer materials
- **SELENIS**: PET-G VIRGIN supplier
- **GRUNSTOFF KUNSTSOFF**: PET-G supplier
- **SAPIO MATERIALS**: BIODURA supplier
- **REFLOW FILAMENTS**: rPP + GLASS FIBER supplier
- **MIXCYCLING**: EVA + CORK supplier
- **RESINEX**: Various specialty polymers
- **MCPP**: Material supply and processing

#### Masterbatch Suppliers (Liquid & Solid Colorants)
- **Ginger.Additive**: Complete additive solutions
- **Grafe**: Industrial masterbatch solutions
- **Finke GmbH**: Specialty colorants and additives
- **Lifocolor**: Color masterbatch systems
- **Reflow**: *Note: Company no longer operating (bankrupt)*

---

## Pellet Extrusion Fundamentals & E-Value Conversion

### From Filament to Pellet Systems

Traditional filament 3D printers use extrusion rate or E-parameter from G-code to determine material flow. The machine converts filament length into actual material volume through the hotend using the relationship between filament diameter and extrusion requirements.

### Pellet Extruder Operation

The Ginger's pellet extruder uses a **screw motor** connected to the filament extruder motor via a belt/gear system. Key differences:

- **Material Form**: Plastic granulate instead of filament
- **Feed Mechanism**: Plastic screw creates pressure and pushes material through nozzle  
- **Volume Control**: Direct relationship between screw rotation and material output
- **Pressure System**: Screw rotation generates pressure to extrude material through the nozzle

### E-Value Calculation for Pellets

The mathematical relationship for pellet extrusion follows these principles:

**Volume Formulas:**
- `V₁ = Filament volume` (with filament diameter d)
- `V₂ = Slicer-provided plastic volume` (layer width × layer height × segment length)
- `V₃ = π/4 × d² × E` (where E = extrusion parameter)

**Conversion Relationship:**
- `V₁ = I₁ × l₃ × D` (where I₁, l₃, D are system-specific parameters)

### Practical Implementation

- **Slicer Profiles**: Each material requires specific E-value multiplication factors
- **Flow Rate Adjustment**: Fine-tune during print via mixer ratio and flow percentage
- **Material-Specific Calibration**: Different pellet materials may require individual E-value corrections
- **Volume Consistency**: The screw system maintains more consistent volume output compared to filament pressure variations

> **Reference:** For detailed technical documentation, see [Cura Engine Documentation](https://github.com/Ultimaker/CuraEngine)

### Calibration Tips

- **Initial Setup**: Start with manufacturer-provided E-value factors for each material
- **Test Prints**: Use single-wall test prints to verify extrusion accuracy
- **Adjustment Method**: Modify material-specific multiplication factors rather than global flow settings
- **Documentation**: Record successful E-values for each material type and nozzle combination

---

## Troubleshooting During Printing

### Mixer Settings

- Default **93 % / 7 %** for smooth, consistent extrusion.

### Cooling Guidelines

- **Layers 1–4**: 0 % cooling to ensure bed adhesion.  
- **After Layer 4**: 60 % cooling standard; 100 % for heavy overhangs.

### Homing

- Clear residual material from the nozzle **before** homing to protect the build plate.

### Bed Leveling

1. Auto-level and save Z-offset in EEPROM.  
2. Manually verify frame level; adjust each Z-motor if uneven.  
3. Ensure your start/end G-codes match your firmware's bed-level commands. In Marlin, `G28` switches bed levelling off ("By default G28 disables bed leveling", marlinfw.org G28): `M420 S1` must come **after** the last `G28`. The mesh must be saved first (`M500`, Configuration → Save). To check: send `M420 V` after homing; it prints the saved mesh.
4. After every change (levelling, Z offset), press **Save** at the bottom of **Configuration**, or it is lost when the printer is switched off. Step by step: `README GINGER 01 MAINTENANCE GUIDE ENGLISH.md` (sections 3–6).

### Common Problems & Remedies

| Problem                          | Solutions                                                                                           |
|----------------------------------|----------------------------------------------------------------------------------------------------|
| **First-Layer Doesn't Stick**    | – Re-level bed & adjust Z-offset<br>– Slow first-layer speed<br>– Increase first-layer flow rate    |
| **Warping**                      | – Add brim<br>– Secure with screws/clamps or tape<br>– 0 % cooling on initial layers<br>– Bed @ 60 °C |
| **Insufficient Extrusion**       | – Purge to clear blockage<br>– Adjust flow rate or print speed                                     |
| **Polymer Droplets on Surface**  | – Replace Teflon tape on nozzle<br>– Thoroughly mix masterbatch<br>– Dry materials                 |
| **Hissing/Steam at Nozzle**      | – Dry pellets/flakes completely before use                                                        |
| **Poor Surface Quality**         | – Verify material dryness<br>– Fine-tune extrusion temperature                                      |
| **Nozzle Collision / Crash**     | – Increase part clearance or redesign features<br>– Re-check bed leveling & Z-offset               |
| **Z axis does not move up, motors hum** | – Lead screws too stiff: oil and grease them, check the frame sits in its pockets, level the frame by hand (maintenance guide, sections 1–4)<br>– There is no upper end stop: never move Z above about 980 mm |
| **Extruder motor clicks, loses steps** | – Upper heating zone below 205 °C: set it to 240–250 °C (maintenance guide, section 7) |

---

## Start & End G-Code

<details>
<summary><strong>Start G-Code</strong></summary>

```gcode
; START CODE
; Custom pins declaration
M42 I P49 T1 S0    ; pin PC4
M42 I P57 T1 S0    ; pin PF9

; Activate temperature-control
M42 P49 I T1 S0
M42 P57 I T1 S1
G4 P2000
M42 P57 I T1 S0
G4 P200

; Set units to mm and disable cold extrusion
G21
M302 P1

; Set mixer values
M163 S0 P1
M163 S1 P0.07
M164

; Raise Z before homing
G91
G1 F200 Z10
G90

; Home X/Y
G28 X0 Y0

; Extruder ready tone
M300 P200
G4 P500
M300 P200
M0 Click if EXTR. READY

; Final home, then bed levelling on (G28 switches it off)
G28
M420 S1
G90
G1 F200 Z2
G92 E0
M83
```
</details>


<details>
<summary><strong>End G-Code</strong></summary>

```gcode
; END CODE
; Deactivate temperature control
M42 P49 I T1 S1
G4 P200

; Raise Z-axis for part clearance
G91
G1 F100 Z30
G90

; Home X and disable motors
G28 X
M84

; Finishing tone
M300 P500
G4 P1000
M300 P500
G4 P1000
M300 P1000
```
</details>

---

## Credits

Ginger V1.3 Beta Handbook & Cheat Sheet  
© Created by **Moritz Wesseler**, June 2025  
