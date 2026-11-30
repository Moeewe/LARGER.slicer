#!/bin/bash
# Builds LARGER DXR Viewer (app + Quick Look preview + Finder thumbnails) and installs it
# into ~/Applications. Needs Xcode and xcodegen (brew install xcodegen).
set -euo pipefail
cd "$(dirname "$0")"
xcodegen generate --quiet
xcodebuild -project LARGERDXRViewer.xcodeproj -scheme LARGERDXRViewer -configuration Release \
  -derivedDataPath build -destination "generic/platform=macOS" ARCHS="arm64 x86_64" ONLY_ACTIVE_ARCH=NO \
  CODE_SIGN_IDENTITY="${SIGN_IDENTITY:--}" build -quiet
APP="build/Build/Products/Release/LARGER DXR Viewer.app"
[ "${1:-}" = "--no-install" ] && { echo "$APP"; exit 0; }
DEST="$HOME/Applications"
mkdir -p "$DEST"
rm -rf "$DEST/LARGER DXR Viewer.app"
cp -R "$APP" "$DEST/"
LSREG=/System/Library/Frameworks/CoreServices.framework/Frameworks/LaunchServices.framework/Support/lsregister
"$LSREG" -f "$DEST/LARGER DXR Viewer.app"
pluginkit -a "$DEST/LARGER DXR Viewer.app/Contents/PlugIns/DXRPreview.appex" || true
pluginkit -a "$DEST/LARGER DXR Viewer.app/Contents/PlugIns/DXRThumbnail.appex" || true
qlmanage -r >/dev/null 2>&1 || true
qlmanage -r cache >/dev/null 2>&1 || true
echo "Installed: $DEST/LARGER DXR Viewer.app"
