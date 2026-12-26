using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OpenHive;

[ComImport, Guid("302d8188-0052-4807-806a-362b628f9ac5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IExtendedSettings
{
    void PutProperty([MarshalAs(UnmanagedType.BStr)] string name, [In] ref object value);
    void GetProperty([MarshalAs(UnmanagedType.BStr)] string name, out object value);
}

[ComVisible(true), Guid("336d5562-efa8-482e-8cb3-c5c0fc7a7db6"), InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
public interface IDesktopEvents
{
    [DispId(2)] void OnConnected();
    [DispId(4)] void OnDisconnected(int reason);
}

[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
public class DesktopEvents(Action connected, Action<int> disconnected) : IDesktopEvents
{
    public void OnConnected() => connected();
    public void OnDisconnected(int reason) => disconnected(reason);
}

class SecondDesktop() : AxHost("8b918b82-7985-4c24-89df-c33ad2bbfbcd")
{
#if LITE
    public const int PixelsWide = 1366;
    public const int PixelsHigh = 768;
    const int PlainLook = 0x1 | 0x2 | 0x4 | 0x20;
#else
    public const int PixelsWide = 1920;
    public const int PixelsHigh = 1080;
#endif

    const int PlayHere = 0;
    const int NoSound = 2;

    ConnectionPointCookie? cookie;

    public event Action? Opened;
    public event Action<string?>? Closed;

    protected override void CreateSink() =>
        cookie = new ConnectionPointCookie(GetOcx()!, new DesktopEvents(() => Opened?.Invoke(), ReportClosed), typeof(IDesktopEvents));

    protected override void DetachSink() => cookie?.Disconnect();

    public void Open(bool sound)
    {
        Prepare(sound);
        ((dynamic)GetOcx()!).Connect();
    }

    public bool Prepare(bool sound)
    {
        if (!IsHandleCreated) CreateHandle();
        dynamic control = GetOcx()!;
        control.Server = "localhost";
        control.DesktopWidth = PixelsWide;
        control.DesktopHeight = PixelsHigh;
        control.ColorDepth = 32;
        control.SecuredSettings3.KeyboardHookMode = 0;
        control.SecuredSettings3.AudioRedirectionMode = sound ? PlayHere : NoSound;
        var options = control.AdvancedSettings9;
        options.SmartSizing = true;
        options.EnableCredSspSupport = true;
        options.GrabFocusOnConnect = false;
        options.RedirectClipboard = false;
        options.RedirectDrives = false;
        options.RedirectPrinters = false;
#if LITE
        options.PerformanceFlags = PlainLook;
#endif
        object yes = true;
        var extended = (IExtendedSettings)GetOcx()!;
        extended.PutProperty("ConnectToChildSession", ref yes);
        extended.GetProperty("ConnectToChildSession", out var isChild);
        return isChild is true && cookie != null;
    }

    public bool HasSound => ((dynamic)GetOcx()!).SecuredSettings3.AudioRedirectionMode == PlayHere;

    public void Disconnect()
    {
        dynamic control = GetOcx()!;
        if (control.Connected != 0) control.Disconnect();
    }

    void ReportClosed(int reason)
    {
        string? problem = null;
        if (reason is not (1 or 2 or 3))
        {
            dynamic control = GetOcx()!;
            problem = $"{control.GetErrorDescription((uint)reason, (uint)control.ExtendedDisconnectReason)} (code {reason})";
        }
        BeginInvoke(() => Closed?.Invoke(problem));
    }
}
