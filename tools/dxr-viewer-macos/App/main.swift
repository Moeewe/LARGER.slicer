import AppKit
import UniformTypeIdentifiers

/// LARGER DXR Viewer: opens .dxr files (double click, drag onto the Dock icon, File > Open) and
/// carries the Quick Look extensions for Finder.
///
/// Test mode without a window: `LARGER DXR Viewer --render <file.dxr> <out.png> [width height] [layer]`
/// draws the viewer into a PNG and quits.

final class AppDelegate: NSObject, NSApplicationDelegate {
    private var windows: [NSWindow] = []
    private var welcome: NSWindow?

    func applicationDidFinishLaunching(_ note: Notification) {
        buildMenu()
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.3) {
            if self.windows.isEmpty { self.showWelcome() }
        }
    }

    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool { true }

    func application(_ application: NSApplication, open urls: [URL]) {
        for u in urls { open(u) }
    }

    func open(_ url: URL) {
        welcome?.close(); welcome = nil
        let viewer = DXRViewerView(frame: NSRect(x: 0, y: 0, width: 1100, height: 760))
        let w = NSWindow(contentRect: viewer.frame, styleMask: [.titled, .closable, .miniaturizable, .resizable], backing: .buffered, defer: false)
        w.contentView = viewer
        w.title = url.lastPathComponent
        w.representedURL = url
        w.isReleasedWhenClosed = false
        w.setFrameAutosaveName("DXRViewer")
        if windows.count > 0, let last = windows.last { w.setFrameTopLeftPoint(NSPoint(x: last.frame.minX + 24, y: last.frame.maxY - 24)) } else { w.center() }
        windows.append(w)
        w.makeKeyAndOrderFront(nil)
        NSDocumentController.shared.noteNewRecentDocumentURL(url)
        DispatchQueue.global(qos: .userInitiated).async {
            do {
                let p = try DXRProgram.load(url: url)
                DispatchQueue.main.async { viewer.program = p; w.makeFirstResponder(viewer.canvas) }
            } catch {
                DispatchQueue.main.async { viewer.canvas.message = error.localizedDescription }
            }
        }
    }

    @objc func openDocument(_ sender: Any?) {
        let panel = NSOpenPanel()
        panel.allowsMultipleSelection = true
        panel.allowedContentTypes = ["dxr", "gcode", "nc", "gco"].compactMap { UTType(filenameExtension: $0) }
        if panel.runModal() == .OK { for u in panel.urls { open(u) } }
    }

    private func showWelcome() {
        let w = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 520, height: 260), styleMask: [.titled, .closable], backing: .buffered, defer: false)
        w.title = "LARGER DXR Viewer"
        w.isReleasedWhenClosed = false
        let text = NSTextField(wrappingLabelWithString: Lang.t(
            "Open a .dxr file (File > Open, or drag it onto this app).\n\nIn Finder: select a .dxr file and press the space bar for a preview. The file icons show the path.\n\nIn the preview and here: drag to turn, Option-drag to move, scroll to zoom, arrow keys for the layers, T top, F front, I iso, double click resets.",
            "Öffne eine .dxr-Datei (Ablage > Öffnen oder auf dieses Programm ziehen).\n\nIm Finder: .dxr-Datei auswählen und Leertaste drücken, dann kommt die Vorschau. Die Dateisymbole zeigen den Pfad.\n\nIn der Vorschau und hier: ziehen dreht, mit Wahltaste verschieben, scrollen zoomt, Pfeiltasten für die Layer, T oben, F vorne, I schräg, Doppelklick setzt zurück."))
        let button = NSButton(title: Lang.t("Open …", "Öffnen …"), target: self, action: #selector(openDocument(_:)))
        button.keyEquivalent = "\r"
        let stack = NSStackView(views: [text, button])
        stack.orientation = .vertical
        stack.alignment = .leading
        stack.spacing = 16
        stack.edgeInsets = NSEdgeInsets(top: 20, left: 20, bottom: 20, right: 20)
        w.contentView = stack
        w.center()
        w.makeKeyAndOrderFront(nil)
        welcome = w
    }

    private func buildMenu() {
        let main = NSMenu()
        let appItem = NSMenuItem()
        main.addItem(appItem)
        let appMenu = NSMenu()
        appMenu.addItem(withTitle: Lang.t("About LARGER DXR Viewer", "Über LARGER DXR Viewer"), action: #selector(NSApplication.orderFrontStandardAboutPanel(_:)), keyEquivalent: "")
        appMenu.addItem(.separator())
        appMenu.addItem(withTitle: Lang.t("Hide", "Ausblenden"), action: #selector(NSApplication.hide(_:)), keyEquivalent: "h")
        appMenu.addItem(withTitle: Lang.t("Quit", "Beenden"), action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
        appItem.submenu = appMenu
        let fileItem = NSMenuItem()
        main.addItem(fileItem)
        let fileMenu = NSMenu(title: Lang.t("File", "Ablage"))
        fileMenu.addItem(withTitle: Lang.t("Open …", "Öffnen …"), action: #selector(openDocument(_:)), keyEquivalent: "o")
        fileMenu.addItem(withTitle: Lang.t("Close", "Schließen"), action: #selector(NSWindow.performClose(_:)), keyEquivalent: "w")
        fileItem.submenu = fileMenu
        let winItem = NSMenuItem()
        main.addItem(winItem)
        let winMenu = NSMenu(title: Lang.t("Window", "Fenster"))
        winMenu.addItem(withTitle: Lang.t("Minimize", "Im Dock ablegen"), action: #selector(NSWindow.performMiniaturize(_:)), keyEquivalent: "m")
        winItem.submenu = winMenu
        NSApp.windowsMenu = winMenu
        NSApp.mainMenu = main
    }
}

/// --render in.dxr out.png [w h] [layer]
func renderToFile(_ args: [String]) -> Int32 {
    guard args.count >= 2 else { print("usage: --render in.dxr out.png [width height] [layer]"); return 2 }
    let w = args.count >= 4 ? Double(args[2]) ?? 1200 : 1200
    let h = args.count >= 4 ? Double(args[3]) ?? 800 : 800
    do {
        let start = Date()
        let p = try DXRProgram.load(url: URL(fileURLWithPath: args[0]))
        let parse = Date().timeIntervalSince(start)
        let v = DXRViewerView(frame: NSRect(x: 0, y: 0, width: w, height: h))
        v.appearance = NSAppearance(named: .aqua)
        v.program = p
        if args.count >= 5, let l = Int(args[4]) { v.canvas.upToLayer = l }
        v.layoutSubtreeIfNeeded()
        guard let rep = v.bitmapImageRepForCachingDisplay(in: v.bounds) else { return 1 }
        v.cacheDisplay(in: v.bounds, to: rep)
        try rep.representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: args[1]))
        // thumbnail beside it
        let side = 256
        if let ctx = CGContext(data: nil, width: side, height: side, bitsPerComponent: 8, bytesPerRow: 0, space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.premultipliedLast.rawValue) {
            DXRRenderer.drawThumbnail(p, in: ctx, size: CGSize(width: side, height: side))
            if let img = ctx.makeImage() {
                let r = NSBitmapImageRep(cgImage: img)
                try r.representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: args[1].replacingOccurrences(of: ".png", with: "-thumb.png")))
            }
        }
        print("\(p.name): \(p.format) \(p.machine) lines \(p.lines) moves \(p.moves) print \(p.printMoves) layers \(p.layerCount) header \(p.headerLayers.map(String.init) ?? "-") printLen \(Int(p.printLength)) travel \(Int(p.travelLength)) time \(Int(p.seconds)) file \(p.fileSeconds.map { String(Int($0)) } ?? "-") temps \(p.nozzleTemp ?? 0)/\(p.bedTemp ?? 0) fan \(p.fan ?? 0) bad \(p.badNumbers) below0 \(p.belowZero) tilted \(p.tilted) bbox \(p.minP) \(p.maxP) parse \(String(format: "%.2f", parse)) s")
        return 0
    } catch {
        print("error: \(error.localizedDescription)")
        return 1
    }
}

let args = Array(CommandLine.arguments.dropFirst())
if let i = args.firstIndex(of: "--render") {
    _ = NSApplication.shared
    exit(renderToFile(Array(args[(i + 1)...])))
}
let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.setActivationPolicy(.regular)
app.run()
