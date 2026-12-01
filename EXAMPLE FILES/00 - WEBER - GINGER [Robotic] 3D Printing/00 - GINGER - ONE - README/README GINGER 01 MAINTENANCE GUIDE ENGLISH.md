---
title: Ginger One – Z axis maintenance, levelling and temperatures
subtitle: Faculty of Architecture – FH Münster
last_updated: 2026-11-30
---

# Ginger One – Z axis maintenance, levelling and temperatures

From the maintenance of the Ginger One (November 2026). German version: `README GINGER 01 MAINTENANCE GUIDE GERMAN.md`. Operation and printing: `README GINGER 00 QUICK START GUIDE.md`.

## Problem

The Z axis no longer moves up; the motors only hum. X and Y run normally.
**Cause:** the lead screws were not lubricated and ran too stiff.

## 1. Check first

- The small triangular holders on the lead screws must sit flush on the pockets of the frame.
- If the extruder was driven into the bed, the frame may have been pushed up and no longer sits in its pockets. Correct that first.

## 2. Oil the axes

- Oil all Z lead screws until they run freely again.

## 3. Level the frame by hand

1. Switch all motors off (no current).
2. With a folding rule, measure at all four corners from a fixed point to the top edge of the frame.
3. Turn the silver couplings below the motors to move each corner up or down.
4. Bring all four corners to the same height.

### Moving the axes from the menu

- Press the red control knob, go down to **Motion**, then **Move axis**.
- Choose X, Y, Z or E.
- For X, Y and Z the knob sets the value in steps of up to 1000. The knob then stops, but the axis keeps moving.
- **Never go below zero:** the axis would in theory drive into the base plate.
- **Do not go above about 980**; keep some distance at the top: there is no upper end stop, and the axis can run out at the top.

## 4. First run and greasing

1. Switch the printer on. Do not move down and do not home yet.
2. First move up about 100 mm and measure all four corners again.
3. If everything fits: put grease on the lead screws above the guide.
4. Move almost to the top, **only almost** (no upper end stop).
5. Move down, up once more and down once more.

## 5. Homing

- Check first that no material hangs at the nozzle and that everything else is in order.
- Then home.

## 6. Bed levelling

- In the menu, **Configuration → Bed Leveling → Level Bed**. It takes about 10 minutes.
- If single probe points differ too much, the levelling stops. Level the frame by hand again (step 3) and repeat.

### 6a. Set the Z offset again

- After levelling, and especially after taking the nozzle out and in, set the Z offset again.
- Start a little high, so the first print is rather too high than too low.
- Watch the gap while printing and lower the Z offset step by step.

## 7. Temperatures while printing

- The **upper heating zone** loses a lot of heat. Set it to about **240–250 °C** so it really reaches **205–210 °C**.
- Below 205 °C there, the extruder motor loses steps and clicks. Clean prints need more than 205 °C.
- The other zones must not be set too hot, or the material gets too liquid.

## Important: save the settings

- The printer runs an older Marlin version (Marlin 2.1.1, built December 2023).
- After every change (levelling, Z offset ...) press **Save** at the very bottom of **Configuration**. Only then are the settings kept; otherwise they are lost when the printer is switched off.

## Material and nozzle change

- Dry PLA pellets before printing.
- Always heat the nozzle when changing it, both to unscrew and to screw in.
- After a nozzle change, set the Z offset again (6a) and save.

## Recommendations

- Fix maintenance intervals, for example grease the Z screws once a month.
- Checklist: look at where the screws pass through the red printed part for wear (black marks), and check the grub screws of the couplings.
- Set a maximum Z height in Marlin as a software end stop, so the axis cannot run out at the top. This needs a newly built firmware: only Ginger's finished `firmware.bin` files are at hand, not their configuration.
- Measure the real temperature of the upper zone now and then, to see a weakening heater or insulation early.

## Open points

- Link this guide with the Grasshopper workflow for the students, so slicing, printing and maintenance are in one place. Idea: a Grasshopper component that brings the machine's operation with it. Principle: very simple to use, but not limiting, so experimental projects stay possible.
- G-code for the old Marlin version: the values must not be too precise. The exact rounding (number of decimals) will be added. LARGER.slicer currently writes X, Y, Z with 3 and E with 5 decimals.
- Move everything into the wiki later.
