param(
    [Parameter(Mandatory = $true)][long]$Handle,
    [Parameter(Mandatory = $true)][int]$X,
    [Parameter(Mandatory = $true)][int]$Y
)

$ErrorActionPreference = "Stop"
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class ClientClick
{
    [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    public static void Click(IntPtr hwnd, int x, int y)
    {
        IntPtr pos = (IntPtr)((y << 16) | (x & 0xFFFF));
        SendMessage(hwnd, 0x0200, IntPtr.Zero, pos); // WM_MOUSEMOVE
        SendMessage(hwnd, 0x0201, (IntPtr)1, pos);   // WM_LBUTTONDOWN
        System.Threading.Thread.Sleep(60);
        SendMessage(hwnd, 0x0202, IntPtr.Zero, pos); // WM_LBUTTONUP
    }
}
'@
[ClientClick]::Click([IntPtr]$Handle, $X, $Y)
Write-Host "Clicked client ($X, $Y)"
