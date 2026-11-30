import Foundation
import simd

/// A Weber .dxr program (or plain G-code) read into line segments.
///
/// Understood: N numbers, G0 to G3 (arcs as straight lines to their end), G90 / G91 word by word
/// (so "X.. Y.. Z.. G91 XE=[..*P1] G90" keeps X Y Z absolute and XE relative, as the DXR
/// postprocessor writes it), XE=[v*P1] and E=IC(v) as relative extrusion, E with M82 / M83 / G92,
/// the layer marker V.E.GLOBAL[27] = n, the subprograms L wall_sub.nc / infill_sub / skin_sub /
/// skirt_sub / support_sub, the temperature variables and the ; header lines of the DXR generator.
/// G-code layer comments ;LAYER:n and ;LAYER_CHANGE work as well.
final class DXRProgram {
    enum Role: UInt8 { case unknown = 0, wall, infill, skin, skirt, support }

    var name = ""
    var format = "G-code"
    var machine = ""

    // segments: from a[i] to b[i]
    var a: [SIMD3<Float>] = []
    var b: [SIMD3<Float>] = []
    var isPrint: [Bool] = []
    var layer: [Int32] = []
    var role: [UInt8] = []

    var layerCount = 0
    /// Highest point printed in each layer.
    var layerTop: [Float] = []
    var minP = SIMD3<Float>(repeating: 0)
    var maxP = SIMD3<Float>(repeating: 0)

    var lines = 0
    var moves = 0
    var printMoves = 0
    var printLength = 0.0
    var travelLength = 0.0
    var seconds = 0.0
    var fileSeconds: Double?
    var headerLayers: Int?
    var eTotal = 0.0
    var nozzleTemp: Double?
    var bedTemp: Double?
    var fan: Double?
    var badNumbers = 0
    var belowZero = 0
    var tilted = false
    /// Lines that end with LF only (the Weber control needs CR LF), bytes above ASCII.
    var lfOnlyLines = 0
    var nonAsciiBytes = 0

    var segmentCount: Int { a.count }

    /// What the Weber control would refuse (learned at the machine, 30.11.2026); empty = fine.
    var weberProblems: [String] {
        guard name.lowercased().hasSuffix(".dxr") else { return [] }
        var r: [String] = []
        if name.count > 45 { r.append(Lang.t("Name has \(name.count) characters: the Weber control cuts at 50 and stops. Use at most 45.", "Name hat \(name.count) Zeichen: die Weber-Steuerung kürzt bei 50 und bricht ab. Höchstens 45.")) }
        let base = (name as NSString).deletingPathExtension
        if base.range(of: "[^A-Za-z0-9_-]", options: .regularExpression) != nil { r.append(Lang.t("Name has spaces, umlauts, dots or other signs: use only A-Z 0-9 _ -.", "Name enthält Leerzeichen, Umlaute, Punkte oder andere Zeichen: nur A-Z 0-9 _ - verwenden.")) }
        if lfOnlyLines > 0 { r.append(Lang.t("Mac line ends (LF): the Weber control needs Windows line ends (CR LF).", "Mac-Zeilenenden (LF): die Weber-Steuerung braucht Windows-Zeilenenden (CR LF).")) }
        if nonAsciiBytes > 0 { r.append(Lang.t("\(nonAsciiBytes) characters are not plain ASCII (umlauts, °).", "\(nonAsciiBytes) Zeichen sind kein reines ASCII (Umlaute, °).")) }
        return r
    }

    static func load(url: URL) throws -> DXRProgram {
        let data = try Data(contentsOf: url, options: .mappedIfSafe)
        let p = DXRProgram()
        p.name = url.lastPathComponent
        var parser = Parser(program: p)
        data.withUnsafeBytes { raw in
            let bytes = raw.bindMemory(to: UInt8.self)
            parser.run(bytes)
            var lf = 0, high = 0, prev: UInt8 = 0
            for c in bytes { if c == 10 && prev != 13 { lf += 1 } else if c > 126 { high += 1 }; prev = c }
            p.lfOnlyLines = lf
            p.nonAsciiBytes = high
        }
        p.finish(markers: parser.markerCount)
        if url.pathExtension.lowercased() == "dxr" { p.format = "Weber DXR" }
        return p
    }

    private func finish(markers: Int) {
        // no layer markers: a new layer starts where a print move climbs above the last layer
        if markers == 0 {
            var idx: Int32 = 0
            var top: Float = -.greatestFiniteMagnitude
            var started = false
            for i in 0..<a.count {
                if isPrint[i] {
                    let z = max(a[i].z, b[i].z)
                    if !started { started = true; top = z }
                    else if z > top + 0.05 { idx += 1; top = z }
                }
                layer[i] = idx
            }
        }
        var maxLayer: Int32 = -1
        for l in layer { if l > maxLayer { maxLayer = l } }
        layerCount = Int(maxLayer) + 1
        layerTop = Array(repeating: -.greatestFiniteMagnitude, count: max(layerCount, 0))

        var lo = SIMD3<Float>(repeating: .greatestFiniteMagnitude)
        var hi = SIMD3<Float>(repeating: -.greatestFiniteMagnitude)
        var any = false
        for i in 0..<a.count where isPrint[i] {
            lo = simd_min(lo, simd_min(a[i], b[i])); hi = simd_max(hi, simd_max(a[i], b[i])); any = true
            let l = Int(layer[i]); layerTop[l] = max(layerTop[l], max(a[i].z, b[i].z))
        }
        if !any {
            for i in 0..<a.count { lo = simd_min(lo, simd_min(a[i], b[i])); hi = simd_max(hi, simd_max(a[i], b[i])); any = true }
        }
        if any { minP = lo; maxP = hi }
        // layers without print moves take the height of the layer below
        var last: Float = minP.z
        for i in 0..<layerTop.count {
            if layerTop[i] == -.greatestFiniteMagnitude { layerTop[i] = last } else { last = layerTop[i] }
        }
    }

    // MARK: - Parser

    private struct Parser {
        let program: DXRProgram
        var cur = SIMD3<Double>(0, 0, 0)
        var absolute = true
        var relativeE = false
        var lastE = 0.0
        var feed = 1800.0
        var motion = 1
        var markerIndex: Int32 = -1
        var lastMarker: Int = Int.min
        var markerCount = 0
        var role = Role.unknown
        var known = false   // first position known

        init(program: DXRProgram) { self.program = program }

        mutating func run(_ p: UnsafeBufferPointer<UInt8>) {
            let n = p.count
            var i = 0
            while i < n {
                var j = i
                while j < n && p[j] != 10 { j += 1 }
                line(p, i, j)
                i = j + 1
            }
        }

        private static func isSpace(_ c: UInt8) -> Bool { c == 32 || c == 9 || c == 13 }
        private static func isLetter(_ c: UInt8) -> Bool { (c >= 65 && c <= 90) || (c >= 97 && c <= 122) }
        private static func isDigit(_ c: UInt8) -> Bool { c >= 48 && c <= 57 }

        private func text(_ p: UnsafeBufferPointer<UInt8>, _ s: Int, _ e: Int) -> String {
            String(decoding: UnsafeBufferPointer(rebasing: p[s..<e]), as: UTF8.self)
        }

        mutating func line(_ p: UnsafeBufferPointer<UInt8>, _ start: Int, _ end: Int) {
            var s = start, e = end
            while s < e && Parser.isSpace(p[s]) { s += 1 }
            while e > s && Parser.isSpace(p[e - 1]) { e -= 1 }
            if s >= e { return }
            program.lines += 1
            if p[s] == 59 { comment(text(p, s + 1, e)); return }   // ;
            var ce = s
            while ce < e && p[ce] != 59 { ce += 1 }
            if ce < e { comment(text(p, ce + 1, e)) }
            code(p, s, ce)
        }

        mutating func comment(_ c: String) {
            let t = c.trimmingCharacters(in: .whitespaces)
            func bracketNumber() -> Double? {
                guard let eq = t.firstIndex(where: { $0 == "=" || $0 == ":" }) else { return nil }
                let rest = t[t.index(after: eq)...].filter { "0123456789.-".contains($0) }
                return Double(rest)
            }
            let low = t.lowercased()
            if low.hasPrefix("progruntimetotal") { program.fileSeconds = bracketNumber() }
            else if low.hasPrefix("time:") { program.fileSeconds = bracketNumber() }
            else if low.hasPrefix("number of layers") { if let v = bracketNumber() { program.headerLayers = Int(v) } }
            else if low.hasPrefix("machine_type") {
                if let o = t.firstIndex(of: "["), let c = t.firstIndex(of: "]"), o < c { program.machine = String(t[t.index(after: o)..<c]) }
            }
            else if low.hasPrefix("layer:") { if let v = bracketNumber() { marker(Int(v)) } }
            else if low.hasPrefix("layer_change") { marker(markerCount + 1) }
            else if low.hasPrefix("type:") {
                if low.contains("wall") || low.contains("perimeter") { role = .wall }
                else if low.contains("skin") || low.contains("solid") || low.contains("top") || low.contains("bottom") { role = .skin }
                else if low.contains("fill") { role = .infill }
                else if low.contains("skirt") || low.contains("brim") { role = .skirt }
                else if low.contains("support") { role = .support }
            }
        }

        mutating func marker(_ value: Int) {
            if value != lastMarker { lastMarker = value; markerIndex += 1; markerCount += 1 }
        }

        mutating func variable(_ v: String) {
            guard let eq = v.firstIndex(of: "=") else { return }
            let name = v[..<eq].trimmingCharacters(in: .whitespaces).uppercased()
            let val = Double(v[v.index(after: eq)...].trimmingCharacters(in: .whitespaces))
            if name == "V.E.GLOBAL[27]", let x = val { marker(Int(x)) }
            else if name == "V.P.VAR_EXTRUDERTEMP", let x = val, x > 0, program.nozzleTemp == nil { program.nozzleTemp = x }
            else if name == "V.P.VAR_HEATBEDTEMP", let x = val, x > 0, program.bedTemp == nil { program.bedTemp = x }
            else if name == "V.P.VAR_FAN", let x = val, x > 0, program.fan == nil { program.fan = x }
        }

        mutating func sub(_ s: String) {
            let low = s.lowercased()
            if low.hasPrefix("wall") { role = .wall }
            else if low.hasPrefix("infill") { role = .infill }
            else if low.hasPrefix("skin") { role = .skin }
            else if low.hasPrefix("skirt") { role = .skirt }
            else if low.hasPrefix("support") { role = .support }
        }

        /// Reads a number at k; returns nil when there is none (NaN, text).
        private static func number(_ p: UnsafeBufferPointer<UInt8>, _ k: inout Int, _ e: Int) -> Double? {
            var i = k
            var neg = false
            if i < e && (p[i] == 45 || p[i] == 43) { neg = p[i] == 45; i += 1 }
            var v = 0.0, digits = 0
            while i < e && isDigit(p[i]) { v = v * 10 + Double(p[i] - 48); i += 1; digits += 1 }
            if i < e && (p[i] == 46 || p[i] == 44) && i + 1 < e && isDigit(p[i + 1]) {
                i += 1
                var f = 0.1
                while i < e && isDigit(p[i]) { v += Double(p[i] - 48) * f; f *= 0.1; i += 1; digits += 1 }
            }
            if digits == 0 { return nil }
            if i < e && (p[i] == 101 || p[i] == 69) {   // exponent
                var j = i + 1, eneg = false, ev = 0, ed = 0
                if j < e && (p[j] == 45 || p[j] == 43) { eneg = p[j] == 45; j += 1 }
                while j < e && isDigit(p[j]) { ev = ev * 10 + Int(p[j] - 48); j += 1; ed += 1 }
                if ed > 0 { v *= pow(10, Double(eneg ? -ev : ev)); i = j }
            }
            k = i
            return neg ? -v : v
        }

        mutating func code(_ p: UnsafeBufferPointer<UInt8>, _ s: Int, _ e: Int) {
            // V.x.y = value: a variable of the Weber control
            if p[s] == 86 && s + 1 < e && p[s + 1] == 46 { variable(text(p, s, e)); return }
            // L name.nc: a subprogram call
            if (p[s] == 76 || p[s] == 108) && s + 1 < e && p[s + 1] == 32 {
                var k = s + 1
                while k < e && Parser.isSpace(p[k]) { k += 1 }
                sub(text(p, k, e)); return
            }
            var target = cur
            var hasXYZ = false
            var hasG = false
            var g92 = false
            var ext = 0.0
            var pendingM = -1
            var k = s
            while k < e {
                let c = p[k]
                if Parser.isSpace(c) { k += 1; continue }
                if !Parser.isLetter(c) { k += 1; continue }
                // a line starting like "N180 V.E..." -> variable after the number
                if c == 86 && k + 1 < e && p[k + 1] == 46 { variable(text(p, k, e)); return }
                // "N20 L wall_sub.nc": a subprogram after the number
                if (c == 76 || c == 108) && k + 2 < e && p[k + 1] == 32 && Parser.isLetter(p[k + 2]) { sub(text(p, k + 2, e)); return }
                var kb = k
                var key: UInt32 = 0
                var len = 0
                while kb < e && Parser.isLetter(p[kb]) { key = key << 8 | UInt32(p[kb] & 0xDF); kb += 1; len += 1 }
                var m = kb
                while m < e && (Parser.isSpace(p[m]) || p[m] == 61) { m += 1 }        // spaces, =
                if m + 2 < e && (p[m] == 73 || p[m] == 65) && p[m + 1] == 67 && p[m + 2] == 40 { m += 3 }   // IC( AC(
                while m < e && (p[m] == 91 || p[m] == 40) { m += 1 }                   // [ (
                var q = m
                let value = Parser.number(p, &q, e)
                // skip the rest of the word: *P1 and the closing ] or )
                if value != nil && q < e && p[q] == 42 {
                    q += 1
                    while q < e && (Parser.isLetter(p[q]) || Parser.isDigit(p[q]) || p[q] == 46) { q += 1 }
                }
                while value != nil && q < e && (p[q] == 93 || p[q] == 41) { q += 1 }
                k = value != nil ? max(q, kb) : kb
                let X: UInt32 = 0x58, Y: UInt32 = 0x59, Z: UInt32 = 0x5A, E: UInt32 = 0x45, F: UInt32 = 0x46
                let G: UInt32 = 0x47, M: UInt32 = 0x4D, S: UInt32 = 0x53, XE: UInt32 = 0x5845
                let A: UInt32 = 0x41, B: UInt32 = 0x42, C: UInt32 = 0x43
                guard let v = value else {
                    // only real "NaN" / "Inf" values count, not words of a message (M0 Click if ready)
                    if len <= 2 && [X, Y, Z, E, F, XE].contains(key) && m < e && (p[m] | 0x20 == 110 || p[m] | 0x20 == 105) && m + 2 < e && (p[m + 1] | 0x20 == 97 || p[m + 1] | 0x20 == 110) { program.badNumbers += 1 }
                    continue
                }
                switch key {
                case G:
                    let gi = Int(v.rounded())
                    switch gi {
                    case 0, 1, 2, 3: motion = gi; hasG = true
                    case 90: absolute = true
                    case 91: absolute = false
                    case 92: g92 = true
                    default: break
                    }
                case M:
                    let mi = Int(v.rounded())
                    if mi == 82 { relativeE = false }
                    else if mi == 83 { relativeE = true }
                    else if mi == 107 { /* fan off */ }
                    else { pendingM = mi }
                case S:
                    if (pendingM == 104 || pendingM == 109), v > 0, program.nozzleTemp == nil { program.nozzleTemp = v }
                    if (pendingM == 140 || pendingM == 190), v > 0, program.bedTemp == nil { program.bedTemp = v }
                    if pendingM == 106, v > 0, program.fan == nil { program.fan = v }
                case X: target.x = absolute ? v : target.x + v; hasXYZ = true
                case Y: target.y = absolute ? v : target.y + v; hasXYZ = true
                case Z: target.z = absolute ? v : target.z + v; hasXYZ = true
                case A, B, C: if abs(v) > 0.01 { program.tilted = true }
                case E:
                    if g92 { lastE = v }
                    else if relativeE || !absolute { ext += v }
                    else { ext += v - lastE; lastE = v }
                case XE: ext += v; program.format = "Weber DXR"
                case F: if v > 0 { feed = v }
                default: break
                }
            }
            if g92 { if hasXYZ { cur = target }; return }
            guard hasXYZ, motion <= 3 else { _ = hasG; return }
            move(to: target, e: ext)
        }

        mutating func move(to t: SIMD3<Double>, e: Double) {
            let d = t - cur
            let len = (d * d).sum().squareRoot()
            if !known { known = true; cur = t; if len < 1e-9 { return } }
            if len < 1e-9 { return }
            let pr = e > 1e-9
            let pg = program
            pg.a.append(SIMD3<Float>(Float(cur.x), Float(cur.y), Float(cur.z)))
            pg.b.append(SIMD3<Float>(Float(t.x), Float(t.y), Float(t.z)))
            pg.isPrint.append(pr)
            pg.layer.append(max(markerIndex, 0))
            pg.role.append(role.rawValue)
            pg.moves += 1
            if pr { pg.printMoves += 1; pg.printLength += len; pg.eTotal += e; if t.z < -0.001 { pg.belowZero += 1 } }
            else { pg.travelLength += len }
            pg.seconds += len / max(feed, 1) * 60
            cur = t
        }
    }
}

enum Lang {
    static let german = Locale.preferredLanguages.first?.lowercased().hasPrefix("de") ?? false
    static func t(_ en: String, _ de: String) -> String { german ? de : en }
}

enum Fmt {
    static func n(_ v: Double, _ digits: Int = 1) -> String {
        let f = NumberFormatter()
        f.minimumFractionDigits = 0
        f.maximumFractionDigits = digits
        f.locale = Locale.current
        return f.string(from: NSNumber(value: v)) ?? String(v)
    }
    static func time(_ s: Double) -> String {
        let t = Int(s.rounded())
        let h = t / 3600, m = (t % 3600) / 60, sec = t % 60
        return h > 0 ? String(format: "%d:%02d:%02d h", h, m, sec) : String(format: "%d:%02d min", m, sec)
    }
    static func length(_ mm: Double) -> String { mm >= 1000 ? n(mm / 1000, 1) + " m" : n(mm, 0) + " mm" }
}
