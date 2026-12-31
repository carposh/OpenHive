using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace OpenHive;

static class Native
{
    [DllImport("wtsapi32.dll", SetLastError = true)]
    public static extern bool WTSEnableChildSessions(bool enable);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    static extern bool WTSIsChildSessionsEnabled(out bool enabled);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    static extern bool WTSGetChildSessionId(out uint id);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    static extern bool WTSLogoffSession(IntPtr server, uint id, bool wait);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool ExitWindowsEx(uint flags, uint reason);

    [DllImport("user32.dll", SetLastError = true)]
    static extern uint SendInput(uint count, Input[] inputs, int size);

    [DllImport("user32.dll")]
    static extern uint MapVirtualKey(uint code, uint kind);

    [DllImport("user32.dll")]
    static extern bool GetLastInputInfo(ref LastInput info);

    [StructLayout(LayoutKind.Sequential)]
    struct LastInput
    {
        public uint Size;
        public uint Time;
    }

    public static TimeSpan Unused
    {
        get
        {
            var last = new LastInput { Size = 8 };
            return GetLastInputInfo(ref last) ? TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - last.Time)) : TimeSpan.Zero;
        }
    }

    public const int LeftEdge = 1;
    public const int TopEdge = 3;
    public const int TopLeftEdge = 4;
    public const int TopRightEdge = 5;
    public const int BottomEdge = 6;
    public const int BottomLeftEdge = 7;

    [StructLayout(LayoutKind.Sequential)]
    public struct Area
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindow(string className, string title);

    [DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr window, uint message, IntPtr first, IntPtr second);

    public static IntPtr FindNatro() => FindWindow("AutoHotkeyGUI", "Natro Macro");

    public static void StartNatro(IntPtr window)
    {
        const uint natroCommand = 0x5550;
        const int start = 1;
        PostMessage(window, natroCommand, start, IntPtr.Zero);
    }

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

    [DllImport("user32.dll")]
    public static extern bool UnregisterHotKey(IntPtr window, int id);

    public static bool IsClaimed(int key)
    {
        const int alreadyRegistered = 1409;
        if (!RegisterHotKey(IntPtr.Zero, 1, 0, (uint)key)) return Marshal.GetLastWin32Error() == alreadyRegistered;
        UnregisterHotKey(IntPtr.Zero, 1);
        return false;
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    public static void DarkenTitleBar(IntPtr window)
    {
        const int useDarkMode = 20;
        const int captionColor = 35;
        var yes = 1;
        var blue = 0x775525;
        DwmSetWindowAttribute(window, useDarkMode, ref yes, sizeof(int));
        DwmSetWindowAttribute(window, captionColor, ref blue, sizeof(int));
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct FileInfo
    {
        public IntPtr Icon;
        public int Index;
        public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string Kind;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SHGetFileInfo(string path, uint attributes, ref FileInfo info, int size, uint flags);

    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr icon);

    public static ImageSource? IconOf(string path)
    {
        const uint largeIcon = 0x100;
        var info = new FileInfo();
        if (SHGetFileInfo(path, 0, ref info, Marshal.SizeOf<FileInfo>(), largeIcon) == IntPtr.Zero || info.Icon == IntPtr.Zero) return null;
        try { return Imaging.CreateBitmapSourceFromHIcon(info.Icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); }
        finally { DestroyIcon(info.Icon); }
    }

    [DllImport("kernel32.dll")]
    static extern uint SetThreadExecutionState(uint state);

    [StructLayout(LayoutKind.Explicit, Size = 40)]
    public struct Input
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(8)] public ushort Key;
        [FieldOffset(10)] public ushort Scan;
        [FieldOffset(12)] public uint Flags;
        [FieldOffset(16)] public uint Time;
        [FieldOffset(24)] public IntPtr Extra;
    }

    public static bool IsSwitchedOn
    {
        get
        {
            using var service = new ServiceController("TermService");
            return WTSIsChildSessionsEnabled(out var enabled) && enabled && service.Status == ServiceControllerStatus.Running;
        }
    }

    public static bool SwitchOn()
    {
        if (!WTSEnableChildSessions(true)) return false;
        using var service = new ServiceController("TermService");
        if (service.Status == ServiceControllerStatus.Stopped) service.Start();
        service.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(20));
        return true;
    }

    public static bool LogOffChild() => WTSGetChildSessionId(out var id) && id != uint.MaxValue && WTSLogoffSession(IntPtr.Zero, id, false);

    public static void LogOffHere() => ExitWindowsEx(4, 0);

    public static void KeepAwake(bool on) => SetThreadExecutionState(on ? 0x80000001 : 0x80000000);

    public static bool PressKey(ushort key)
    {
        var press = new Input { Type = 1, Key = key, Scan = (ushort)MapVirtualKey(key, 0) };
        var isDown = SendInput(1, [press], Marshal.SizeOf<Input>()) == 1;
        Thread.Sleep(60);
        press.Flags = 2;
        return SendInput(1, [press], Marshal.SizeOf<Input>()) == 1 && isDown;
    }
}
