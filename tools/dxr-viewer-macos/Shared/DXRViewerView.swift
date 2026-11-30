import AppKit

/// The path drawing: drag to turn, right-drag or Option-drag to move, scroll or pinch to zoom,
/// double click to reset, arrow keys for the layers, T / F / I for top, front and iso view.
final class DXRCanvasView: NSView {
    var program: DXRProgram? { didSet { camera = .iso; needsDisplay = true } }
    var camera = DXRCamera.iso { didSet { needsDisplay = true } }
    var upToLayer = Int.max { didSet { needsDisplay = true } }
    var showTravel = true { didSet { needsDisplay = true } }
    var showInfo = true { didSet { needsDisplay = true } }
    var onLayerStep: ((Int) -> Void)?
    var message: String? { didSet { needsDisplay = true } }

    override var acceptsFirstResponder: Bool { true }
    override var isOpaque: Bool { true }

    private var isDark: Bool { effectiveAppearance.bestMatch(from: [.darkAqua, .aqua]) == .darkAqua }

    override func draw(_ dirtyRect: NSRect) {
        guard let ctx = NSGraphicsContext.current?.cgContext else { return }
        let dark = isDark
        ctx.setFillColor(dark ? CGColor(red: 0.11, green: 0.12, blue: 0.13, alpha: 1) : CGColor(red: 0.975, green: 0.975, blue: 0.97, alpha: 1))
        ctx.fill(bounds)
        guard let p = program else {
            drawText([(message ?? Lang.t("Reading …", "Lese …"), true, nil)], at: CGPoint(x: 16, y: bounds.maxY - 16))
            return
        }
        var o = DXRDrawOptions()
        o.upToLayer = upToLayer
        o.showTravel = showTravel
        o.dark = dark
        o.lineWidth = 1.1
        if p.segmentCount == 0 {
            drawText([(Lang.t("No moves found in this file.", "Keine Bewegungen in dieser Datei gefunden."), true, nil)], at: CGPoint(x: 16, y: bounds.maxY - 16))
            return
        }
        DXRRenderer.draw(p, in: ctx, rect: bounds, camera: camera, options: o)
        if showInfo { drawText(infoLines(p), at: CGPoint(x: 14, y: bounds.maxY - 12)) }
    }

    private func infoLines(_ p: DXRProgram) -> [(String, Bool, NSColor?)] {
        var l: [(String, Bool, NSColor?)] = []
        l.append((p.name, true, nil))
        var kind = p.format
        if !p.machine.isEmpty { kind += " · " + p.machine }
        let layers = p.headerLayers ?? p.layerCount
        kind += " · " + Fmt.n(Double(p.moves), 0) + Lang.t(" moves", " Bewegungen") + " · " + Fmt.n(Double(layers), 0) + Lang.t(" layers", " Layer")
        l.append((kind, false, nil))
        let s = p.maxP - p.minP
        l.append((Lang.t("Size ", "Größe ") + Fmt.n(Double(s.x), 0) + " × " + Fmt.n(Double(s.y), 0) + " × " + Fmt.n(Double(s.z), 0) + " mm · Z " + Fmt.n(Double(p.minP.z), 1) + " – " + Fmt.n(Double(p.maxP.z), 1) + " mm", false, nil))
        var t = Lang.t("Print ", "Druck ") + Fmt.length(p.printLength) + " · " + Lang.t("Travel ", "Leerweg ") + Fmt.length(p.travelLength) + " · "
        if let f = p.fileSeconds { t += Lang.t("Time ", "Zeit ") + Fmt.time(f) + Lang.t(" (file)", " (Datei)") }
        else { t += Lang.t("Time about ", "Zeit etwa ") + Fmt.time(p.seconds) }
        l.append((t, false, nil))
        var temps: [String] = []
        if let n = p.nozzleTemp { temps.append(Lang.t("Nozzle ", "Düse ") + Fmt.n(n, 0) + " °C") }
        if let b = p.bedTemp { temps.append(Lang.t("Bed ", "Bett ") + Fmt.n(b, 0) + " °C") }
        if let f = p.fan { temps.append(Lang.t("Fan ", "Lüfter ") + Fmt.n(f, 0)) }
        if !temps.isEmpty { l.append((temps.joined(separator: " · "), false, nil)) }
        if p.tilted { l.append((Lang.t("Tilted tool (A B C): shown is the tool tip.", "Gekipptes Werkzeug (A B C): gezeigt ist die Werkzeugspitze."), false, .systemOrange)) }
        if p.badNumbers > 0 { l.append((Fmt.n(Double(p.badNumbers), 0) + Lang.t(" values are not numbers (NaN): do not print.", " Werte sind keine Zahlen (NaN): nicht drucken."), false, .systemRed)) }
        if p.belowZero > 0 { l.append((Fmt.n(Double(p.belowZero), 0) + Lang.t(" print moves below Z 0.", " Druckbewegungen unter Z 0."), false, .systemRed)) }
        for w in p.weberProblems { l.append(("Weber: " + w, false, .systemRed)) }
        if p.printMoves == 0 { l.append((Lang.t("No move extrudes material.", "Keine Bewegung fördert Material."), false, .systemOrange)) }
        return l
    }

    private func drawText(_ lines: [(String, Bool, NSColor?)], at origin: CGPoint) {
        var y = origin.y
        for (s, bold, color) in lines {
            let font = bold ? NSFont.systemFont(ofSize: 13, weight: .semibold) : NSFont.systemFont(ofSize: 11.5)
            let attrs: [NSAttributedString.Key: Any] = [.font: font, .foregroundColor: color ?? (bold ? NSColor.labelColor : NSColor.secondaryLabelColor)]
            let a = NSAttributedString(string: s, attributes: attrs)
            y -= a.size().height + 2
            a.draw(at: CGPoint(x: origin.x, y: y))
        }
    }

    // MARK: interaction

    private var lastDrag = CGPoint.zero

    override func mouseDown(with event: NSEvent) {
        window?.makeFirstResponder(self)
        lastDrag = convert(event.locationInWindow, from: nil)
        if event.clickCount == 2 { camera = .iso }
    }

    override func mouseDragged(with event: NSEvent) {
        let pt = convert(event.locationInWindow, from: nil)
        let d = CGPoint(x: pt.x - lastDrag.x, y: pt.y - lastDrag.y)
        lastDrag = pt
        if event.modifierFlags.contains(.option) || event.modifierFlags.contains(.shift) { pan(d); return }
        var c = camera
        c.yaw -= Double(d.x) * 0.01
        c.pitch = min(.pi / 2, max(-0.2, c.pitch - Double(d.y) * 0.01))
        camera = c
    }

    override func rightMouseDown(with event: NSEvent) { lastDrag = convert(event.locationInWindow, from: nil) }
    override func rightMouseDragged(with event: NSEvent) {
        let pt = convert(event.locationInWindow, from: nil)
        pan(CGPoint(x: pt.x - lastDrag.x, y: pt.y - lastDrag.y))
        lastDrag = pt
    }

    private func pan(_ d: CGPoint) {
        var c = camera
        c.pan = CGPoint(x: c.pan.x + d.x, y: c.pan.y + d.y)
        camera = c
    }

    override func scrollWheel(with event: NSEvent) {
        if event.hasPreciseScrollingDeltas && event.momentumPhase == [] && event.phase == [] && !event.modifierFlags.contains(.command) {
            // plain trackpad swipe without phase: treat as zoom too
        }
        let dy = event.hasPreciseScrollingDeltas ? event.scrollingDeltaY * 0.01 : event.scrollingDeltaY * 0.1
        zoom(by: exp(Double(dy)))
    }

    override func magnify(with event: NSEvent) { zoom(by: 1 + Double(event.magnification)) }

    private func zoom(by f: Double) {
        var c = camera
        c.zoom = min(60, max(0.1, c.zoom * f))
        camera = c
    }

    override func keyDown(with event: NSEvent) {
        switch event.charactersIgnoringModifiers?.lowercased() {
        case "t": camera = .top
        case "f": camera = .front
        case "i": camera = .iso
        default:
            switch event.keyCode {
            case 126, 124: onLayerStep?(1)     // up, right
            case 125, 123: onLayerStep?(-1)    // down, left
            default: super.keyDown(with: event)
            }
        }
    }
}

/// Canvas with a layer slider and a travel switch underneath.
final class DXRViewerView: NSView {
    let canvas = DXRCanvasView()
    private let slider = NSSlider(value: 1, minValue: 0, maxValue: 1, target: nil, action: nil)
    private let label = NSTextField(labelWithString: "")
    private let travel = NSButton(checkboxWithTitle: Lang.t("Travel", "Leerwege"), target: nil, action: nil)
    private let bar = NSVisualEffectView()

    var program: DXRProgram? {
        didSet {
            canvas.program = program
            let n = max((program?.layerCount ?? 1) - 1, 0)
            slider.minValue = 0
            slider.maxValue = Double(max(n, 1))
            slider.doubleValue = Double(n)
            slider.isEnabled = n > 0
            if n > 0 { slider.numberOfTickMarks = 0; slider.allowsTickMarkValuesOnly = false }
            layerChanged()
        }
    }

    override init(frame: NSRect) {
        super.init(frame: frame)
        setup()
    }

    required init?(coder: NSCoder) {
        super.init(coder: coder)
        setup()
    }

    private func setup() {
        bar.material = .headerView
        bar.blendingMode = .withinWindow
        for v in [canvas, bar] as [NSView] { v.translatesAutoresizingMaskIntoConstraints = false; addSubview(v) }
        for v in [slider, label, travel] as [NSView] { v.translatesAutoresizingMaskIntoConstraints = false; bar.addSubview(v) }
        slider.target = self
        slider.action = #selector(sliderMoved)
        slider.isContinuous = true
        travel.state = .on
        travel.target = self
        travel.action = #selector(travelToggled)
        label.font = .monospacedDigitSystemFont(ofSize: 11.5, weight: .regular)
        label.textColor = .secondaryLabelColor
        label.setContentHuggingPriority(.required, for: .horizontal)
        label.setContentCompressionResistancePriority(.required, for: .horizontal)
        NSLayoutConstraint.activate([
            canvas.leadingAnchor.constraint(equalTo: leadingAnchor),
            canvas.trailingAnchor.constraint(equalTo: trailingAnchor),
            canvas.topAnchor.constraint(equalTo: topAnchor),
            canvas.bottomAnchor.constraint(equalTo: bar.topAnchor),
            bar.leadingAnchor.constraint(equalTo: leadingAnchor),
            bar.trailingAnchor.constraint(equalTo: trailingAnchor),
            bar.bottomAnchor.constraint(equalTo: bottomAnchor),
            bar.heightAnchor.constraint(equalToConstant: 36),
            label.leadingAnchor.constraint(equalTo: bar.leadingAnchor, constant: 12),
            label.centerYAnchor.constraint(equalTo: bar.centerYAnchor),
            label.widthAnchor.constraint(greaterThanOrEqualToConstant: 170),
            slider.leadingAnchor.constraint(equalTo: label.trailingAnchor, constant: 10),
            slider.centerYAnchor.constraint(equalTo: bar.centerYAnchor),
            travel.leadingAnchor.constraint(equalTo: slider.trailingAnchor, constant: 12),
            travel.trailingAnchor.constraint(equalTo: bar.trailingAnchor, constant: -12),
            travel.centerYAnchor.constraint(equalTo: bar.centerYAnchor),
        ])
        canvas.onLayerStep = { [weak self] d in
            guard let self = self else { return }
            self.slider.doubleValue = min(self.slider.maxValue, max(0, self.slider.doubleValue.rounded() + Double(d)))
            self.layerChanged()
        }
        layerChanged()
    }

    @objc private func sliderMoved() { layerChanged() }
    @objc private func travelToggled() { canvas.showTravel = travel.state == .on }

    private func layerChanged() {
        guard let p = program, p.layerCount > 0 else { label.stringValue = ""; return }
        let l = Int(slider.doubleValue.rounded())
        let last = p.layerCount - 1
        canvas.upToLayer = l >= last ? Int.max : l
        let z = l < p.layerTop.count ? Double(p.layerTop[l]) : 0
        label.stringValue = Lang.t("Layer ", "Layer ") + "\(l + 1) / \(p.layerCount) · Z " + Fmt.n(z, 1) + " mm"
    }
}
