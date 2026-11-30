using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using LARGERslicer.Types;

namespace LARGERslicer.Utils
{
    /// <summary>
    /// Helper class for DXR file generation. Contains shared logic for converting robot paths to DXR format.
    /// </summary>
    public static class DXRHelper
    {
        /// <summary>
        /// Converts robot movement lines with extrusion and speed data into DXR file format.
        /// </summary>
        /// <param name="robotLines">List of robot movement lines in PTP format</param>
        /// <param name="P1_list">Extrusion amounts (relative, per movement)</param>
        /// <param name="F1_list">Print speeds (mm/min, per movement)</param>
        /// <param name="processInfo">List to add process information to</param>
        /// <param name="machineSettings">Machine settings for header generation</param>
        /// <param name="layerTypes">Optional: Layer types for each movement (SKIRT, SKIN, WALL, INFILL, etc.)</param>
        /// <param name="isRetraction">Optional: True if movement is retraction without position change</param>
        /// <returns>List of DXR file lines</returns>
        public static List<string> ProcessRobotLinesToDXR(
            List<string> robotLines,
            List<double> P1_list,
            List<double> F1_list,
            List<string> processInfo,
            MachineSettings machineSettings,
            List<string> layerTypes = null,
            List<bool> isRetraction = null)
        {
            // Numbers in a DXR file use a decimal point. On a computer set to German (decimal comma)
            // "331.682" would otherwise be read as 331682 and written as "331682,000".
            var thread = System.Threading.Thread.CurrentThread;
            var culture = thread.CurrentCulture;
            thread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            try { return ProcessRobotLinesCore(robotLines, P1_list, F1_list, processInfo, machineSettings, layerTypes, isRetraction); }
            finally { thread.CurrentCulture = culture; }
        }

        private static List<string> ProcessRobotLinesCore(
            List<string> robotLines,
            List<double> P1_list,
            List<double> F1_list,
            List<string> processInfo,
            MachineSettings machineSettings,
            List<string> layerTypes,
            List<bool> isRetraction)
        {
            var result = new List<string>();
            
            // Null checks
            if (robotLines == null)
            {
                processInfo?.Add("ERROR: robotLines is null");
                return result;
            }
            
            if (P1_list == null)
            {
                P1_list = new List<double>();
                processInfo?.Add("WARNING: P1_list is null, using empty list");
            }
            
            if (F1_list == null)
            {
                F1_list = new List<double>();
                processInfo?.Add("WARNING: F1_list is null, using empty list");
            }
            
            if (layerTypes == null)
            {
                layerTypes = new List<string>();
            }
            
            if (isRetraction == null)
            {
                isRetraction = new List<bool>();
            }
            
            if (processInfo == null)
            {
                processInfo = new List<string>();
            }

            var dxrHeader = new List<string>();
            var X_vals = new List<double>();
            var Y_vals = new List<double>();
            var Z_vals = new List<double>();

            int line_num;
            var movementLines = new List<string>();

            // Regex for coordinates and angles
            // Support both formats: "X 100.5" and "X 100.5," (with comma)
            // Also handle negative values like "B -0" (which should be parsed as 0.0)
            var rx = new Regex(@"X\s*([-+]?[0-9]*\.?[0-9]+)", RegexOptions.IgnoreCase);
            var ry = new Regex(@"Y\s*([-+]?[0-9]*\.?[0-9]+)", RegexOptions.IgnoreCase);
            var rz = new Regex(@"Z\s*([-+]?[0-9]*\.?[0-9]+)", RegexOptions.IgnoreCase);
            var ra = new Regex(@"A\s*([-+]?[0-9]*\.?[0-9]+)", RegexOptions.IgnoreCase);
            var rb = new Regex(@"B\s*([-+]?[0-9]*\.?[0-9]+)", RegexOptions.IgnoreCase);
            var rc = new Regex(@"C\s*([-+]?[0-9]*\.?[0-9]+)", RegexOptions.IgnoreCase);

            // Collect valid movement lines with error handling
            int skippedLines = 0;
            foreach (string rawLine in robotLines)
            {
                if (string.IsNullOrEmpty(rawLine))
                {
                    skippedLines++;
                    continue;
                }
                    
                try
                {
                    string line = rawLine.Trim();
                    
                    // Skip non-PTP lines (but log them for debugging)
                    if (!line.Contains("PTP") && !line.StartsWith("PTP", StringComparison.OrdinalIgnoreCase))
                    {
                        skippedLines++;
                        continue;
                    }

                    Match mx = rx.Match(line);
                    Match my = ry.Match(line);
                    Match mz = rz.Match(line);

                    // Safe parsing with error handling
                    bool hasX = false, hasY = false, hasZ = false;
                    
                    if (mx.Success)
                    {
                        if (double.TryParse(mx.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double xVal))
                        {
                            X_vals.Add(xVal);
                            hasX = true;
                        }
                    }
                    if (my.Success)
                    {
                        if (double.TryParse(my.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double yVal))
                        {
                            Y_vals.Add(yVal);
                            hasY = true;
                        }
                    }
                    if (mz.Success)
                    {
                        if (double.TryParse(mz.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double zVal))
                        {
                            Z_vals.Add(zVal);
                            hasZ = true;
                        }
                    }

                    // Add line if it has at least one coordinate (X, Y, or Z)
                    if (hasX || hasY || hasZ)
                    {
                        movementLines.Add(line);
                    }
                    else
                    {
                        skippedLines++;
                        processInfo?.Add($"WARNING: PTP line found but no coordinates extracted: '{line}'");
                    }
                }
                catch (Exception ex)
                {
                    skippedLines++;
                    processInfo?.Add($"WARNING: Failed to parse line '{rawLine}': {ex.Message}");
                    continue;
                }
            }
            
            if (skippedLines > 0)
            {
                processInfo?.Add($"Skipped {skippedLines} non-PTP or invalid lines out of {robotLines.Count} total lines");
            }

            // Clip P1 and F1 to match movement count (with safety checks)
            int movement_count = movementLines.Count;
            if (movement_count == 0)
            {
                processInfo.Add("ERROR: No valid movement lines found");
                return result;
            }
            
            // Safe GetRange with bounds checking
            int p1Count = Math.Min(P1_list.Count, movement_count);
            int f1Count = Math.Min(F1_list.Count, movement_count);
            
            // Validate and warn about mismatches
            if (P1_list.Count != movement_count)
            {
                if (P1_list.Count == 0)
                {
                    processInfo.Add($"WARNING: No Extrusion (P1) values provided. {movement_count} movements will use default P1=0.0 (no extrusion).");
                }
                else if (P1_list.Count < movement_count)
                {
                    processInfo.Add($"WARNING: Extrusion (P1) count mismatch: {P1_list.Count} values for {movement_count} movements. Last {movement_count - P1_list.Count} movements will use P1=0.0 (no extrusion).");
                }
                else
                {
                    processInfo.Add($"WARNING: Extrusion (P1) count mismatch: {P1_list.Count} values for {movement_count} movements. Excess {P1_list.Count - movement_count} values will be ignored.");
                }
            }
            
            if (F1_list.Count != movement_count)
            {
                if (F1_list.Count == 0)
                {
                    processInfo.Add($"WARNING: No Print Speed (F1) values provided. {movement_count} movements will use default F1=1000.0 mm/min.");
                }
                else if (F1_list.Count < movement_count)
                {
                    processInfo.Add($"WARNING: Print Speed (F1) count mismatch: {F1_list.Count} values for {movement_count} movements. Last {movement_count - F1_list.Count} movements will use F1=1000.0 mm/min (default speed).");
                }
                else
                {
                    processInfo.Add($"WARNING: Print Speed (F1) count mismatch: {F1_list.Count} values for {movement_count} movements. Excess {F1_list.Count - movement_count} values will be ignored.");
                }
            }
            
            if (p1Count > 0)
            {
                P1_list = P1_list.GetRange(0, p1Count);
            }
            else
            {
                P1_list = new List<double>();
            }
            
            if (f1Count > 0)
            {
                F1_list = F1_list.GetRange(0, f1Count);
            }
            else
            {
                F1_list = new List<double>();
            }

            processInfo.Add($"Found {movement_count} valid movement lines");
            processInfo.Add($"P1 values used: {P1_list.Count} (matched: {P1_list.Count == movement_count})");
            processInfo.Add($"F1 values used: {F1_list.Count} (matched: {F1_list.Count == movement_count})");
            
            if (P1_list.Count == movement_count && F1_list.Count == movement_count)
            {
                processInfo.Add("✓ All counts match perfectly - each movement has corresponding P1 and F1 values");
            }

            // Calculate bounds
            double xmin = X_vals.Count > 0 ? X_vals.Min() : 0;
            double xmax = X_vals.Count > 0 ? X_vals.Max() : 0;
            double ymin = Y_vals.Count > 0 ? Y_vals.Min() : 0;
            double ymax = Y_vals.Count > 0 ? Y_vals.Max() : 0;
            double zmin = Z_vals.Count > 0 ? Z_vals.Min() : 0;
            double zmax = Z_vals.Count > 0 ? Z_vals.Max() : 0;

            // Calculate total extrusion (for Eges field in header)
            double totalExtrusion = P1_list.Sum();
            processInfo.Add($"Total extrusion: {totalExtrusion:F3}");

            // Calculate estimated print time (in seconds)
            double estimatedTime = CalculateEstimatedPrintTime(movementLines, F1_list);
            int runtimeSeconds = (int)Math.Round(estimatedTime);
            processInfo.Add($"Estimated print time: {runtimeSeconds} seconds ({estimatedTime / 60.0:F1} minutes)");

            // Detect layer changes BEFORE generating header (so we can use accurate layer count)
            // This uses intelligent detection for both planar and non-planar printing
            List<int> layerChangeIndices = DetectLayerChanges(movementLines, processInfo);
            // Layer count = number of layer changes + 1 (for the first layer)
            // If no layer changes detected, assume at least 1 layer
            int layerCount = Math.Max(1, layerChangeIndices.Count + 1);
            processInfo.Add($"Detected {layerCount} layers ({layerChangeIndices.Count} layer changes + initial layer)");

            // Generate DXR header FIRST (before machine settings)
            // Minimal header format - only essential fields
            dxrHeader.Add($";ProgRunTimeTotal =[{runtimeSeconds}]");
            dxrHeader.Add(";machine_type =[DXR.KUKA]");
            dxrHeader.Add(";post_processor_version =[V1.0.0]");
            dxrHeader.Add(";1 SD.ACT.GEN.DESC.NAME =\"DEFAULT\"");
            dxrHeader.Add($";number of rows in org. Gcode =[{robotLines.Count}]");   // as Weber's own postprocessor writes it
            dxrHeader.Add($";number of movement rows = [{movement_count}]");
            dxrHeader.Add($";number of layers =[{layerCount}]");
            dxrHeader.Add($";Xmin = [{xmin:F3}]");
            dxrHeader.Add($";Xmax = [{xmax:F3}]");
            dxrHeader.Add($";Ymin = [{ymin:F3}]");
            dxrHeader.Add($";Ymax = [{ymax:F3}]");
            dxrHeader.Add($";Zmin = [{zmin:F3}]");
            dxrHeader.Add($";Zmax = [{zmax:F3}]");
            // Eges: Total material volume/extrusion in mm³ (IC format)
            dxrHeader.Add($";Eges = IC[{totalExtrusion:F3}]");
            dxrHeader.Add("; config end");
            dxrHeader.Add(";=================================");

            result.AddRange(dxrHeader);
            // CRITICAL: G90 must be standalone (no N-number) immediately after header separator
            result.Add("G90");
            processInfo.Add("Added DXR header with calculated values");
            processInfo.Add("Added standalone G90 command (absolute positioning mode)");

            // Add machine start settings (temperatures, fan, etc.) if provided
            // These come after header but before layer initialization
            line_num = 10; // Start machine settings at N10
            if (machineSettings != null)
            {
                string[] startGCode = machineSettings.GetStartGCode();
                if (startGCode != null && startGCode.Length > 0)
                {
                    result.AddRange(startGCode);
                    // Update line_num to continue after machine settings
                    // Count how many lines were added
                    int settingsLines = startGCode.Length;
                    // Each setting typically uses 2 lines (variable + subroutine), so increment by 10 per setting
                    // But we need to find the highest N number
                    int maxN = 10;
                    foreach (var line in startGCode)
                    {
                        if (line.StartsWith("N") && int.TryParse(line.Substring(1).Split(' ')[0], out int nValue))
                        {
                            if (nValue > maxN) maxN = nValue;
                        }
                    }
                    line_num = maxN + 10; // Continue after last machine setting
                    processInfo.Add($"Added machine start settings ({startGCode.Length} lines, ending at N{maxN})");
                }
            }
            
            // Initialize first layer (layer 0) before movements start
            // Format: N70 V.E.GLOBAL[27] = 0, N80 L layer_sub.nc, then movements start at N100
            // But if machine settings were added, we need to start after them
            if (movementLines.Count > 0)
            {
                // If machine settings were added and we're past N70, use current line_num
                // Otherwise start at N70 for layer initialization
                if (line_num < 70)
                {
                    line_num = 70;
                }
                
                result.Add($"N{line_num} V.E.GLOBAL[27] = 0");
                line_num += 10;
                result.Add($"N{line_num} L layer_sub.nc");
                line_num += 10; // Continue from here for movements
                
                // Ensure movements start at a reasonable number (at least N100)
                if (line_num < 100)
                {
                    line_num = 100;
                }
                
                processInfo.Add($"Added first layer initialization (V.E.GLOBAL[27] = 0, layer_sub.nc), movements start at N{line_num}");
            }
            else
            {
                // If no movements, ensure line_num is at least 100 for consistency
                if (line_num < 100)
                {
                    line_num = 100;
                }
            }

            // A movement must never be written with feed rate 0: the machine would stop at that line.
            // A speed list often starts with 0 (the first point has no move before it). Every 0 is
            // replaced by the next real speed in the list, or the one before it.
            {
                int replaced = 0;
                for (int i = 0; i < F1_list.Count && i < movementLines.Count; i++)
                {
                    if (F1_list[i] > 0) continue;
                    double use = 0;
                    for (int k = i + 1; k < F1_list.Count && use <= 0; k++) if (F1_list[k] > 0) use = F1_list[k];
                    for (int k = i - 1; k >= 0 && use <= 0; k--) if (F1_list[k] > 0) use = F1_list[k];
                    F1_list[i] = use > 0 ? use : 1000.0;
                    replaced++;
                }
                if (replaced > 0)
                    processInfo.Add($"WARNING: {replaced} speed value(s) were 0 and were replaced by the neighbouring speed (a move with F0 would stop the machine). Check the speed list, usually its first value.");
            }

            // Process movements with correct DXR format
            // Track last known values for X, Y, Z to ensure they are always present
            double lastX = 0.0, lastY = 0.0, lastZ = 0.0;
            // Track if A, B, C have ever been seen (to know if we should include them)
            bool hasA = false, hasB = false, hasC = false;
            double lastA = 0.0, lastB = -0.0, lastC = 0.0;
            int currentLayer = 1; // Start at 1 since layer 0 is already set
            double lastFan = machineSettings?.FanSteps != null ? machineSettings.FanAtLayer(0) : -1;
            int fanChanges = 0;
            bool isFirstLayer = false; // Already handled above
            string lastLayerType = ""; // Track last layer type for subroutine insertion
            
            for (int i = 0; i < movementLines.Count; i++)
            {
                // Check if this is a layer change
                if (layerChangeIndices.Contains(i))
                {
                    // Add layer change commands before the movement
                    result.Add($"N{line_num} V.E.GLOBAL[27] = {currentLayer}");
                    line_num += 10;
                    result.Add($"N{line_num} L layer_sub.nc");
                    line_num += 10;

                    // cooling by layer (Fan Schedule): the fan changes where its value changes
                    if (machineSettings?.FanSteps != null && machineSettings.FanSteps.Count > 0)
                    {
                        double fan = machineSettings.FanAtLayer(currentLayer);
                        if (Math.Abs(fan - lastFan) > 0.5)
                        {
                            result.AddRange(machineSettings.FanLines(fan, ref line_num));
                            fanChanges++;
                            lastFan = fan;
                        }
                    }
                    
                    // Add wall_sub.nc only for first layer
                    if (isFirstLayer)
                    {
                        result.Add($"N{line_num} L wall_sub.nc");
                        line_num += 10;
                        isFirstLayer = false;
                    }
                    
                    currentLayer++;
                    lastLayerType = ""; // Reset layer type on layer change
                }
                
                string line = movementLines[i];
                double P1 = i < P1_list.Count ? P1_list[i] : 0.0;
                double F1 = i < F1_list.Count ? F1_list[i] : 1000.0;
                bool isRetract = i < isRetraction.Count ? isRetraction[i] : false;
                string layerType = i < layerTypes.Count ? layerTypes[i] : "";
                
                // Check if layer type changed and insert appropriate subroutine
                if (!string.IsNullOrEmpty(layerType) && layerType != lastLayerType)
                {
                    string subroutine = GetSubroutineForLayerType(layerType);
                    // not twice in a row (the first layer already calls wall_sub.nc)
                    if (!string.IsNullOrEmpty(subroutine) && !(result.Count > 0 && result[result.Count - 1].EndsWith(" L " + subroutine)))
                    {
                        result.Add($"N{line_num} L {subroutine}");
                        line_num += 10;
                        processInfo?.Add($"Inserted {subroutine} for layer type: {layerType}");
                    }
                    lastLayerType = layerType;
                }

                // Extract coordinates using helper function
                double? xVal = TryMatchValue(rx, line);
                double? yVal = TryMatchValue(ry, line);
                double? zVal = TryMatchValue(rz, line);
                double? aVal = TryMatchValue(ra, line);
                double? bVal = TryMatchValue(rb, line);
                double? cVal = TryMatchValue(rc, line);

                // Update last known values if new values are present
                if (xVal.HasValue) lastX = xVal.Value;
                if (yVal.HasValue) lastY = yVal.Value;
                if (zVal.HasValue) lastZ = zVal.Value;
                if (aVal.HasValue) { lastA = aVal.Value; hasA = true; }
                if (bVal.HasValue) { lastB = bVal.Value; hasB = true; }
                if (cVal.HasValue) { lastC = cVal.Value; hasC = true; }

                // Build DXR line: X, Y, Z always present; A, B, C always present (default 0.0)
                // Format: N{line_num} G1 F{F1:F3} X{x:F3} Y{y:F3} Z{z:F3} A{a:F3} B{b:F3} C{c:F3} G91 XE=[{P1:F6}*P1] G90
                // Note: F comes AFTER G1 (at beginning), A/B/C always included (default 0.0 if not provided)
                var coordinateParts = new List<string>();
                coordinateParts.Add($"X{lastX:F3}");
                coordinateParts.Add($"Y{lastY:F3}");
                coordinateParts.Add($"Z{lastZ:F3}");
                
                // Always include A, B, C (default to 0.0 if not provided)
                // This ensures consistent format and allows for future non-planar printing
                double a = hasA ? lastA : 0.0;
                double b = hasB ? lastB : 0.0;
                double c = hasC ? lastC : 0.0;
                coordinateParts.Add($"A{a:F3}");
                coordinateParts.Add($"B{b:F3}");
                coordinateParts.Add($"C{c:F3}");
                
                string coordinates = string.Join(" ", coordinateParts);
                
                // Handle retraction without movement (special format)
                if (isRetract)
                {
                    // Retraction: G1 G91 XE=[{retraction}*P1] G90 F{feedrate}
                    // Note: For retraction, we use a feedrate without movement
                    double retractionFeedrate = F1 > 0 ? F1 : 30000.0; // Default 30000 mm/min for retraction
                    string dxrLine = $"N{line_num} G1 G91 XE=[{P1:F6}*P1] G90 F{retractionFeedrate:F3}";
                    result.Add(dxrLine);
                    processInfo?.Add($"Retraction command at N{line_num}: {P1:F6}mm");
                }
                else
                {
                    // Normal movement: F comes after G1 (at beginning), not at the end
                    string dxrLine = $"N{line_num} G1 F{F1:F3} {coordinates} G91 XE=[{P1:F6}*P1] G90";
                    result.Add(dxrLine);
                }

                line_num += 10;
            }

            int firstMovementLine = line_num - (movementLines.Count * 10);
            processInfo.Add($"Generated {movementLines.Count} DXR movement lines (starting at N{firstMovementLine})");
            if (fanChanges > 0) processInfo.Add($"Fan Schedule: the fan changes {fanChanges} time(s) at layer changes (V.P.VAR_fan / fan_sub.nc).");

            return result;
        }

        /// <summary>
        /// Helper function to extract coordinate values from a line using regex
        /// Returns the parsed value or null if not found
        /// </summary>
        private static double? TryMatchValue(Regex r, string line)
        {
            if (string.IsNullOrEmpty(line))
                return null;
                
            try
            {
                Match m = r.Match(line);
                if (m.Success && double.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double value))
                {
                    return value;
                }
            }
            catch
            {
                // Silently ignore parsing errors
            }
            return null;
        }

        /// <summary>
        /// Helper function to extract coordinate values from a line using regex (legacy method for compatibility)
        /// </summary>
        private static string TryMatch(Regex r, string line, string label)
        {
            double? value = TryMatchValue(r, line);
            return value.HasValue ? $"{label}{value.Value:F3}" : "";
        }

        /// <summary>
        /// Calculates estimated print time based on movement lines and speeds.
        /// </summary>
        /// <param name="movementLines">List of movement lines</param>
        /// <param name="F1_list">Speed values in mm/min</param>
        /// <returns>Estimated time in seconds</returns>
        public static double CalculateEstimatedPrintTime(List<string> movementLines, List<double> F1_list)
        {
            if (movementLines == null || movementLines.Count < 2 || F1_list == null || F1_list.Count == 0)
                return 0.0;

            double totalTime = 0.0;
            var rx = new Regex(@"X\s*([-+]?[0-9]*\.?[0-9]+)");
            var ry = new Regex(@"Y\s*([-+]?[0-9]*\.?[0-9]+)");
            var rz = new Regex(@"Z\s*([-+]?[0-9]*\.?[0-9]+)");

            double lastX = 0, lastY = 0, lastZ = 0;
            bool firstMove = true;

            for (int i = 0; i < movementLines.Count; i++)
            {
                string line = movementLines[i];
                if (string.IsNullOrEmpty(line))
                    continue;

                // Extract coordinates with error handling
                double x = 0, y = 0, z = 0;
                try
                {
                    var mx = rx.Match(line);
                    var my = ry.Match(line);
                    var mz = rz.Match(line);

                    if (mx.Success && double.TryParse(mx.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double xVal)) x = xVal;
                    if (my.Success && double.TryParse(my.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double yVal)) y = yVal;
                    if (mz.Success && double.TryParse(mz.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double zVal)) z = zVal;
                }
                catch
                {
                    // Skip this line if parsing fails
                    continue;
                }

                if (!firstMove)
                {
                    // Calculate distance
                    double distance = Math.Sqrt(
                        Math.Pow(x - lastX, 2) +
                        Math.Pow(y - lastY, 2) +
                        Math.Pow(z - lastZ, 2)
                    );

                    // Get speed for this movement (F1 value in mm/min)
                    double speed = i < F1_list.Count ? F1_list[i] : 1000.0;

                    // Time = distance / speed * 60 (result in seconds)
                    if (speed > 0)
                        totalTime += (distance / speed) * 60;
                }

                lastX = x;
                lastY = y;
                lastZ = z;
                firstMove = false;
            }

            return totalTime; // Return time in seconds
        }

        /// <summary>
        /// Calculates the number of layers based on unique Z values.
        /// Layers are determined by counting distinct Z heights (rounded to 0.1mm precision).
        /// </summary>
        /// <param name="Z_vals">List of Z coordinate values</param>
        /// <returns>Number of unique layers</returns>
        private static int CalculateLayerCount(List<double> Z_vals)
        {
            if (Z_vals == null || Z_vals.Count == 0)
                return 0;

            // Round Z values to 0.1mm precision to group similar heights
            // This handles floating point precision issues
            var uniqueLayers = new HashSet<int>();
            const double layerPrecision = 0.1; // 0.1mm precision for layer detection

            foreach (double z in Z_vals)
            {
                // Round to nearest 0.1mm and convert to integer for HashSet
                int layerKey = (int)Math.Round(z / layerPrecision);
                uniqueLayers.Add(layerKey);
            }

            return uniqueLayers.Count;
        }

        /// <summary>
        /// Detects layer changes in movement lines.
        /// Supports both planar (Z-value increases) and non-planar printing (finds point closest above start point).
        /// </summary>
        /// <param name="movementLines">List of movement lines</param>
        /// <param name="processInfo">List to add process information to</param>
        /// <returns>List of movement line indices where layer changes occur</returns>
        private static List<int> DetectLayerChanges(List<string> movementLines, List<string> processInfo)
        {
            var layerChangeIndices = new List<int>();
            if (movementLines == null || movementLines.Count < 2)
                return layerChangeIndices;

            // Regex for coordinates
            var rx = new Regex(@"X\s*([-+]?[0-9]*\.?[0-9]+)");
            var ry = new Regex(@"Y\s*([-+]?[0-9]*\.?[0-9]+)");
            var rz = new Regex(@"Z\s*([-+]?[0-9]*\.?[0-9]+)");

            // Extract all coordinates
            var points = new List<(double x, double y, double z, int index)>();
            double lastX = 0, lastY = 0, lastZ = 0;

            for (int i = 0; i < movementLines.Count; i++)
            {
                string line = movementLines[i];
                double? xVal = TryMatchValue(rx, line);
                double? yVal = TryMatchValue(ry, line);
                double? zVal = TryMatchValue(rz, line);

                if (xVal.HasValue) lastX = xVal.Value;
                if (yVal.HasValue) lastY = yVal.Value;
                if (zVal.HasValue) lastZ = zVal.Value;

                points.Add((lastX, lastY, lastZ, i));
            }

            if (points.Count < 2)
                return layerChangeIndices;

            // Lines from Robot Program carry the layer of the slicer (" ; layer 12"): use it. That is
            // the only way that is right for every kind of layer, flat, non-planar or multi-axis.
            var rl = new Regex(@";\s*layer\s+(-?\d+)", RegexOptions.IgnoreCase);
            var tags = new List<int>(movementLines.Count);
            foreach (var line in movementLines) { var mt = rl.Match(line); if (!mt.Success) break; tags.Add(int.Parse(mt.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)); }
            if (tags.Count == movementLines.Count)
            {
                for (int i = 1; i < tags.Count; i++) if (tags[i] != tags[i - 1]) layerChangeIndices.Add(i);
                processInfo.Add($"Layers taken from the slicer: {layerChangeIndices.Count + 1} layers (the robot lines carry their layer)");
                return layerChangeIndices;
            }

            // Determine if printing is planar or non-planar
            bool isPlanar = IsPlanarPrinting(points);
            processInfo.Add(isPlanar ? "Detected planar printing (layer detection by Z changes)" : "Detected non-planar printing (layer detection by return to start area)");

            if (isPlanar)
            {
                // Planar: a layer is a stretch of points at one height. The ramp between two
                // layers is a few single points at heights of their own; it belongs to the
                // new layer, so the change sits on the first point that leaves the old height.
                // The size of the single steps does not matter (a ramp may end 0.1 mm below
                // the next layer), only that the path settles at another height.
                const double zTolerance = 0.1; // "same height"
                const int minPointsInLayer = 5; // fewer points at one height are ramp, lift or travel

                // the first level is where the path first stays at one height: the way in from above is no layer
                int start = 0;
                while (start + minPointsInLayer < points.Count && !Enumerable.Range(start, minPointsInLayer).All(j => Math.Abs(points[j].z - points[start].z) < zTolerance)) start++;
                double levelZ = points[start].z;
                int lastOnLevel = start;
                int i = start + 1;
                while (i < points.Count)
                {
                    double z = points[i].z;
                    if (Math.Abs(z - levelZ) < zTolerance)
                    {
                        lastOnLevel = i;
                        i++;
                        continue;
                    }
                    int run = 1;
                    while (i + run < points.Count && Math.Abs(points[i + run].z - z) < zTolerance) run++;
                    if (run >= minPointsInLayer)
                    {
                        int change = lastOnLevel + 1;
                        layerChangeIndices.Add(change);
                        processInfo.Add($"Layer change detected at movement {change}: Z {levelZ:F3} -> {z:F3} ({run} points at new Z)");
                        levelZ = z;
                        lastOnLevel = i + run - 1;
                    }
                    i += run;
                }
            }
            else
            {
                // Non-planar or multi-axis without layer numbers (e.g. lines from the Robots plug-in):
                // a layer is one round. It ends where the path comes back, in 3D, close to where the
                // round began, after it has been far away from there. The change is put on the point
                // of the closest approach. Works for tilted layers too, where neither Z nor XY repeat.
                const double near = 6.0;   // mm: the next round starts within this distance (a layer height plus the seam)
                const double away = 30.0;  // mm: the path must have left the start this far
                // A round starts where the path first passes over a place it has been before (way in,
                // skirt and brim do not come back to it): a grid finds that quickly. If a round does
                // not come back to its start within one and a half times the length of the first
                // round (the skirt, a brim), the search starts again from there.
                var cum = new double[points.Count];
                for (int i = 1; i < points.Count; i++) cum[i] = cum[i - 1] + Dist3(points[i], points[i - 1]);
                Func<(double x, double y, double z, int index), (int, int, int)> cellOf = q => ((int)Math.Floor(q.x / near), (int)Math.Floor(q.y / near), (int)Math.Floor(q.z / near));
                Func<int, (int i, int j)> revisit = from =>
                {
                    var grid = new Dictionary<(int, int, int), List<int>>();
                    for (int i = from; i < points.Count; i++)
                    {
                        var c = cellOf(points[i]);
                        for (int dx = -1; dx <= 1; dx++)
                            for (int dy = -1; dy <= 1; dy++)
                                for (int dz = -1; dz <= 1; dz++)
                                    if (grid.TryGetValue((c.Item1 + dx, c.Item2 + dy, c.Item3 + dz), out var cellList))
                                        foreach (int j in cellList)
                                            if (cum[i] - cum[j] > 4 * away && Dist3(points[i], points[j]) < near) return (i, j);
                        if (!grid.TryGetValue(c, out var own)) grid[c] = own = new List<int>();
                        own.Add(i);
                    }
                    return (-1, -1);
                };
                var hit = revisit(0);
                if (hit.i > 0)
                {
                    int startIdx = hit.j, seenFrom = hit.i;
                    double roundLen = cum[hit.i] - cum[hit.j];
                    bool left = false; double best = double.MaxValue; int bestIdx = -1;
                    for (int i = startIdx + 1; i < points.Count; i++)
                    {
                        double d = Dist3(points[i], points[startIdx]);
                        if (bestIdx < 0 && cum[i] - cum[startIdx] > 1.5 * roundLen + 2 * away)
                        {
                            // this start was not the start of a layer (a skirt): look again from here
                            var again = revisit(seenFrom + 1);
                            if (again.i < 0) break;
                            startIdx = again.j; seenFrom = again.i; roundLen = cum[again.i] - cum[again.j];
                            left = false; best = double.MaxValue; bestIdx = -1; i = startIdx; continue;
                        }
                        if (!left) { if (d > away) left = true; continue; }
                        if (d < near)
                        {
                            if (d < best) { best = d; bestIdx = i; }
                            continue;
                        }
                        if (bestIdx > 0)
                        {
                            layerChangeIndices.Add(bestIdx);
                            roundLen = Math.Max(roundLen, cum[bestIdx] - cum[startIdx]);
                            startIdx = bestIdx; seenFrom = bestIdx; left = false; best = double.MaxValue; bestIdx = -1;
                            i = startIdx;
                        }
                    }
                }
                processInfo.Add($"Non-planar layers found by the path coming back to where its round began: {layerChangeIndices.Count + 1}");
            }

            return layerChangeIndices;
        }

        private static double Dist3((double x, double y, double z, int index) a, (double x, double y, double z, int index) b)
            => Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y) + (a.z - b.z) * (a.z - b.z));

        /// <summary>
        /// Determines if printing is planar (flat layers) or non-planar (continuous Z changes).
        /// Planar: Z values form distinct levels
        /// Non-planar: Z values change continuously
        /// </summary>
        private static bool IsPlanarPrinting(List<(double x, double y, double z, int index)> points)
        {
            if (points.Count < 10)
                return true; // Default to planar for small datasets

            // Calculate Z value variance
            var zValues = points.Select(p => p.z).ToList();
            double zMin = zValues.Min();
            double zMax = zValues.Max();
            double zRange = zMax - zMin;
            
            if (zRange < 0.1)
                return true; // All at same height = planar

            // Planar: nearly every point lies in a run of at least five points at one height (the
            // layers); only ramps, lifts and travel moves do not. Non-planar and multi-axis paths
            // change height all the time, also when they go up only (a tilted spiral).
            int inRuns = 0, i0 = 0;
            for (int i = 1; i <= points.Count; i++)
            {
                if (i < points.Count && Math.Abs(points[i].z - points[i0].z) < 0.1) continue;
                if (i - i0 >= 5) inRuns += i - i0;
                i0 = i;
            }
            return inRuns >= 0.8 * points.Count;
        }

        /// <summary>
        /// Gets the appropriate subroutine name for a given layer type.
        /// </summary>
        /// <param name="layerType">Layer type (SKIRT, SKIN, WALL, INFILL, etc.)</param>
        /// <returns>Subroutine filename or empty string if no match</returns>
        private static string GetSubroutineForLayerType(string layerType)
        {
            if (string.IsNullOrEmpty(layerType))
                return "";
                
            string typeUpper = layerType.ToUpper();
            
            if (typeUpper.Contains("SKIRT") || typeUpper.Contains("SUPPORT-INTERFACE"))
                return "skirt_sub.nc";
            else if (typeUpper.Contains("SKIN"))
                return "skin_sub.nc";
            else if (typeUpper.Contains("WALL") || typeUpper.Contains("BRIDGE"))
                return "wall_sub.nc";
            else if (typeUpper.Contains("INFILL"))
                return "infill_sub.nc";
            else if (typeUpper.Contains("RETRACT"))
                return "retract_sub.nc";
            else
                return ""; // Unknown type, no subroutine
        }

        /// <summary>
        /// Generates a footer comment with generator information, timestamp, and version.
        /// </summary>
        /// <returns>Footer comment line</returns>
        public static string GenerateFooterComment()
        {
            // Get current timestamp in ISO 8601 format with timezone
            DateTime now = DateTime.Now;
            string timestamp = now.ToString("yyyy-MM-ddTHH:mm:ss");
            TimeSpan offset = TimeZoneInfo.Local.GetUtcOffset(now);
            string timezone = $"{(offset.Hours >= 0 ? "+" : "")}{offset.Hours:D2}:{offset.Minutes:D2}";
            
            string version = "1.0.0"; // Version can be updated as needed
            
            return $"; DXR generated by LARGERslicer FH Muenster Moritz Wesseler - {timestamp} UTC({timezone}) Postprocessor {version}";
        }
    }
}

