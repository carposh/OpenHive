using Microsoft.Win32;

namespace OpenHive;

public class StartupApps(string root = "Software")
{
    static readonly byte[] Off = [3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];

    readonly string run = root + @"\Microsoft\Windows\CurrentVersion\Run";
    readonly string switches = root + @"\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    readonly string heldBack = root + @"\OpenHive\HeldBackStartup";

    public void HoldBack()
    {
        PutBack();
        using var apps = Registry.CurrentUser.OpenSubKey(run);
        if (apps == null) return;
        using var states = Registry.CurrentUser.CreateSubKey(switches);
        using var held = Registry.CurrentUser.CreateSubKey(heldBack);
        foreach (var name in apps.GetValueNames())
        {
            var state = states.GetValue(name) as byte[] ?? [];
            if (state.Length > 0 && state[0] % 2 == 1) continue;
            held.SetValue(name, state, RegistryValueKind.Binary);
            held.Flush();
            states.SetValue(name, Off, RegistryValueKind.Binary);
        }
    }

    public void PutBack()
    {
        using (var held = Registry.CurrentUser.OpenSubKey(heldBack))
        {
            if (held == null) return;
            using var states = Registry.CurrentUser.CreateSubKey(switches);
            foreach (var name in held.GetValueNames())
            {
                if (states.GetValue(name) is not byte[] now || !now.SequenceEqual(Off)) continue;
                if (held.GetValue(name) is byte[] { Length: > 0 } before) states.SetValue(name, before, RegistryValueKind.Binary);
                else states.DeleteValue(name, false);
            }
        }
        Registry.CurrentUser.DeleteSubKeyTree(heldBack, false);
    }
}
