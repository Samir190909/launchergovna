param(
    [Parameter(Mandatory = $true)][long]$Handle,
    [Parameter(Mandatory = $true)][string]$Output
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$source = @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class WindowCapture
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern bool GetClientRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint flags);

    public static void Save(IntPtr hwnd, string output)
    {
        RECT r;
        if (!GetClientRect(hwnd, out r)) throw new InvalidOperationException("GetClientRect failed.");
        int w = r.Right - r.Left;
        int h = r.Bottom - r.Top;
        using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                IntPtr hdc = g.GetHdc();
                bool ok;
                try { ok = PrintWindow(hwnd, hdc, 2); }
                finally { g.ReleaseHdc(hdc); }
                if (!ok) throw new InvalidOperationException("PrintWindow failed.");
            }
            string dir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(output));
            if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
            bmp.Save(output, ImageFormat.Png);
        }
    }
}
'@
Add-Type -TypeDefinition $source -ReferencedAssemblies System.Drawing
[WindowCapture]::Save([IntPtr]$Handle, $Output)
Write-Host "Captured $Output"
