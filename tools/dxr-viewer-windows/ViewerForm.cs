using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LargerDxrViewer
{
    /// <summary>Camera: yaw around Z, pitch 0 = from the side, pi/2 = from above.</summary>
    public struct Camera
    {
        public double Yaw, Pitch, Zoom; public PointF Pan;
        public static Camera Iso => new Camera { Yaw = -0.65, Pitch = 0.95, Zoom = 1 };
        public static Camera Top => new Camera { Yaw = 0, Pitch = Math.PI / 2, Zoom = 1 };
        public static Camera Front => new Camera { Yaw = 0, Pitch = 0.12, Zoom = 1 };
    }

    /// <summary>Draws the path: layers coloured from blue (bottom) to red (top), the current layer thick.</summary>
    public static class Renderer
    {
        private static readonly double[][] Stops = { new[] { 0.16, 0.42, 0.86 }, new[] { 0.10, 0.66, 0.64 }, new[] { 0.96, 0.66, 0.16 }, new[] { 0.86, 0.24, 0.22 } };

        public static Color ColorAt(double t, int alpha)
        {
            double x = Math.Min(Math.Max(t, 0), 1) * (Stops.Length - 1);
            int i = Math.Min((int)x, Stops.Length - 2); double f = x - i;
            Func<int, int> ch = k => (int)Math.Round(255 * (Stops[i][k] * (1 - f) + Stops[i + 1][k] * f));
            return Color.FromArgb(alpha, ch(0), ch(1), ch(2));
        }

        private sealed class Projection
        {
            private readonly double cy, sy, cp, sp, scale, mx, my, mz; private readonly float ox, oy;
            public Projection(DxrProgram p, Camera cam, RectangleF r)
            {
                cy = Math.Cos(cam.Yaw); sy = Math.Sin(cam.Yaw); cp = Math.Cos(cam.Pitch); sp = Math.Sin(cam.Pitch);
                mx = (p.MinX + p.MaxX) / 2.0; my = (p.MinY + p.MaxY) / 2.0; mz = (p.MinZ + p.MaxZ) / 2.0;
                double minU = double.MaxValue, maxU = double.MinValue, minV = double.MaxValue, maxV = double.MinValue;
                for (int i = 0; i < 8; i++)
                {
                    double x = ((i & 1) == 0 ? p.MinX : p.MaxX) - mx, y = ((i & 2) == 0 ? p.MinY : p.MaxY) - my, z = ((i & 4) == 0 ? p.MinZ : p.MaxZ) - mz;
                    double u = x * cy - y * sy, v = z * cp + (x * sy + y * cy) * sp;
                    minU = Math.Min(minU, u); maxU = Math.Max(maxU, u); minV = Math.Min(minV, v); maxV = Math.Max(maxV, v);
                }
                double w = Math.Max(maxU - minU, 1), h = Math.Max(maxV - minV, 1);
                scale = Math.Min(r.Width * 0.86 / w, r.Height * 0.80 / h) * cam.Zoom;
                ox = (float)(r.Left + r.Width / 2 - (minU + maxU) / 2 * scale + cam.Pan.X);
                oy = (float)(r.Top + r.Height / 2 + (minV + maxV) / 2 * scale + cam.Pan.Y);
            }
            public PointF P(double x, double y, double z)
            {
                x -= mx; y -= my; z -= mz;
                double u = x * cy - y * sy, v = z * cp + (x * sy + y * cy) * sp;
                return new PointF((float)(ox + u * scale), (float)(oy - v * scale));
            }
        }

        public static void Draw(Graphics g, DxrProgram p, RectangleF rect, Camera cam, int upToLayer, bool travel, bool grid, float lineWidth)
        {
            if (p == null || p.Count == 0) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var pr = new Projection(p, cam, rect);
            if (grid) DrawGrid(g, p, pr);
            int last = Math.Max(p.LayerCount - 1, 0), upTo = Math.Min(upToLayer, last);
            bool all = upTo >= last;
            int buckets = Math.Max(1, Math.Min(48, p.LayerCount));
            if (travel)
            {
                using (var pen = new Pen(Color.FromArgb(90, 90, 90, 90), Math.Max(0.5f, lineWidth * 0.5f)) { DashStyle = DashStyle.Dash })
                    for (int i = 0; i < p.Count; i++)
                        if (!p.IsPrint[i] && p.Layer[i] <= upTo) g.DrawLine(pen, pr.P(p.AX[i], p.AY[i], p.AZ[i]), pr.P(p.BX[i], p.BY[i], p.BZ[i]));
            }
            var runs = new List<List<PointF>>[buckets];
            for (int k = 0; k < buckets; k++) runs[k] = new List<List<PointF>>();
            var topRuns = new List<List<PointF>>();
            var lastEnd = new PointF[buckets]; var open = new bool[buckets]; PointF topEnd = PointF.Empty; bool topOpen = false;
            double denom = Math.Max(p.LayerCount - 1, 1);
            for (int i = 0; i < p.Count; i++)
            {
                if (!p.IsPrint[i]) continue;
                int l = p.Layer[i]; if (l > upTo) continue;
                PointF s = pr.P(p.AX[i], p.AY[i], p.AZ[i]), e = pr.P(p.BX[i], p.BY[i], p.BZ[i]);
                if (!all && l == upTo)
                {
                    if (!topOpen || s != topEnd) { topRuns.Add(new List<PointF> { s }); topOpen = true; }
                    topRuns[topRuns.Count - 1].Add(e); topEnd = e; continue;
                }
                int b = Math.Min(buckets - 1, (int)(l / denom * (buckets - 1) + 0.5));
                if (!open[b] || s != lastEnd[b]) { runs[b].Add(new List<PointF> { s }); open[b] = true; }
                runs[b][runs[b].Count - 1].Add(e); lastEnd[b] = e;
            }
            int alpha = all ? 242 : 115;
            for (int k = 0; k < buckets; k++)
                using (var pen = new Pen(ColorAt(buckets == 1 ? 0 : k / (double)(buckets - 1), alpha), lineWidth) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round })
                    foreach (var run in runs[k]) if (run.Count > 1) g.DrawLines(pen, run.ToArray());
            if (!all)
                using (var pen = new Pen(Color.FromArgb(255, 217, 38, 25), lineWidth * 2.2f) { LineJoin = LineJoin.Round })
                    foreach (var run in topRuns) if (run.Count > 1) g.DrawLines(pen, run.ToArray());
        }

        private static void DrawGrid(Graphics g, DxrProgram p, Projection pr)
        {
            float pad = Math.Max(p.MaxX - p.MinX, p.MaxY - p.MinY) * 0.08f + 5;
            double x0 = p.MinX - pad, x1 = p.MaxX + pad, y0 = p.MinY - pad, y1 = p.MaxY + pad, z = p.MinZ;
            double span = Math.Max(x1 - x0, y1 - y0), step = 2000;
            foreach (var st in new[] { 5.0, 10, 20, 25, 50, 100, 200, 250, 500, 1000 }) if (span / st <= 12) { step = st; break; }
            using (var pen = new Pen(Color.FromArgb(25, 0, 0, 0)))
            {
                for (double x = Math.Ceiling(x0 / step) * step; x <= x1; x += step) g.DrawLine(pen, pr.P(x, y0, z), pr.P(x, y1, z));
                for (double y = Math.Ceiling(y0 / step) * step; y <= y1; y += step) g.DrawLine(pen, pr.P(x0, y, z), pr.P(x1, y, z));
            }
            using (var pen = new Pen(Color.FromArgb(60, 0, 0, 0)))
                g.DrawPolygon(pen, new[] { pr.P(p.MinX, p.MinY, z), pr.P(p.MaxX, p.MinY, z), pr.P(p.MaxX, p.MaxY, z), pr.P(p.MinX, p.MaxY, z) });
            var o = pr.P(x0, y0, z);
            using (var px = new Pen(Color.FromArgb(230, 217, 51, 51), 2)) g.DrawLine(px, o, pr.P(x0 + step, y0, z));
            using (var py = new Pen(Color.FromArgb(230, 51, 166, 64), 2)) g.DrawLine(py, o, pr.P(x0, y0 + step, z));
            using (var pz = new Pen(Color.FromArgb(230, 51, 102, 230), 2)) g.DrawLine(pz, o, pr.P(x0, y0, z + step));
        }
    }

    /// <summary>The drawing area: drag turns, right-drag or Shift-drag moves, wheel zooms, double click resets.</summary>
    public sealed class Canvas : Panel
    {
        public DxrProgram Program;
        public Camera Cam = Camera.Iso;
        public int UpToLayer = int.MaxValue;
        public bool Travel = true;
        public string Message;
        public Action<int> LayerStep;
        private Point last; private bool turning, panning;

        public Canvas()
        {
            DoubleBuffered = true; ResizeRedraw = true; BackColor = Color.FromArgb(249, 249, 247); TabStop = true;
            SetStyle(ControlStyles.Selectable, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            if (Program == null) { g.DrawString(Message ?? L.T("Reading …", "Lese …"), new Font(Font.FontFamily, 11, FontStyle.Bold), Brushes.DimGray, 14, 14); return; }
            if (Program.Count == 0) { g.DrawString(L.T("No moves found in this file.", "Keine Bewegungen in dieser Datei gefunden."), new Font(Font.FontFamily, 11, FontStyle.Bold), Brushes.DimGray, 14, 14); return; }
            Renderer.Draw(g, Program, ClientRectangle, Cam, UpToLayer, Travel, true, 1.2f);
            DrawInfo(g);
        }

        private void DrawInfo(Graphics g)
        {
            var p = Program;
            var lines = new List<Tuple<string, bool, Color>>();
            Action<string, bool, Color> add = (s, b, c) => lines.Add(Tuple.Create(s, b, c));
            add(p.Name, true, Color.FromArgb(30, 30, 30));
            string kind = p.Format + (p.Machine.Length > 0 ? " · " + p.Machine : "") + " · " + L.N(p.Moves, 0) + L.T(" moves", " Bewegungen") + " · " + L.N(p.HeaderLayers ?? p.LayerCount, 0) + " Layer";
            add(kind, false, Color.DimGray);
            add(L.T("Size ", "Größe ") + L.N(p.MaxX - p.MinX, 0) + " × " + L.N(p.MaxY - p.MinY, 0) + " × " + L.N(p.MaxZ - p.MinZ, 0) + " mm · Z " + L.N(p.MinZ) + " – " + L.N(p.MaxZ) + " mm", false, Color.DimGray);
            string t = L.T("Print ", "Druck ") + L.Length(p.PrintLength) + " · " + L.T("Travel ", "Leerweg ") + L.Length(p.TravelLength) + " · ";
            t += p.FileSeconds.HasValue ? L.T("Time ", "Zeit ") + L.Time(p.FileSeconds.Value) + L.T(" (file)", " (Datei)") : L.T("Time about ", "Zeit etwa ") + L.Time(p.Seconds);
            add(t, false, Color.DimGray);
            var temps = new List<string>();
            if (p.NozzleTemp.HasValue) temps.Add(L.T("Nozzle ", "Düse ") + L.N(p.NozzleTemp.Value, 0) + " °C");
            if (p.BedTemp.HasValue) temps.Add(L.T("Bed ", "Bett ") + L.N(p.BedTemp.Value, 0) + " °C");
            if (p.Fan.HasValue) temps.Add(L.T("Fan ", "Lüfter ") + L.N(p.Fan.Value, 0));
            if (temps.Count > 0) add(string.Join(" · ", temps), false, Color.DimGray);
            if (p.Tilted) add(L.T("Tilted tool (A B C): shown is the tool tip.", "Gekipptes Werkzeug (A B C): gezeigt ist die Werkzeugspitze."), false, Color.DarkOrange);
            if (p.BadNumbers > 0) add(L.N(p.BadNumbers, 0) + L.T(" values are not numbers (NaN): do not print.", " Werte sind keine Zahlen (NaN): nicht drucken."), false, Color.Firebrick);
            if (p.BelowZero > 0) add(L.N(p.BelowZero, 0) + L.T(" print moves below Z 0.", " Druckbewegungen unter Z 0."), false, Color.Firebrick);
            foreach (var w in p.WeberProblems()) add("Weber: " + w, false, Color.Firebrick);
            if (p.PrintMoves == 0) add(L.T("No move extrudes material.", "Keine Bewegung fördert Material."), false, Color.DarkOrange);
            float y = 12;
            using (var bold = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            using (var reg = new Font("Segoe UI", 9f))
                foreach (var l in lines)
                {
                    var f = l.Item2 ? bold : reg;
                    using (var br = new SolidBrush(l.Item3)) g.DrawString(l.Item1, f, br, 14, y);
                    y += f.GetHeight(g) + 2;
                }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus(); last = e.Location;
            panning = e.Button == MouseButtons.Right || (e.Button == MouseButtons.Left && ModifierKeys.HasFlag(Keys.Shift));
            turning = e.Button == MouseButtons.Left && !panning;
        }
        protected override void OnMouseUp(MouseEventArgs e) { turning = panning = false; }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!turning && !panning) return;
            int dx = e.X - last.X, dy = e.Y - last.Y; last = e.Location;
            if (panning) Cam.Pan = new PointF(Cam.Pan.X + dx, Cam.Pan.Y + dy);
            else { Cam.Yaw -= dx * 0.01; Cam.Pitch = Math.Min(Math.PI / 2, Math.Max(-0.2, Cam.Pitch + dy * 0.01)); }
            Invalidate();
        }
        protected override void OnMouseWheel(MouseEventArgs e) { Cam.Zoom = Math.Min(60, Math.Max(0.1, Cam.Zoom * Math.Exp(e.Delta / 1200.0))); Invalidate(); }
        protected override void OnMouseDoubleClick(MouseEventArgs e) { Cam = Camera.Iso; Invalidate(); }
        protected override bool IsInputKey(Keys k) => k == Keys.Up || k == Keys.Down || k == Keys.Left || k == Keys.Right || base.IsInputKey(k);
        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.T: Cam = Camera.Top; break;
                case Keys.F: Cam = Camera.Front; break;
                case Keys.I: Cam = Camera.Iso; break;
                case Keys.Up: case Keys.Right: LayerStep?.Invoke(1); return;
                case Keys.Down: case Keys.Left: LayerStep?.Invoke(-1); return;
                default: base.OnKeyDown(e); return;
            }
            Invalidate();
        }
    }

    public sealed class ViewerForm : Form
    {
        private readonly Canvas canvas = new Canvas { Dock = DockStyle.Fill };
        private readonly TrackBar slider = new TrackBar { Dock = DockStyle.Fill, TickStyle = TickStyle.None, Minimum = 0, Maximum = 1 };
        private readonly Label label = new Label { Dock = DockStyle.Left, Width = 200, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 0, 0) };
        private readonly CheckBox travel = new CheckBox { Dock = DockStyle.Right, Width = 110, Checked = true, Text = L.T("Travel", "Leerwege") };

        public ViewerForm(string file)
        {
            Text = "LARGER DXR Viewer";
            Width = 1200; Height = 800; StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9f);
            AllowDrop = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            var bar = new Panel { Dock = DockStyle.Bottom, Height = 40, BackColor = Color.FromArgb(238, 238, 236) };
            bar.Controls.Add(slider); bar.Controls.Add(travel); bar.Controls.Add(label);
            var menu = new MenuStrip();
            var fileMenu = new ToolStripMenuItem(L.T("File", "Datei"));
            ((ToolStripMenuItem)fileMenu.DropDownItems.Add(L.T("Open …", "Öffnen …"), null, (s, e) => OpenDialog())).ShortcutKeys = Keys.Control | Keys.O;
            fileMenu.DropDownItems.Add(L.T("Show .dxr files in this viewer (Open with)", ".dxr-Dateien mit diesem Viewer öffnen (Öffnen mit)"), null, (s, e) => Register());
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(L.T("Exit", "Beenden"), null, (s, e) => Close());
            var help = new ToolStripMenuItem(L.T("Help", "Hilfe"));
            help.DropDownItems.Add(L.T("Controls", "Bedienung"), null, (s, e) => MessageBox.Show(this, HelpText, "LARGER DXR Viewer"));
            menu.Items.Add(fileMenu); menu.Items.Add(help);
            Controls.Add(canvas); Controls.Add(bar); Controls.Add(menu);
            MainMenuStrip = menu;
            slider.ValueChanged += (s, e) => LayerChanged();
            travel.CheckedChanged += (s, e) => { canvas.Travel = travel.Checked; canvas.Invalidate(); };
            canvas.LayerStep = d => { slider.Value = Math.Min(slider.Maximum, Math.Max(slider.Minimum, slider.Value + d)); };
            DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
            DragDrop += (s, e) => { var f = (string[])e.Data.GetData(DataFormats.FileDrop); if (f != null && f.Length > 0) Open(f[0]); };
            canvas.Message = L.T("Open a .dxr file: File > Open, or drag it here.\n\n", "Öffne eine .dxr-Datei: Datei > Öffnen oder hierher ziehen.\n\n") + HelpText;
            if (!string.IsNullOrEmpty(file)) Shown += (s, e) => Open(file);
        }

        private static string HelpText => L.T(
            "Drag: turn · right-drag or Shift-drag: move · wheel: zoom · double click: reset\nArrow keys or slider: layers (current layer red) · T top, F front, I iso",
            "Ziehen: drehen · rechts ziehen oder Umschalt+Ziehen: verschieben · Mausrad: zoomen · Doppelklick: zurücksetzen\nPfeiltasten oder Regler: Layer (aktueller Layer rot) · T oben, F vorne, I schräg");

        private void OpenDialog()
        {
            using (var d = new OpenFileDialog { Filter = L.T("Machine programs", "Maschinenprogramme") + " (*.dxr;*.gcode;*.gco;*.nc)|*.dxr;*.gcode;*.gco;*.nc|" + L.T("All files", "Alle Dateien") + " (*.*)|*.*" })
                if (d.ShowDialog(this) == DialogResult.OK) Open(d.FileName);
        }

        private async void Open(string file)
        {
            canvas.Program = null; canvas.Message = L.T("Reading …", "Lese …"); canvas.Invalidate();
            Text = Path.GetFileName(file) + " – LARGER DXR Viewer";
            try
            {
                var p = await Task.Run(() => DxrProgram.Load(file));
                canvas.Program = p; canvas.Cam = Camera.Iso;
                int n = Math.Max(p.LayerCount - 1, 0);
                slider.Maximum = Math.Max(n, 1); slider.Value = Math.Min(n, slider.Maximum); slider.Enabled = n > 0;
                LayerChanged(); canvas.Focus();
            }
            catch (Exception ex) { canvas.Message = ex.Message; canvas.Invalidate(); }
        }

        private void LayerChanged()
        {
            var p = canvas.Program;
            if (p == null || p.LayerCount == 0) { label.Text = ""; return; }
            int l = slider.Value, last = p.LayerCount - 1;
            canvas.UpToLayer = l >= last ? int.MaxValue : l;
            double z = l < p.LayerTop.Length ? p.LayerTop[l] : 0;
            label.Text = $"Layer {l + 1} / {p.LayerCount} · Z {L.N(z)} mm";
            canvas.Invalidate();
        }

        /// <summary>Puts this viewer into "Open with" for .dxr (current user only, no admin rights).</summary>
        private void Register()
        {
            try
            {
                string exe = Application.ExecutablePath;
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\LARGER.DxrFile"))
                {
                    k.SetValue("", L.T("Weber DXR program", "Weber-DXR-Programm"));
                    using (var i = k.CreateSubKey("DefaultIcon")) i.SetValue("", "\"" + exe + "\",0");
                    using (var c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", "\"" + exe + "\" \"%1\"");
                }
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\.dxr\OpenWithProgids")) k.SetValue("LARGER.DxrFile", new byte[0], RegistryValueKind.None);
                using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\Applications\" + Path.GetFileName(exe) + @"\SupportedTypes")) k.SetValue(".dxr", "");
                MessageBox.Show(this, L.T("Done. Right-click a .dxr file > Open with > LARGER DXR Viewer, and tick \"Always\" to open .dxr files with a double click.",
                                          "Erledigt. Rechtsklick auf eine .dxr-Datei > Öffnen mit > LARGER DXR Viewer, dann „Immer“ wählen, damit .dxr-Dateien per Doppelklick hier aufgehen."), "LARGER DXR Viewer");
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "LARGER DXR Viewer"); }
        }
    }

    public static class EntryPoint
    {
        [STAThread]
        public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new ViewerForm(args.Length > 0 ? args[0] : null));
        }
    }
}
