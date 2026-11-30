# LARGER DXR Viewer (macOS)

Windows: [dxr-viewer-windows](../dxr-viewer-windows/README.md). Both are packed for download with instructions in German and English as `tools/dist/LARGER-DXR-Viewer-macOS.zip` and `-Windows.zip`.

Shows Weber `.dxr` programs (and plain G-code) without Rhino:

- **Finder:** select a `.dxr` file and press the space bar (Quick Look). File icons show the printed path.
- **App:** double click a `.dxr` file, or drag it onto *LARGER DXR Viewer*.
- Drag to turn, Option-drag or right-drag to move, scroll or pinch to zoom, arrow keys or the slider for the layers (current layer in red), `T` top, `F` front, `I` iso, double click resets.
- Header line: moves, layers, size, print and travel length, time from the file (`ProgRunTimeTotal`), nozzle and bed temperature, fan. Red notes for `NaN` values, print moves below Z 0, and where the Weber control would refuse the file (name over 45 characters, spaces, umlauts or dots in the name, Mac line ends, non-ASCII content).

Reads: `G1 F.. X.. Y.. Z.. A.. B.. C.. G91 XE=[v*P1] G90`, the layer marker `V.E.GLOBAL[27]`, `L wall_sub.nc` and the other role subprograms, `V.P.VAR_extrudertemp / heatbedtemp / fan`; G-code with `E` (M82/M83, G92), `;LAYER:n`, `;LAYER_CHANGE`.

## Build and install

Needs Xcode and xcodegen (`brew install xcodegen`):

```bash
tools/dxr-viewer-macos/build.sh
```

This builds a universal app (Apple silicon and Intel, macOS 13 or later), copies it to `~/Applications` and registers the Quick Look extensions. If the space bar still shows text, run `qlmanage -r` once or log out and in. The build is signed for this Mac only (ad hoc); to pass it on, sign it with a Developer ID (`SIGN_IDENTITY="Developer ID Application: …" build.sh`) and notarise it.
