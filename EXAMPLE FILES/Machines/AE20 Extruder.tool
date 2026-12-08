# LARGER.slicer tool: the AE20 pellet extruder of the Weber DXR25 on the KUKA KR120 of the FH Muenster.
# The same values as Robot Tool > Preset "AE20 extruder". Copy into Documents/LARGER/Tools (or next to your .machine file).
# The guide: docs/OWN_MACHINES.md, 4

name = AE20_Extruder
kind = extruder
# kg, and the centre of mass from the flange in mm
weight = 46
centroid = -61 -28 113
# nozzle tip from the flange: x y z (mm), then KUKA A B C (degrees); Z from the tip back into the tool
tcp = -460 3 108 90 0 90
# the 3D model that comes with the plug-in (or a .3dm next to this file: layer Tool, a point on layer TCP)
model = AE20_Extruder
note = Weber DXR25 pellet extruder on the KUKA KR120 of the FH Muenster.
