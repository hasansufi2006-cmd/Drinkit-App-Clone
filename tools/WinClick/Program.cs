// winclick — send a left-click at client coordinates of a window by process name.
// Usage: winclick <processName> <clientX> <clientY>
using System.Diagnostics;
using System.Runtime.InteropServices;

if (args.Length != 3 || !int.TryParse(args[1], out var cx) || !int.TryParse(args[2], out var cy))
{
    Console.Error.WriteLine("Usage: winclick <processName> <clientX> <clientY>");
    return 1;
}

// window discovery with retry — MainWindowHandle is transiently zero right after launch
Process? proc = null;
for (var i = 0; i < 20 && proc is null; i++)
{
    proc = Process.GetProcessesByName(args[0]).FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero);
    if (proc is null) Thread.Sleep(500);
}
if (proc is null)
{
    Console.Error.WriteLine($"No window for process '{args[0]}' after 10s");
    return 2;
}

var hwnd = proc.MainWindowHandle;

// Foreground lock workaround: tap ALT, raise z-order, then focus — retry until we own the foreground
for (var attempt = 0; attempt < 5 && GetForegroundWindow() != hwnd; attempt++)
{
    keybd_event(0x12, 0, 0, 0);           // ALT down
    keybd_event(0x12, 0, 2, 0);           // ALT up
    SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002); // HWND_TOP, NOSIZE|NOMOVE
    SetForegroundWindow(hwnd);
    Thread.Sleep(200);
}
if (GetForegroundWindow() != hwnd)
{
    Console.Error.WriteLine("Could not bring window to foreground");
    return 5;
}
Thread.Sleep(150);

var pt = new POINT { X = cx, Y = cy };
ClientToScreen(hwnd, ref pt);

// safety: only click if the point actually belongs to OUR window (never another app)
var hit = WindowFromPoint(pt);
var hitRoot = GetAncestor(hit, 2); // GA_ROOT
if (hitRoot != hwnd && hit != hwnd)
{
    Console.Error.WriteLine($"Point ({pt.X},{pt.Y}) is over another window — aborting click");
    return 6;
}

// absolute move (normalized 0..65535 over the virtual desktop), then click
int vw = GetSystemMetrics(78), vh = GetSystemMetrics(79); // SM_CXVIRTUALSCREEN/SM_CYVIRTUALSCREEN
int vx = GetSystemMetrics(76), vy = GetSystemMetrics(77); // SM_XVIRTUALSCREEN/SM_YVIRTUALSCREEN
int nx = (int)(((pt.X - vx) * 65535.0) / (vw - 1));
int ny = (int)(((pt.Y - vy) * 65535.0) / (vh - 1));

var move = new INPUT[1];
move[0].type = 0;
move[0].mi.dx = nx; move[0].mi.dy = ny;
move[0].mi.dwFlags = 0x0001 | 0x8000 | 0x4000; // MOVE | ABSOLUTE | VIRTUALDESK
SendInput(1, move, Marshal.SizeOf<INPUT>());
Thread.Sleep(200);

var down = new INPUT[1];
down[0].type = 0;
down[0].mi.dx = nx; down[0].mi.dy = ny;
down[0].mi.dwFlags = 0x0002 | 0x8000 | 0x4000; // LEFTDOWN
SendInput(1, down, Marshal.SizeOf<INPUT>());
Thread.Sleep(90);

var up = new INPUT[1];
up[0].type = 0;
up[0].mi.dx = nx; up[0].mi.dy = ny;
up[0].mi.dwFlags = 0x0004 | 0x8000 | 0x4000; // LEFTUP
SendInput(1, up, Marshal.SizeOf<INPUT>());

Console.WriteLine($"Clicked client ({cx},{cy}) -> screen ({pt.X},{pt.Y})");
return 0;

[DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
[DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
[DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);
[DllImport("user32.dll")] static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, uint dwExtraInfo);
[DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT point);
[DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hWnd, uint flags);
[DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hWnd, ref POINT point);
[DllImport("user32.dll")] static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
[DllImport("user32.dll")] static extern int GetSystemMetrics(int nIndex);

struct POINT { public int X, Y; }

[StructLayout(LayoutKind.Sequential)]
struct INPUT
{
    public uint type;
    public MOUSEINPUT mi;
}

[StructLayout(LayoutKind.Sequential)]
struct MOUSEINPUT
{
    public int dx, dy;
    public uint mouseData, dwFlags, time;
    public IntPtr dwExtraInfo;
}
