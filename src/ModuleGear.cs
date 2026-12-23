// Module Gear - involute spur gear calculator and tooth profile viewer.
// Single file, no installation, no internet connection required.
// Basic rack: ISO 53 (ha = 1·m, hf = 1.25·m, ρf = 0.38·m), modules: ISO 54.
//
// Copyright (C) 2026 kerimkalelioglu
// This program is free software: you can redistribute it and/or modify it under the
// terms of the GNU General Public License as published by the Free Software Foundation,
// either version 3 of the License, or (at your option) any later version.
// This program is distributed WITHOUT ANY WARRANTY. See the LICENSE file for details.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Module Gear")]
[assembly: System.Reflection.AssemblyProduct("Module Gear")]
[assembly: System.Reflection.AssemblyCopyright("Copyright (C) 2026 kerimkalelioglu - GPL-3.0")]
[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.1.0.0")]

namespace ModuleGear
{
    static class Modules
    {
        // DIN 780 (ISO 54 extended to small modules): series 1 (preferred) and series 2
        public static readonly double[] Series1 = { 0.2, 0.25, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9, 1, 1.25, 1.5, 2, 2.5, 3, 4, 5, 6, 8, 10, 12, 16, 20, 25, 32, 40, 50 };
        public static readonly double[] Series2 = { 0.22, 0.28, 0.35, 0.45, 0.55, 0.65, 0.75, 0.85, 0.95, 1.125, 1.375, 1.75, 2.25, 2.75, 3.5, 4.5, 5.5, 7, 9, 11, 14, 18, 22, 28, 36, 45 };
    }

    static class Inv
    {
        public static double F(double a) { return Math.Tan(a) - a; }

        // inverse involute (Newton)
        public static double Arc(double v)
        {
            double a = Math.Pow(3 * v, 1.0 / 3);
            for (int i = 0; i < 50; i++)
            {
                double t = Math.Tan(a);
                double f = t - a - v, df = t * t;
                if (df < 1e-15) break;
                double na = a - f / df;
                if (Math.Abs(na - a) < 1e-14) { a = na; break; }
                a = na;
            }
            return a;
        }
    }

    class GearCalc
    {
        public double m, alphaDeg, alpha, x;
        public int z;
        public double d, da, df, db, ha, hf, h, p, pb, s, e, c, rho;
        public int k; public double Wk;
        public double dp, Md;
        public double psi, sc, hc;
        public double zMin, sa;     // undercut limit, tooth thickness at tip
        public bool Undercut, Pointed;

        public GearCalc(double m, int z, double alphaDeg, double x)
        {
            this.m = m; this.z = z; this.alphaDeg = alphaDeg; this.x = x;
            alpha = alphaDeg * Math.PI / 180;
            d = m * z;
            ha = m * (1 + x);
            hf = m * (1.25 - x);
            h = 2.25 * m;
            da = d + 2 * ha;
            df = d - 2 * hf;
            db = d * Math.Cos(alpha);
            p = Math.PI * m;
            pb = p * Math.Cos(alpha);
            s = m * (Math.PI / 2 + 2 * x * Math.Tan(alpha));
            e = p - s;
            c = 0.25 * m;
            rho = 0.38 * m;

            // span measurement over k teeth
            double cz = 2 * x / z;
            double kIdeal = z / Math.PI * (Math.Sqrt(Math.Pow(1 + cz, 2) - Math.Pow(Math.Cos(alpha), 2)) / Math.Cos(alpha)
                            - cz * Math.Tan(alpha) - Inv.F(alpha)) + 0.5;
            k = Math.Max(1, (int)Math.Round(kIdeal, MidpointRounding.AwayFromZero));
            Wk = m * Math.Cos(alpha) * (Math.PI * (k - 0.5) + z * Inv.F(alpha)) + 2 * x * m * Math.Sin(alpha);

            // dimension over two pins (balls)
            dp = 1.728 * m;
            double invM = Inv.F(alpha) + dp / (m * z * Math.Cos(alpha)) - Math.PI / (2 * z) + 2 * x * Math.Tan(alpha) / z;
            double aM = Inv.Arc(invM);
            double RM = (db / 2) / Math.Cos(aM);
            Md = (z % 2 == 0) ? 2 * RM + dp : 2 * RM * Math.Cos(Math.PI / (2 * z)) + dp;

            // chordal tooth thickness and height (gear tooth caliper)
            psi = (Math.PI / 2 + 2 * x * Math.Tan(alpha)) / z;
            sc = d * Math.Sin(psi);
            hc = ha + d / 2 * (1 - Math.Cos(psi));

            zMin = 2 * (1 - x) / Math.Pow(Math.Sin(alpha), 2);
            Undercut = z < zMin - 1e-9;
            double aa = Math.Acos(db / da);
            sa = da * (psi + Inv.F(alpha) - Inv.F(aa));
            Pointed = sa <= 0.2 * m;
        }

        // half angle of the tooth at radius R (radians)
        public double HalfAngle(double R)
        {
            double rb = db / 2;
            double aR = R <= rb ? 0 : Math.Acos(rb / R);
            return psi + Inv.F(alpha) - Inv.F(aR);
        }
    }

    class DiagramPanel : Panel
    {
        public GearCalc Calc;
        public string Title = "";

        public DiagramPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Draw(e.Graphics, ClientRectangle);
        }

        static string F(double v) { return v.ToString("0.000", CultureInfo.InvariantCulture); }
        const string DIA = "\u00D8";

        public void Draw(Graphics g, Rectangle area)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            g.Clear(Color.White);
            if (Calc == null) return;
            GearCalc c = Calc;
            float k = g.DpiX / 96f;

            // world units: module = 1 (shape scales with m), gear center at (0,0), tooth 0 on +Y
            double M = c.m;
            double ra = c.da / 2 / M, r = c.d / 2 / M, rb = c.db / 2 / M, rf = c.df / 2 / M;
            double W = 4.0;                                  // half width of the window (≈ 2.5 teeth)
            bool whole = rf < W + 1;                         // small gear: show it completely
            if (whole) W = ra + 0.6;
            double yTop = ra + 0.4;
            double yBot = whole ? -ra - 0.6 : Math.Sqrt(rf * rf - W * W) - 0.6;

            float left = area.Left + 270 * k, right = area.Right - 200 * k;
            float top = area.Top + 150 * k, bottom = area.Bottom - (whole ? 120 : 250) * k;
            float s = (float)Math.Min((right - left) / (2 * W), (bottom - top) / (yTop - yBot));
            if (s < 5) s = 5;
            float cx = (left + right) / 2;
            float yTopPx = top + ((bottom - top) - (float)((yTop - yBot) * s)) / 2;

            Func<double, float> X = delegate(double xx) { return cx + (float)(xx * s); };
            Func<double, float> Y = delegate(double yy) { return yTopPx + (float)((yTop - yy) * s); };

            RectangleF win = new RectangleF(X(-W), Y(yTop), (float)(2 * W * s), (float)((yTop - yBot) * s));
            float yAxis = whole ? Y(0) : Y(yBot) + 95 * k;   // gear center (true or symbolic)
            float yDimEnd = yAxis + 45 * k;

            using (Font fTitle = new Font("Segoe UI", 20, FontStyle.Bold))
            using (Font fDim = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            using (Font fSmall = new Font("Segoe UI", 9))
            using (Pen thin = new Pen(Color.FromArgb(120, 120, 120), 1f * k))
            using (Pen bold = new Pen(Color.Black, 2.4f * k))
            using (Pen ext = new Pen(Color.FromArgb(90, 90, 90), 1f * k))
            using (Pen dashDot = new Pen(Color.FromArgb(70, 70, 70), 1f * k))
            using (Pen dashed = new Pen(Color.FromArgb(0, 110, 170), 1.2f * k))
            using (Pen axisPen = new Pen(Color.FromArgb(40, 40, 40), 1.4f * k))
            using (Pen loa = new Pen(Color.FromArgb(200, 90, 0), 1.4f * k))
            using (Pen arrow1 = new Pen(Color.Black, 1.3f * k))
            using (Pen arrow2 = new Pen(Color.Black, 1.3f * k))
            using (SolidBrush gearFill = new SolidBrush(Color.FromArgb(214, 228, 245)))
            {
                dashDot.DashPattern = new float[] { 12, 3, 2, 3 };
                dashed.DashPattern = new float[] { 6, 4 };
                axisPen.DashPattern = new float[] { 18, 4, 3, 4 };
                bold.LineJoin = LineJoin.Round;
                AdjustableArrowCap cap = new AdjustableArrowCap(4, 7, true);
                arrow1.CustomEndCap = cap;
                arrow2.CustomEndCap = cap; arrow2.CustomStartCap = cap;

                g.DrawString(Title, fTitle, Brushes.Black, area.Left + 14 * k, area.Top + 8 * k);

                // ---- gear outline
                List<PointF> pts = new List<PointF>();
                Func<double, double, PointF> P = delegate(double R, double ang)
                { return new PointF(X(R * Math.Cos(ang)), Y(R * Math.Sin(ang))); };
                double rStart = Math.Max(rb, rf);
                double step = 2 * Math.PI / c.z;
                double rTipAng = c.HalfAngle(ra * M);
                for (int i = 0; i < c.z; i++)
                {
                    double tc = Math.PI / 2 - i * step;
                    // left flank (bigger angle) from root to tip
                    if (rf < rb) pts.Add(P(rf, tc + c.HalfAngle(rb * M)));
                    for (int j = 0; j <= 24; j++)
                    {
                        double R = rStart + (ra - rStart) * j / 24.0;
                        pts.Add(P(R, tc + Math.Max(0, c.HalfAngle(R * M))));
                    }
                    for (int j = 1; j < 6; j++)
                        pts.Add(P(ra, tc + Math.Max(0, rTipAng) * (1 - 2 * j / 6.0)));
                    for (int j = 24; j >= 0; j--)
                    {
                        double R = rStart + (ra - rStart) * j / 24.0;
                        pts.Add(P(R, tc - Math.Max(0, c.HalfAngle(R * M))));
                    }
                    double a0 = tc - c.HalfAngle(rStart * M), a1 = tc - step + c.HalfAngle(rStart * M);
                    if (rf < rb) pts.Add(P(rf, a0));
                    for (int j = 1; j < 8; j++) pts.Add(P(rf, a0 + (a1 - a0) * j / 8.0));
                }

                g.SetClip(win);
                g.FillPolygon(gearFill, pts.ToArray());
                // circles
                DrawCircle(g, thin, X(0), Y(0), (float)(ra * s));
                DrawCircle(g, dashDot, X(0), Y(0), (float)(r * s));
                DrawCircle(g, dashed, X(0), Y(0), (float)(rb * s));
                DrawCircle(g, thin, X(0), Y(0), (float)(rf * s));
                g.DrawPolygon(bold, pts.ToArray());
                // centerlines through tooth 0 and tooth 1
                g.DrawLine(dashDot, X(0), Y(yTop), X(0), whole ? Y(-ra - 0.3) : Y(yBot));
                if (whole) g.DrawLine(dashDot, X(-ra - 0.3), Y(0), X(ra + 0.3), Y(0));
                g.ResetClip();
                g.DrawRectangle(thin, win.X, win.Y, win.Width, win.Height);

                // ---- pitch p (between tooth 0 and tooth 1 centers, on pitch circle) — top
                double t1 = Math.PI / 2 - step;
                float xP0 = X(0), xP1 = X(r * Math.Cos(t1));
                float yPd = Y(yTop) - 40 * k;
                if (xP1 < win.Right - 5)
                {
                    g.DrawLine(ext, xP0, Y(ra), xP0, yPd - 8 * k);
                    g.DrawLine(ext, xP1, Y(r * Math.Sin(t1)), xP1, yPd - 8 * k);
                    g.DrawLine(arrow2, xP0 + 1, yPd, xP1 - 1, yPd);
                    TextH(g, "p = " + F(c.p), fDim, (xP0 + xP1) / 2, yPd - 16 * k);
                }

                // ---- tooth thickness s on pitch circle (tooth 0)
                double hp = c.HalfAngle(c.d / 2);
                PointF sL = P(r, Math.PI / 2 + hp), sR = P(r, Math.PI / 2 - hp);
                g.DrawLine(arrow2, sL, sR);
                TextH(g, "s = " + F(c.s), fDim, X(0), Y(r) - 15 * k);

                // ---- pressure angle at the right flank pitch point of tooth 0
                {
                    double ang = Math.PI / 2 - hp;
                    double px = r * Math.Cos(ang), py = r * Math.Sin(ang);
                    // tangent to pitch circle (pointing toward decreasing angle) and line of action
                    double tx = Math.Sin(ang), ty = -Math.Cos(ang);
                    double la = -c.alpha;                    // rotate tangent by alpha toward the center
                    double ux = tx * Math.Cos(la) - ty * Math.Sin(la), uy = tx * Math.Sin(la) + ty * Math.Cos(la);
                    double L = 1.6;
                    g.DrawLine(loa, X(px - ux * L * 0.6), Y(py - uy * L * 0.6), X(px + ux * L), Y(py + uy * L));
                    g.DrawLine(ext, X(px), Y(py), X(px + tx * L), Y(py + ty * L));
                    float rr = (float)(1.1 * s);
                    float a0 = (float)(-Math.Atan2(ty, tx) * 180 / Math.PI);
                    float a1 = (float)(-Math.Atan2(uy, ux) * 180 / Math.PI);
                    float sweep = a1 - a0; if (sweep > 180) sweep -= 360; if (sweep < -180) sweep += 360;
                    g.DrawArc(arrow2, X(px) - rr, Y(py) - rr, 2 * rr, 2 * rr, a0, sweep);
                    double mid = (a0 + sweep / 2) * Math.PI / 180;
                    TextH(g, "α = " + c.alphaDeg.ToString("0.##", CultureInfo.InvariantCulture) + "°", fDim,
                          X(px) + (float)(Math.Cos(mid) * (rr + 30 * k)), Y(py) + (float)(Math.Sin(mid) * (rr + 14 * k)));
                }

                // ---- axis / gear center
                float xAxL = win.Left - 280 * k, xAxR = win.Right + 220 * k;
                if (!whole)
                {
                    g.DrawLine(axisPen, xAxL, yAxis, xAxR, yAxis);
                    string axisTxt = "GEAR CENTER (not to scale)";
                    SizeF axSz = g.MeasureString(axisTxt, fSmall);
                    float tx0 = cx - axSz.Width / 2;
                    g.FillRectangle(Brushes.White, tx0 - 4 * k, yAxis - axSz.Height / 2, axSz.Width + 8 * k, axSz.Height);
                    g.DrawString(axisTxt, fSmall, Brushes.DimGray, tx0, yAxis - axSz.Height / 2);
                }
                else g.DrawLine(axisPen, xAxL, yAxis, win.Left, yAxis);

                // ---- diameters (left), measured at the centerline x = 0
                float[] xs = { win.Left - 230 * k, win.Left - 170 * k, win.Left - 110 * k, win.Left - 50 * k };
                double[] rad = { ra, r, rb, rf };
                string[] lab = { "da = " + DIA + " " + F(c.da), "d = " + DIA + " " + F(c.d),
                                 "db = " + DIA + " " + F(c.db), "df = " + DIA + " " + F(c.df) };
                Pen[] ep = { ext, dashDot, dashed, ext };
                for (int i = 0; i < 4; i++)
                {
                    float yy = Y(rad[i]);
                    g.DrawLine(ep[i], xs[i] - 8 * k, yy, X(0), yy);
                    g.DrawLine(arrow2, xs[i], yy + 1, xs[i], whole ? Y(-rad[i]) - 1 : yDimEnd);
                    if (whole) g.DrawLine(ep[i], xs[i] - 8 * k, Y(-rad[i]), X(0), Y(-rad[i]));
                    TextV(g, lab[i], fDim, xs[i], whole ? Y(0) - (i % 2 == 0 ? 0 : 0) : (yy + yAxis) / 2);
                }

                // ---- depths (right)
                float xR1 = win.Right + 40 * k, xR2 = win.Right + 95 * k, xR3 = win.Right + 150 * k;
                g.DrawLine(ext, X(0), Y(ra), xR3 + 8 * k, Y(ra));
                g.DrawLine(dashDot, X(0), Y(r), xR2 + 8 * k, Y(r));
                g.DrawLine(ext, X(0), Y(rf), xR3 + 8 * k, Y(rf));
                g.DrawLine(arrow2, xR1, Y(ra) + 1, xR1, Y(r) - 1);
                g.DrawLine(arrow2, xR2, Y(r) + 1, xR2, Y(rf) - 1);
                g.DrawLine(arrow2, xR3, Y(ra) + 1, xR3, Y(rf) - 1);
                TextV(g, "ha = " + F(c.ha), fDim, xR1, (Y(ra) + Y(r)) / 2);
                TextV(g, "hf = " + F(c.hf), fDim, xR2, (Y(r) + Y(rf)) / 2);
                TextV(g, "h = " + F(c.h), fDim, xR3, (Y(ra) + Y(rf)) / 2);

                // ---- legend
                float ly = area.Bottom - 30 * k, lx = area.Left + 14 * k;
                g.DrawLine(thin, lx, ly + 7 * k, lx + 26 * k, ly + 7 * k);
                g.DrawString("tip / root circle", fSmall, Brushes.Black, lx + 30 * k, ly - 2 * k); lx += 140 * k;
                g.DrawLine(dashDot, lx, ly + 7 * k, lx + 26 * k, ly + 7 * k);
                g.DrawString("pitch circle", fSmall, Brushes.Black, lx + 30 * k, ly - 2 * k); lx += 115 * k;
                g.DrawLine(dashed, lx, ly + 7 * k, lx + 26 * k, ly + 7 * k);
                g.DrawString("base circle", fSmall, Brushes.Black, lx + 30 * k, ly - 2 * k); lx += 110 * k;
                g.DrawLine(loa, lx, ly + 7 * k, lx + 26 * k, ly + 7 * k);
                g.DrawString("line of action", fSmall, Brushes.Black, lx + 30 * k, ly - 2 * k); lx += 130 * k;
                g.DrawString("ISO 53 basic rack  ·  dimensions in mm  ·  tooth shape drawn true to scale",
                    fSmall, Brushes.Gray, lx, ly - 2 * k);

                if (c.Undercut || c.Pointed)
                {
                    string w = c.Undercut ? "Warning: undercut (z < " + c.zMin.ToString("0.0", CultureInfo.InvariantCulture) + ") — use profile shift x > 0" : "";
                    if (c.Pointed) w += (w.Length > 0 ? "   ·   " : "") + "Warning: pointed tooth tip (sa = " + F(c.sa) + ")";
                    g.DrawString(w, fDim, Brushes.Firebrick, area.Left + 14 * k, area.Top + 50 * k);
                }
            }
        }

        static void DrawCircle(Graphics g, Pen p, float cx, float cy, float r)
        {
            g.DrawEllipse(p, cx - r, cy - r, 2 * r, 2 * r);
        }

        static void TextH(Graphics g, string t, Font f, float x, float y)
        {
            SizeF sz = g.MeasureString(t, f);
            g.FillRectangle(Brushes.White, x - sz.Width / 2, y - sz.Height / 2, sz.Width, sz.Height);
            g.DrawString(t, f, Brushes.Black, x - sz.Width / 2, y - sz.Height / 2);
        }

        static void TextV(Graphics g, string t, Font f, float x, float y)
        {
            GraphicsState st = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(-90);
            SizeF sz = g.MeasureString(t, f);
            g.FillRectangle(Brushes.White, -sz.Width / 2 - 2, -sz.Height / 2, sz.Width + 4, sz.Height);
            g.DrawString(t, f, Brushes.Black, -sz.Width / 2, -sz.Height / 2);
            g.Restore(st);
        }
    }

    class MainForm : Form
    {
        ComboBox cbM, cbA;
        NumericUpDown nZ, nX;
        Label lblInfo;
        DiagramPanel diagram;
        ListView list;

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static string N(double v) { return v.ToString("0.###", Inv); }
        static string F(double v) { return v.ToString("0.000", Inv); }

        public MainForm()
        {
            Text = "Module Gear (ISO)";
            Font = new Font("Segoe UI", 10);
            AutoScaleMode = AutoScaleMode.Dpi;
            Size = new Size(1500, 950);
            MinimumSize = new Size(1100, 700);
            StartPosition = FormStartPosition.CenterScreen;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Top; bar.Height = 52; bar.Padding = new Padding(8, 10, 8, 4);
            bar.WrapContents = false;

            bar.Controls.Add(MkLabel("Module m:"));
            cbM = new ComboBox(); cbM.Width = 120; cbM.DropDownStyle = ComboBoxStyle.DropDown; cbM.MaxDropDownItems = 30;
            List<double> all = new List<double>(Modules.Series1); all.AddRange(Modules.Series2); all.Sort();
            foreach (double v in all)
                cbM.Items.Add(N(v) + (Array.IndexOf(Modules.Series1, v) >= 0 ? "" : "   (series 2)"));
            bar.Controls.Add(cbM);

            bar.Controls.Add(MkLabel("   Teeth z:"));
            nZ = new NumericUpDown(); nZ.Width = 75; nZ.Minimum = 5; nZ.Maximum = 500; nZ.Value = 20;
            bar.Controls.Add(nZ);

            bar.Controls.Add(MkLabel("   Pressure angle α:"));
            cbA = new ComboBox(); cbA.Width = 75; cbA.DropDownStyle = ComboBoxStyle.DropDown;
            cbA.Items.AddRange(new object[] { "20", "14.5", "15", "17.5", "22.5", "25" });
            bar.Controls.Add(cbA);

            bar.Controls.Add(MkLabel("   Profile shift x:"));
            nX = new NumericUpDown(); nX.Width = 75; nX.Minimum = -1; nX.Maximum = 1.5m; nX.DecimalPlaces = 2;
            nX.Increment = 0.05m; nX.Value = 0;
            bar.Controls.Add(nX);

            Button bCopy = new Button(); bCopy.Text = "Copy values"; bCopy.AutoSize = true;
            bCopy.Margin = new Padding(30, 1, 0, 0);
            bCopy.Click += delegate { CopyValues(); };
            bar.Controls.Add(bCopy);
            Button bSave = new Button(); bSave.Text = "Save image (PNG)"; bSave.AutoSize = true;
            bSave.Margin = new Padding(8, 1, 0, 0);
            bSave.Click += delegate { SavePng(); };
            bar.Controls.Add(bSave);

            lblInfo = MkLabel(""); lblInfo.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            lblInfo.Margin = new Padding(20, 6, 0, 0);
            bar.Controls.Add(lblInfo);

            list = new ListView();
            list.Dock = DockStyle.Right; list.Width = 480;
            list.View = View.Details; list.FullRowSelect = true; list.GridLines = true;
            list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            list.Columns.Add("Symbol", 75);
            list.Columns.Add("mm", 80, HorizontalAlignment.Right);
            list.Columns.Add("Description", 305);

            diagram = new DiagramPanel(); diagram.Dock = DockStyle.Fill;
            Controls.Add(diagram);
            Controls.Add(list);
            Controls.Add(bar);

            EventHandler upd = delegate { UpdateAll(); };
            cbM.SelectedIndexChanged += upd; cbM.TextUpdate += upd;
            cbA.SelectedIndexChanged += upd; cbA.TextUpdate += upd;
            nZ.ValueChanged += upd; nX.ValueChanged += upd;
            nZ.KeyUp += delegate { UpdateAll(); }; nX.KeyUp += delegate { UpdateAll(); };

            string[] args = Environment.GetCommandLineArgs();
            cbM.Text = args.Length > 1 ? args[1] : "2";
            if (args.Length > 2) { int zz; if (int.TryParse(args[2], out zz)) nZ.Value = Math.Max(5, Math.Min(500, zz)); }
            cbA.Text = args.Length > 3 ? args[3] : "20";
            if (args.Length > 4) { decimal xx; if (decimal.TryParse(args[4], NumberStyles.Float, Inv, out xx)) nX.Value = xx; }
            UpdateAll();
        }

        static Label MkLabel(string t)
        {
            Label l = new Label(); l.Text = t; l.AutoSize = true; l.Margin = new Padding(3, 6, 3, 0);
            return l;
        }

        static double? ParseNum(string t)
        {
            if (t == null) return null;
            t = t.Trim().TrimStart('M', 'm').Trim().Replace(',', '.');
            int sp = t.IndexOf(' ');
            if (sp > 0) t = t.Substring(0, sp);
            double v;
            if (double.TryParse(t, NumberStyles.Float, Inv, out v) && v > 0) return v;
            return null;
        }

        void UpdateAll()
        {
            double? m = ParseNum(cbM.Text);
            double? a = ParseNum(cbA.Text);
            int z = (int)nZ.Value;
            double x = (double)nX.Value;
            list.Items.Clear();
            if (!m.HasValue || !a.HasValue || a.Value < 10 || a.Value > 35)
            {
                diagram.Calc = null; diagram.Invalidate();
                lblInfo.Text = "Enter a valid module and pressure angle (10°–35°)"; lblInfo.ForeColor = Color.Firebrick;
                return;
            }
            GearCalc c = new GearCalc(m.Value, z, a.Value, x);
            diagram.Calc = c;
            diagram.Title = "m " + N(c.m) + "  ·  z " + c.z + (x != 0 ? "  ·  x " + x.ToString("+0.00;−0.00", Inv) : "");
            diagram.Invalidate();
            bool std = Array.IndexOf(Modules.Series1, m.Value) >= 0 || Array.IndexOf(Modules.Series2, m.Value) >= 0;
            if (c.Undercut) { lblInfo.Text = "Undercut!"; lblInfo.ForeColor = Color.Firebrick; }
            else if (c.Pointed) { lblInfo.Text = "Pointed tip!"; lblInfo.ForeColor = Color.Firebrick; }
            else if (!std) { lblInfo.Text = "Non-standard module"; lblInfo.ForeColor = Color.DarkOrange; }
            else { lblInfo.Text = "DIN 780 / ISO 54 module"; lblInfo.ForeColor = Color.DarkGreen; }

            Row("m", c.m, "Module");
            RowS("z", c.z.ToString(), "Number of teeth");
            RowS("α", N(c.alphaDeg) + "°", "Pressure angle");
            RowS("x", c.x.ToString("0.00", Inv), "Profile shift coefficient");
            Header("Diameters");
            Row("d", c.d, "Pitch (reference) diameter  = m·z");
            Row("da", c.da, "Tip diameter (blank)  = d + 2·ha");
            Row("df", c.df, "Root diameter  = d − 2·hf");
            Row("db", c.db, "Base circle diameter  = d·cos α");
            Header("Tooth");
            Row("ha", c.ha, "Addendum  = m·(1 + x)");
            Row("hf", c.hf, "Dedendum  = m·(1.25 − x)");
            Row("h", c.h, "Whole depth  = 2.25·m");
            Row("p", c.p, "Circular pitch  = π·m");
            Row("pb", c.pb, "Base pitch  = p·cos α");
            Row("s", c.s, "Tooth thickness on d  = m·(π/2 + 2x·tan α)");
            Row("e", c.e, "Space width on d  = p − s");
            Row("sa", c.sa, "Tooth thickness at tip");
            Row("c", c.c, "Bottom clearance  = 0.25·m");
            Row("ρf", c.rho, "Root fillet radius  = 0.38·m");
            Header("Measurement");
            RowS("k", c.k.ToString(), "Number of teeth spanned for Wk");
            Row("Wk", c.Wk, "Span measurement over k teeth");
            Row("dp", c.dp, "Pin / ball diameter  ≈ 1.728·m");
            Row("Md", c.Md, "Dimension over two pins" + (c.z % 2 == 0 ? "" : " (odd z)"));
            Row("s̄c", c.sc, "Chordal tooth thickness (gear tooth caliper)");
            Row("h̄c", c.hc, "Chordal height (caliper depth setting)");
            Header("Limits");
            RowS("z min", c.zMin.ToString("0.0", Inv), "Fewest teeth without undercut  = 2(1−x)/sin²α");
        }

        void Row(string sym, double v, string desc) { RowS(sym, F(v), desc); }

        void RowS(string sym, string v, string desc)
        {
            list.Items.Add(new ListViewItem(new string[] { sym, v, desc }));
        }

        void Header(string text)
        {
            list.Items.Add(new ListViewItem(new string[] { "", "", "" }));
            ListViewItem it = new ListViewItem(new string[] { "", "", text });
            it.Font = new Font(list.Font, FontStyle.Bold);
            list.Items.Add(it);
        }

        void CopyValues()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(diagram.Title);
            foreach (ListViewItem it in list.Items)
                if (it.SubItems[0].Text.Length == 0 && it.SubItems[2].Text.Length > 0)
                    sb.AppendLine().AppendLine(it.SubItems[2].Text);
                else if (it.SubItems[0].Text.Length > 0)
                    sb.AppendLine(it.SubItems[0].Text + "\t" + it.SubItems[1].Text + "\t" + it.SubItems[2].Text);
            Clipboard.SetText(sb.ToString());
        }

        void SavePng()
        {
            if (diagram.Calc == null) return;
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "PNG image|*.png";
                dlg.FileName = "gear_m" + N(diagram.Calc.m) + "_z" + diagram.Calc.z + ".png";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                Rectangle r = new Rectangle(0, 0, Math.Max(diagram.Width, 1100), Math.Max(diagram.Height, 800));
                using (Bitmap bmp = new Bitmap(r.Width, r.Height))
                {
                    using (Graphics g = Graphics.FromImage(bmp)) diagram.Draw(g, r);
                    bmp.Save(dlg.FileName, ImageFormat.Png);
                }
            }
        }
    }

    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
