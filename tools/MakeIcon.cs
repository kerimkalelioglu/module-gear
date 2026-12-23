// Generates src\app.ico (multi-size) for the Module Gear / Module Worm apps.
// Usage: MakeIcon.exe <out.ico> [preview256.png] [gear|worm]
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

static class MakeIcon
{
    static string Design = "gear";

    static void Main(string[] args)
    {
        string outPath = args.Length > 0 ? args[0] : "app.ico";
        if (args.Length > 2) Design = args[2];
        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
        List<byte[]> data = new List<byte[]>();
        foreach (int n in sizes) data.Add(n >= 256 ? Render(n) : ToDib(Render(n)));

        using (BinaryWriter w = new BinaryWriter(File.Create(outPath)))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)0); w.Write((byte)0);
                w.Write((short)1); w.Write((short)32);
                w.Write(data[i].Length); w.Write(offset);
                offset += data[i].Length;
            }
            foreach (byte[] p in data) w.Write(p);
        }
        if (args.Length > 1) File.WriteAllBytes(args[1], Render(256));
    }

    static byte[] Render(int n)
    {
        using (Bitmap bmp = new Bitmap(n, n, PixelFormat.Format32bppArgb))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            float u = n / 256f;

            // background: same family look as Metric Thread Profile
            float m = n <= 24 ? 0 : 8 * u, rad = (n <= 24 ? 40 : 52) * u;
            RectangleF bg = new RectangleF(m, m, n - 2 * m, n - 2 * m);
            using (GraphicsPath p = Rounded(bg, rad))
            using (LinearGradientBrush b = new LinearGradientBrush(bg, Color.FromArgb(46, 98, 160), Color.FromArgb(18, 40, 74), 90f))
            {
                g.FillPath(b, p);
                if (n >= 48) using (Pen edge = new Pen(Color.FromArgb(70, 255, 255, 255), 2 * u)) g.DrawPath(edge, p);
            }

            if (Design == "worm") DrawWorm(g, n, u); else DrawGear(g, n, u);

            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }
    }

    static Brush Steel(float y0, float y1)
    {
        return new LinearGradientBrush(new RectangleF(0, y0, 10, Math.Max(1, y1 - y0)),
            Color.FromArgb(250, 252, 255), Color.FromArgb(150, 168, 190), 90f);
    }

    // spur gear: 12 trapezoid teeth, hub hole, orange pitch circle
    static void DrawGear(Graphics g, int n, float u)
    {
        float cx = 128 * u, cy = 128 * u;
        int z = n <= 24 ? 8 : 12;
        float ra = (n <= 24 ? 112 : 100) * u, rf = (n <= 24 ? 80 : 78) * u;
        List<PointF> pts = new List<PointF>();
        double step = 2 * Math.PI / z;
        for (int i = 0; i < z; i++)
        {
            double t = -Math.PI / 2 + i * step;
            double hr = step * 0.26, ht = step * 0.15;   // half widths at root / tip
            pts.Add(P(cx, cy, rf, t - step / 2 + 0.0001));
            pts.Add(P(cx, cy, rf, t - hr));
            pts.Add(P(cx, cy, ra, t - ht));
            pts.Add(P(cx, cy, ra, t + ht));
            pts.Add(P(cx, cy, rf, t + hr));
        }
        using (GraphicsPath gp = new GraphicsPath())
        {
            gp.AddPolygon(pts.ToArray());
            float hole = (n <= 24 ? 26 : 30) * u;
            gp.AddEllipse(cx - hole, cy - hole, 2 * hole, 2 * hole);   // alternate fill -> hole
            using (Brush st = Steel(cy - ra, cy + ra)) g.FillPath(st, gp);
            if (n >= 32)
                using (Pen o = new Pen(Color.FromArgb(10, 25, 50), Math.Max(1.5f, 5 * u))) { o.LineJoin = LineJoin.Round; g.DrawPath(o, gp); }
        }
        if (n >= 32)
        {
            float rp = (ra + rf) / 2;
            using (Pen pd = new Pen(Color.FromArgb(255, 160, 40), Math.Max(1f, 5 * u)))
            {
                if (n >= 64) pd.DashPattern = new float[] { 5, 1.5f, 1, 1.5f };
                g.DrawEllipse(pd, cx - rp, cy - rp, 2 * rp, 2 * rp);
            }
        }
    }

    // worm: horizontal worm (trapezoid teeth, helix lines) meshing with a wheel segment on top
    static void DrawWorm(Graphics g, int n, float u)
    {
        float pitch = 42 * u, ym = 180 * u, hTip = 44 * u, hRoot = 26 * u;
        float crest = pitch * 0.22f, root = pitch * 0.30f;       // half widths of top land / space bottom
        float flank = (pitch / 2 - crest - root);
        // wheel (orange) above: center far up, teeth reach into the worm's top spaces at x = 128 + k*pitch
        float wcx = 128 * u, wcy = -150 * u;
        float wTip = ym - hRoot - 4 * u, wRoot = ym - hTip - 18 * u;
        float wra = wTip - wcy, wrf = wRoot - wcy;
        double step = pitch / ((wra + wrf) / 2);
        List<PointF> wp = new List<PointF>();
        for (int i = -8; i <= 8; i++)
        {
            double t = Math.PI / 2 + i * step;
            double ht = step * 0.16, hr = step * 0.30;
            wp.Add(P(wcx, wcy, wrf, t - step / 2));
            wp.Add(P(wcx, wcy, wrf, t - hr));
            wp.Add(P(wcx, wcy, wra, t - ht));
            wp.Add(P(wcx, wcy, wra, t + ht));
            wp.Add(P(wcx, wcy, wrf, t + hr));
        }
        // close as a rim band (inner circle) so the background shows above it
        float wIn = wrf - 34 * u;
        for (int i = 8 * 6; i >= -8 * 6; i--)
            wp.Add(P(wcx, wcy, wIn, Math.PI / 2 + i * step / 6));
        float m = n <= 24 ? 0 : 8 * u;
        using (GraphicsPath clip = Rounded(new RectangleF(m, m, n - 2 * m, n - 2 * m), (n <= 24 ? 40 : 52) * u))
        {
            g.SetClip(clip);
            using (SolidBrush wb = new SolidBrush(Color.FromArgb(255, 172, 64))) g.FillPolygon(wb, wp.ToArray());
            if (n >= 32) using (Pen o = new Pen(Color.FromArgb(120, 60, 0), Math.Max(1.2f, 4 * u))) g.DrawPolygon(o, wp.ToArray());

            // worm outline: top edge (teeth centered at 128 + pitch/2 + k*pitch), bottom edge shifted by pitch/2
            List<PointF> wo = new List<PointF>();
            float x0 = 128 * u - 4 * pitch, x1 = 128 * u + 4 * pitch;
            for (float c = x0 + pitch / 2; c <= x1; c += pitch)
            {
                wo.Add(new PointF(c - pitch / 2 + root, ym - hRoot));
                wo.Add(new PointF(c - crest, ym - hTip));
                wo.Add(new PointF(c + crest, ym - hTip));
                wo.Add(new PointF(c + pitch / 2 - root, ym - hRoot));
            }
            List<PointF> bot = new List<PointF>();
            for (float c = x0 + pitch; c <= x1 + pitch / 2; c += pitch)
            {
                bot.Add(new PointF(c - pitch / 2 + root, ym + hRoot));
                bot.Add(new PointF(c - crest, ym + hTip));
                bot.Add(new PointF(c + crest, ym + hTip));
                bot.Add(new PointF(c + pitch / 2 - root, ym + hRoot));
            }
            bot.Reverse(); wo.AddRange(bot);
            using (Brush st = Steel(ym - hTip, ym + hTip)) g.FillPolygon(st, wo.ToArray());
            if (n >= 32)
                using (Pen hl = new Pen(Color.FromArgb(110, 10, 25, 50), Math.Max(1f, 3 * u)))
                    for (float c = x0 + pitch / 2; c <= x1; c += pitch)
                        g.DrawLine(hl, c, ym - hTip + 2 * u, c + pitch / 2, ym + hTip - 2 * u);   // helix (crest lines)
            if (n >= 32) using (Pen o = new Pen(Color.FromArgb(10, 25, 50), Math.Max(1.5f, 5 * u))) { o.LineJoin = LineJoin.Round; g.DrawPolygon(o, wo.ToArray()); }
            g.ResetClip();
        }
    }

    static PointF P(float cx, float cy, float r, double a)
    {
        return new PointF(cx + (float)(r * Math.Cos(a)), cy + (float)(r * Math.Sin(a)));
    }

    // Classic ICO entry: BITMAPINFOHEADER + bottom-up 32bpp BGRA + 1bpp AND mask (all zero).
    static byte[] ToDib(byte[] png)
    {
        using (Bitmap b = new Bitmap(new MemoryStream(png)))
        using (MemoryStream ms = new MemoryStream())
        using (BinaryWriter w = new BinaryWriter(ms))
        {
            int n = b.Width;
            int maskStride = ((n + 31) / 32) * 4;
            w.Write(40); w.Write(n); w.Write(n * 2); w.Write((short)1); w.Write((short)32);
            w.Write(0); w.Write(n * n * 4 + maskStride * n); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
            for (int y = n - 1; y >= 0; y--)
                for (int x = 0; x < n; x++)
                {
                    Color c = b.GetPixel(x, y);
                    w.Write(c.B); w.Write(c.G); w.Write(c.R); w.Write(c.A);
                }
            w.Write(new byte[maskStride * n]);
            return ms.ToArray();
        }
    }

    static GraphicsPath Rounded(RectangleF r, float rad)
    {
        GraphicsPath p = new GraphicsPath();
        float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}
