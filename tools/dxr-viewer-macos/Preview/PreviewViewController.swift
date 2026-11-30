import Cocoa
import Quartz

/// Quick Look (space bar in Finder): the path of a .dxr file with layer slider.
class PreviewViewController: NSViewController, QLPreviewingController {
    private let viewer = DXRViewerView(frame: NSRect(x: 0, y: 0, width: 960, height: 680))

    override func loadView() {
        view = viewer
        preferredContentSize = NSSize(width: 960, height: 680)
    }

    func preparePreviewOfFile(at url: URL, completionHandler handler: @escaping (Error?) -> Void) {
        DispatchQueue.global(qos: .userInitiated).async {
            do {
                let p = try DXRProgram.load(url: url)
                DispatchQueue.main.async { self.viewer.program = p; handler(nil) }
            } catch {
                DispatchQueue.main.async { handler(error) }
            }
        }
    }
}
