param(
    [Parameter(Mandatory = $true)][string]$Output,
    [string]$Preview = ""
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$source = @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class CnfAppIcon
{
    private static GraphicsPath Rounded(RectangleF r, float radius)
    {
        float d = radius * 2f;
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    private static byte[] RenderPng(int size)
    {
        using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.Clear(Color.Transparent);
                float pad = Math.Max(0.6f, size * 0.035f);
                RectangleF r = new RectangleF(pad, pad, size - pad * 2f, size - pad * 2f);
                float radius = size * 0.235f;
                using (GraphicsPath shape = Rounded(r, radius))
                {
                    using (LinearGradientBrush bg = new LinearGradientBrush(r, Color.FromArgb(255, 197, 126), Color.FromArgb(255, 92, 111), 38f))
                        g.FillPath(bg, shape);

                    // Soft warm highlight in the upper-left.
                    GraphicsState state = g.Save();
                    g.SetClip(shape, CombineMode.Intersect);
                    using (GraphicsPath glow = new GraphicsPath())
                    {
                        RectangleF e = new RectangleF(-size * 0.30f, -size * 0.45f, size * 1.05f, size * 1.02f);
                        glow.AddEllipse(e);
                        using (PathGradientBrush pg = new PathGradientBrush(glow))
                        {
                            pg.CenterColor = Color.FromArgb(82, 255, 245, 213);
                            Color[] surround = new Color[glow.PointCount];
                            for (int i = 0; i < surround.Length; i++) surround[i] = Color.FromArgb(0, 255, 232, 196);
                            pg.SurroundColors = surround;
                            g.FillPath(pg, glow);
                        }
                    }
                    g.Restore(state);

                    using (Pen rim = new Pen(Color.FromArgb(66, 255, 244, 226), Math.Max(0.8f, size * 0.022f)))
                        g.DrawPath(rim, shape);
                }

                // The play mark: dark ink on a warm tile. Generous margins keep it legible at 16 px.
                using (SolidBrush ink = new SolidBrush(Color.FromArgb(27, 17, 30)))
                {
                    PointF[] tri = new PointF[]
                    {
                        new PointF(size * 0.385f, size * 0.285f),
                        new PointF(size * 0.735f, size * 0.5f),
                        new PointF(size * 0.385f, size * 0.715f)
                    };
                    g.FillPolygon(ink, tri);
                }
                // Tiny dark shadow under the triangle gives the mark a little depth at large sizes.
                using (SolidBrush dot = new SolidBrush(Color.FromArgb(70, 255, 242, 220)))
                    g.FillEllipse(dot, size * 0.19f, size * 0.19f, size * 0.045f, size * 0.045f);
            }
            using (MemoryStream ms = new MemoryStream())
            {
                bmp.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }
    }

    public static void Build(string icoPath, string previewPath)
    {
        int[] sizes = new int[] { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
        List<byte[]> images = new List<byte[]>();
        foreach (int size in sizes) images.Add(RenderPng(size));

        string dir = Path.GetDirectoryName(Path.GetFullPath(icoPath));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        using (FileStream fs = new FileStream(icoPath, FileMode.Create, FileAccess.Write))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((ushort)0);
            bw.Write((ushort)1);
            bw.Write((ushort)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                int s = sizes[i];
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)images[i].Length);
                bw.Write((uint)offset);
                offset += images[i].Length;
            }
            for (int i = 0; i < sizes.Length; i++) bw.Write(images[i]);
        }
        if (!string.IsNullOrEmpty(previewPath))
        {
            string pdir = Path.GetDirectoryName(Path.GetFullPath(previewPath));
            if (!string.IsNullOrEmpty(pdir)) Directory.CreateDirectory(pdir);
            byte[] png = RenderPng(256);
            File.WriteAllBytes(previewPath, png);
        }
    }
}
'@

Add-Type -TypeDefinition $source -ReferencedAssemblies System.Drawing
[CnfAppIcon]::Build($Output, $Preview)
Write-Host "Icon written: $Output"
if ($Preview) { Write-Host "Preview written: $Preview" }
