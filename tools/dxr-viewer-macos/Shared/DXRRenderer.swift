import CoreGraphics
import Foundation
import simd

struct DXRCamera {
    var yaw: Double = -0.65
    var pitch: Double = 0.95      // 0 = from the side, pi/2 = from above
    var zoom: Double = 1
    var pan = CGPoint.zero

    static let iso = DXRCamera()
    static let top = DXRCamera(yaw: 0, pitch: .pi / 2)
    static let front = DXRCamera(yaw: 0, pitch: 0.12)
}

struct DXRDrawOptions {
    /// Last layer shown (0-based); Int.max = all.
    var upToLayer = Int.max
    var showTravel = true
    var lineWidth: CGFloat = 1
    var dark = false
    var grid = true
}

enum DXRRenderer {
    // layer colours: blue, teal, amber, red (bottom to top)
    private static let stops: [SIMD3<Double>] = [
        SIMD3(0.16, 0.42, 0.86), SIMD3(0.10, 0.66, 0.64), SIMD3(0.96, 0.66, 0.16), SIMD3(0.86, 0.24, 0.22)
    ]

    static func color(_ t: Double, alpha: CGFloat) -> CGColor {
        let x = min(max(t, 0), 1) * Double(stops.count - 1)
        let i = min(Int(x), stops.count - 2)
        let f = x - Double(i)
        let c = stops[i] * (1 - f) + stops[i + 1] * f
        return CGColor(red: c.x, green: c.y, blue: c.z, alpha: alpha)
    }

    struct Projection {
        let cosY, sinY, cosP, sinP, scale: Double
        let center: SIMD3<Double>
        let origin: CGPoint

        init(_ p: DXRProgram, _ cam: DXRCamera, _ rect: CGRect) {
            cosY = cos(cam.yaw); sinY = sin(cam.yaw); cosP = cos(cam.pitch); sinP = sin(cam.pitch)
            let lo = SIMD3<Double>(Double(p.minP.x), Double(p.minP.y), Double(p.minP.z))
            let hi = SIMD3<Double>(Double(p.maxP.x), Double(p.maxP.y), Double(p.maxP.z))
            center = (lo + hi) / 2
            // fit the box as seen from this camera
            var minX = Double.greatestFiniteMagnitude, maxX = -minX, minY = minX, maxY = -minX
            for i in 0..<8 {
                let c = SIMD3<Double>(i & 1 == 0 ? lo.x : hi.x, i & 2 == 0 ? lo.y : hi.y, i & 4 == 0 ? lo.z : hi.z) - center
                let u = c.x * cosY - c.y * sinY
                let v = c.x * sinY + c.y * cosY
                let y = c.z * cosP + v * sinP
                minX = min(minX, u); maxX = max(maxX, u); minY = min(minY, y); maxY = max(maxY, y)
            }
            let w = max(maxX - minX, 1), h = max(maxY - minY, 1)
            scale = min(Double(rect.width) * 0.86 / w, Double(rect.height) * 0.80 / h) * cam.zoom
            let off = CGPoint(x: -(minX + maxX) / 2 * scale, y: -(minY + maxY) / 2 * scale)
            origin = CGPoint(x: rect.midX + off.x + cam.pan.x, y: rect.midY + off.y + cam.pan.y)
        }

        @inline(__always) func point(_ q: SIMD3<Float>) -> CGPoint {
            let x = Double(q.x) - center.x, y = Double(q.y) - center.y, z = Double(q.z) - center.z
            let u = x * cosY - y * sinY
            let v = x * sinY + y * cosY
            return CGPoint(x: origin.x + u * scale, y: origin.y + (z * cosP + v * sinP) * scale)
        }
    }

    static func draw(_ p: DXRProgram, in ctx: CGContext, rect: CGRect, camera: DXRCamera, options o: DXRDrawOptions) {
        guard p.segmentCount > 0 else { return }
        let proj = Projection(p, camera, rect)
        ctx.saveGState()
        ctx.clip(to: rect)
        ctx.setLineCap(.round)
        ctx.setLineJoin(.round)

        if o.grid { drawGrid(p, ctx, proj, dark: o.dark) }

        let lastLayer = max(p.layerCount - 1, 0)
        let upTo = min(o.upToLayer, lastLayer)
        let showingAll = upTo >= lastLayer
        let buckets = max(1, min(48, p.layerCount))

        // travel moves
        if o.showTravel {
            let path = CGMutablePath()
            var last = CGPoint(x: CGFloat.nan, y: 0)
            for i in 0..<p.segmentCount where !p.isPrint[i] && Int(p.layer[i]) <= upTo {
                let s = proj.point(p.a[i]), e = proj.point(p.b[i])
                if s != last { path.move(to: s) }
                path.addLine(to: e); last = e
            }
            ctx.addPath(path)
            ctx.setStrokeColor(o.dark ? CGColor(gray: 0.75, alpha: 0.35) : CGColor(gray: 0.35, alpha: 0.35))
            ctx.setLineWidth(max(0.5, o.lineWidth * 0.5))
            ctx.setLineDash(phase: 0, lengths: [3, 3])
            ctx.strokePath()
            ctx.setLineDash(phase: 0, lengths: [])
        }

        // print moves, one path per colour band
        var paths = (0..<buckets).map { _ in CGMutablePath() }
        var lastPts = Array(repeating: CGPoint(x: CGFloat.nan, y: 0), count: buckets)
        let top = CGMutablePath()
        var lastTop = CGPoint(x: CGFloat.nan, y: 0)
        let denom = Double(max(p.layerCount - 1, 1))
        for i in 0..<p.segmentCount where p.isPrint[i] {
            let l = Int(p.layer[i])
            if l > upTo { continue }
            let s = proj.point(p.a[i]), e = proj.point(p.b[i])
            if !showingAll && l == upTo {
                if s != lastTop { top.move(to: s) }
                top.addLine(to: e); lastTop = e
                continue
            }
            let k = min(buckets - 1, Int(Double(l) / denom * Double(buckets - 1) + 0.5))
            if s != lastPts[k] { paths[k].move(to: s) }
            paths[k].addLine(to: e); lastPts[k] = e
        }
        let alpha: CGFloat = showingAll ? 0.95 : 0.45
        for k in 0..<buckets {
            ctx.addPath(paths[k])
            ctx.setStrokeColor(color(buckets == 1 ? 0 : Double(k) / Double(buckets - 1), alpha: alpha))
            ctx.setLineWidth(o.lineWidth)
            ctx.strokePath()
        }
        paths.removeAll()
        if !showingAll {
            ctx.addPath(top)
            ctx.setStrokeColor(o.dark ? CGColor(red: 1, green: 0.85, blue: 0.3, alpha: 1) : CGColor(red: 0.85, green: 0.15, blue: 0.1, alpha: 1))
            ctx.setLineWidth(o.lineWidth * 2.2)
            ctx.strokePath()
        }
        ctx.restoreGState()
    }

    private static func niceStep(_ span: Double) -> Double {
        for s in [5.0, 10, 20, 25, 50, 100, 200, 250, 500, 1000] where span / s <= 12 { return s }
        return 2000
    }

    private static func drawGrid(_ p: DXRProgram, _ ctx: CGContext, _ proj: Projection, dark: Bool) {
        let pad = max(p.maxP.x - p.minP.x, p.maxP.y - p.minP.y) * 0.08 + 5
        let x0 = Double(p.minP.x - pad), x1 = Double(p.maxP.x + pad)
        let y0 = Double(p.minP.y - pad), y1 = Double(p.maxP.y + pad)
        let z = p.minP.z
        let step = niceStep(max(x1 - x0, y1 - y0))
        let path = CGMutablePath()
        var x = (x0 / step).rounded(.up) * step
        while x <= x1 {
            path.move(to: proj.point(SIMD3(Float(x), Float(y0), z))); path.addLine(to: proj.point(SIMD3(Float(x), Float(y1), z))); x += step
        }
        var y = (y0 / step).rounded(.up) * step
        while y <= y1 {
            path.move(to: proj.point(SIMD3(Float(x0), Float(y), z))); path.addLine(to: proj.point(SIMD3(Float(x1), Float(y), z))); y += step
        }
        ctx.addPath(path)
        ctx.setStrokeColor(dark ? CGColor(gray: 1, alpha: 0.10) : CGColor(gray: 0, alpha: 0.08))
        ctx.setLineWidth(1)
        ctx.strokePath()
        // footprint of the part
        let f = CGMutablePath()
        let c = [SIMD3(p.minP.x, p.minP.y, z), SIMD3(p.maxP.x, p.minP.y, z), SIMD3(p.maxP.x, p.maxP.y, z), SIMD3(p.minP.x, p.maxP.y, z)]
        f.addLines(between: c.map { proj.point($0) }); f.closeSubpath()
        ctx.addPath(f)
        ctx.setStrokeColor(dark ? CGColor(gray: 1, alpha: 0.25) : CGColor(gray: 0, alpha: 0.22))
        ctx.strokePath()
        // axes at the corner: X red, Y green, Z blue
        let o = SIMD3(Float(x0), Float(y0), z)
        let len = Float(step)
        for (d, col) in [(SIMD3<Float>(len, 0, 0), CGColor(red: 0.85, green: 0.2, blue: 0.2, alpha: 0.9)),
                         (SIMD3<Float>(0, len, 0), CGColor(red: 0.2, green: 0.65, blue: 0.25, alpha: 0.9)),
                         (SIMD3<Float>(0, 0, len), CGColor(red: 0.2, green: 0.4, blue: 0.9, alpha: 0.9))] {
            ctx.move(to: proj.point(o)); ctx.addLine(to: proj.point(o + d))
            ctx.setStrokeColor(col); ctx.setLineWidth(2); ctx.strokePath()
        }
    }

    /// Small picture for Finder icons: white card, iso view, no grid text.
    static func drawThumbnail(_ p: DXRProgram, in ctx: CGContext, size: CGSize) {
        ctx.setFillColor(CGColor(gray: 1, alpha: 1))
        ctx.fill(CGRect(origin: .zero, size: size))
        var o = DXRDrawOptions()
        o.showTravel = false
        o.grid = false
        o.lineWidth = max(0.6, min(size.width, size.height) / 300)
        draw(p, in: ctx, rect: CGRect(origin: .zero, size: size).insetBy(dx: size.width * 0.04, dy: size.height * 0.04), camera: .iso, options: o)
    }
}
