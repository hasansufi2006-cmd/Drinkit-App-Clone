// wincap — Layer 4 primitive: capture a top-level window to PNG by process name.
// Usage: wincap <processName> <outFile.png>
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Per-monitor DPI awareness: without this, GetWindowRect returns virtualized
// coordinates on scaled displays and the capture clips to the top-left quadrant
SetProcessDpiAwarenessContext(new IntPtr(-4) /* PER_MONITOR_AWARE_V2 */);

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: wincap <processName> <outFile.png>");
    return 1;
}

var (processName, outFile) = (args[0], args[1]);

var proc = Process.GetProcessesByName(processName)
    .FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero);
if (proc is null)
{
    Console.Error.WriteLine($"No window found for process '{processName}'");
    return 2;
}

var hwnd = proc.MainWindowHandle;
// PW_RENDERFULLCONTENT captures composited content without foregrounding —
// deliberately NOT stealing focus so captures don't disturb the user
Thread.Sleep(150);

if (!GetWindowRect(hwnd, out var rect))
{
    Console.Error.WriteLine("GetWindowRect failed");
    return 3;
}

int w = rect.Right - rect.Left, h = rect.Bottom - rect.Top;
if (w <= 0 || h <= 0)
{
    Console.Error.WriteLine("Window has zero size");
    return 4;
}

using var bmp = new Bitmap(w, h);
using (var gfx = Graphics.FromImage(bmp))
{
    var hdc = gfx.GetHdc();
    // PW_RENDERFULLCONTENT (2) — required for GPU/Skia-composited windows
    PrintWindow(hwnd, hdc, 2);
    gfx.ReleaseHdc(hdc);
}

// crop to client area: PrintWindow output is window-rect based; client excludes
// the invisible resize borders and any remaining caption chrome
GetClientRect(hwnd, out var client);
var origin = new POINT { X = 0, Y = 0 };
ClientToScreen(hwnd, ref origin);
int cx = origin.X - rect.Left, cy = origin.Y - rect.Top;
int cw = client.Right, ch = client.Bottom;
Bitmap final = bmp;
if (cw > 0 && ch > 0 && (cx > 0 || cy > 0 || cw < w || ch < h))
{
    final = bmp.Clone(new Rectangle(cx, cy, cw, ch), bmp.PixelFormat);
}

var dir = Path.GetDirectoryName(Path.GetFullPath(outFile));
if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
final.Save(outFile, ImageFormat.Png);
Console.WriteLine($"Captured {final.Width}x{final.Height} (window {w}x{h}, client offset {cx},{cy}) -> {outFile}");
return 0;

[DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
[DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
[DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
[DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hWnd, out RECT rect);
[DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hWnd, ref POINT point);
[DllImport("user32.dll")] static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);

struct RECT { public int Left, Top, Right, Bottom; }
struct POINT { public int X, Y; }
