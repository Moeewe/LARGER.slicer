# LARGER DXR Viewer (Windows)

The Windows twin of [the Mac viewer](../dxr-viewer-macos/README.md): one small `.exe` on .NET Framework 4.8
(part of every Windows 10 and 11), no installer. Opens Weber `.dxr` programs and G-code: 3D view, layer
slider (current layer red), print and travel moves, time from the file, temperatures, and red notes
where the Weber control would refuse the file (name over 45 characters, spaces, umlauts or dots in the
name, Mac line ends, non-ASCII content).

- Start it, drag a file into the window, or File > Open.
- File > "Show .dxr files in this viewer" adds it to *Open with* for .dxr (current user, no admin
  rights); choose it there with "Always" to open .dxr files by double click.
- Drag turns, right-drag or Shift-drag moves, wheel zooms, double click resets, arrow keys for the
  layers, T top, F front, I iso.

The reader (`DxrProgram.cs`) is the same as the Mac one and is checked on any OS with
`dotnet run --project test -c Release -- file.dxr ...`: it gives the same moves, layers, lengths and
times as the Mac viewer for the Weber files of the machine test (1 to 423 layers, up to 260,000 lines).
The window itself has not been run on Windows yet. Explorer thumbnails and the preview pane are not
part of it (they need a shell extension).

## Build

```bash
dotnet build tools/dxr-viewer-windows -c Release
```

The `.exe` lands in `bin/Release/net48/`. It builds on a Mac too. It is not signed: Windows SmartScreen
asks once (More info > Run anyway).
