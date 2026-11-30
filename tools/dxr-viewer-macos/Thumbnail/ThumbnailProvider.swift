import AppKit
import QuickLookThumbnailing

/// Finder icon of a .dxr file: the printed path seen from the side at an angle.
class ThumbnailProvider: QLThumbnailProvider {
    override func provideThumbnail(for request: QLFileThumbnailRequest, _ handler: @escaping (QLThumbnailReply?, Error?) -> Void) {
        do {
            let p = try DXRProgram.load(url: request.fileURL)
            let side = min(request.maximumSize.width, request.maximumSize.height)
            let size = CGSize(width: side, height: side)
            let reply = QLThumbnailReply(contextSize: size) { ctx -> Bool in
                DXRRenderer.drawThumbnail(p, in: ctx, size: size)
                return true
            }
            handler(reply, nil)
        } catch {
            handler(nil, error)
        }
    }
}
