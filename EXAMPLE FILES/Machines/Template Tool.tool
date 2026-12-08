# LARGER.slicer tool: template for your own robot tool (extruder, spindle, pen ...).
# 1  Copy this file into Documents/LARGER/Tools (or next to the .machine file of your cell) and rename it.
# 2  Draw the tool in Rhino in mm on the flange: the flange is world XY at the origin, the tool grows along +Z.
#    Put the tool on layer Tool and one point on layer TCP exactly at the nozzle tip. Save it as a .3dm next to this file.
# 3  In Grasshopper: Robot Tool > File = the name of this file, or "tool = ..." in the .machine file of the cell.
# The guide: docs/OWN_MACHINES.md, 4

name = My Extruder
# extruder | spindle | pen | knife | camera | other
kind = extruder
weight = 5
centroid = 0 0 80
# nozzle tip: x y z, or x y z a b c (KUKA angles, Z from the tip back into the tool) for a tool that is not straight.
# Leave it out to take the point on layer TCP of the model as the tip of a straight tool.
tcp = 0 0 200
# model = My Extruder.3dm

# Universal Robots only: URScript before the print, extruder on, extruder off
# [start]
# set_digital_out(2,True)
# [on]
# set_digital_out(0,True)
# [off]
# set_digital_out(0,False)
