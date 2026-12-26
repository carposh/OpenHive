using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace OpenHive;

public static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        var mode = args.FirstOrDefault();
        if (mode == "--enable") return Native.SwitchOn() ? 0 : 1;
        if (mode == "--disable") return Native.WTSEnableChildSessions(false) ? 0 : 1;
        if (mode == "--selftest") return SelfTest.Run();

        var firstWait = mode == "--agent" ? 60_000 : 300;
        if (Agent.Run(Link.PipeName, Process.GetCurrentProcess().SessionId, firstWait, true) || mode == "--agent") return 0;

#if LITE
        System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
#endif
        new System.Windows.Application().Run(new MainWindow());
        return 0;
    }
}

static class SelfTest
{
    public static int Run()
    {
        var log = new List<string>();
        void Check(string name, bool ok) => log.Add((ok ? "ok    " : "FAIL  ") + name);

        var days = new bool[7];
        days[(int)DayOfWeek.Friday] = true;
        var night = new Settings { ScheduleOn = true, From = "22:00", To = "07:00", Days = days };
        var friday = new DateTime(2026, 12, 25);
        Check("night starts on its day", night.IsActive(friday.AddHours(22)));
        Check("night runs past midnight", night.IsActive(friday.AddHours(24 + 6.9)));
        Check("night ends on time", !night.IsActive(friday.AddHours(24 + 7)));
        Check("night ignores the morning before", !night.IsActive(friday.AddHours(5)));
        Check("night ignores other days", !night.IsActive(friday.AddHours(24 + 23)));
        var day = new Settings { ScheduleOn = true, From = "09:00", To = "17:00", Days = days };
        Check("day window opens", day.IsActive(friday.AddHours(9)));
        Check("day window closes", !day.IsActive(friday.AddHours(17)));
        Check("switched off means never", !new Settings { From = "00:00", To = "23:59" }.IsActive(friday.AddHours(12)));
        Check("bad times are refused", !Settings.IsTime("25:00") && !Settings.IsTime("abc") && Settings.IsTime("7:05"));

        var away = Planner.AwayTime;
        var noon = friday.AddHours(12);
        Planner Plan(bool onlyWhenAway) => new(new Settings { ScheduleOn = true, From = "09:00", To = "17:00", Days = days, OnlyWhenAway = onlyWhenAway });
        var waits = Plan(true);
        waits.Tick(friday.AddHours(8));
        Check("nothing is due before the schedule", !waits.IsDue(away));
        waits.Tick(noon);
        Check("schedule waits while the PC is used", !waits.IsDue(away - TimeSpan.FromSeconds(1)));
        Check("schedule runs once the PC is left alone", waits.IsDue(away));
        waits.Done();
        waits.Tick(noon.AddHours(1));
        Check("schedule runs once per window", !waits.IsDue(away));
        Check("schedule reports its end once", waits.Tick(friday.AddHours(17)) && !waits.Tick(friday.AddHours(18)));
        var exact = Plan(false);
        exact.Tick(friday.AddHours(8));
        exact.Tick(friday.AddHours(9));
        Check("exact schedule ignores use", exact.IsDue(TimeSpan.Zero));
        var late = Plan(false);
        late.Refresh(noon);
        var lateAway = Plan(true);
        lateAway.Refresh(noon);
        Check("opening the app late only starts it when away", !late.IsDue(away) && lateAway.IsDue(away) && !lateAway.IsDue(TimeSpan.Zero));
        Check("start key is F1 unless another is chosen", new Settings().StartKey == 0x70);
        Check("away time can be read", Native.Unused >= TimeSpan.Zero && Native.Unused < TimeSpan.FromDays(25));

        var testRoot = @"Software\OpenHive-test-" + Environment.ProcessId;
        var runKey = $@"HKEY_CURRENT_USER\{testRoot}\Microsoft\Windows\CurrentVersion\Run";
        var switchKey = $@"HKEY_CURRENT_USER\{testRoot}\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        byte[] on = [2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        byte[] off = [3, 0, 0, 0, 9, 9, 9, 9, 9, 9, 9, 9];
        foreach (var app in new[] { "unlisted", "on", "off", "changed" }) Registry.SetValue(runKey, app, "app.exe");
        Registry.SetValue(switchKey, "on", on);
        Registry.SetValue(switchKey, "off", off);
        byte[]? Switch(string app) => Registry.GetValue(switchKey, app, null) as byte[];
        var startup = new StartupApps(testRoot);
        startup.HoldBack();
        Check("startup apps are held back", Switch("unlisted")?[0] == 3 && Switch("on")?[0] == 3 && Switch("off")!.SequenceEqual(off));
        startup.HoldBack();
        Registry.SetValue(switchKey, "changed", off);
        new StartupApps(testRoot).PutBack();
        Check("startup apps are put back exactly", Switch("unlisted") == null && Switch("on")!.SequenceEqual(on) && Switch("off")!.SequenceEqual(off));
        Check("a change made meanwhile is kept", Switch("changed")!.SequenceEqual(off));
        startup.PutBack();
        Check("putting back twice changes nothing", Switch("unlisted") == null && Switch("on")!.SequenceEqual(on));
        Registry.CurrentUser.DeleteSubKeyTree(testRoot, false);

        var folder = Directory.CreateTempSubdirectory("openhive").FullName;
        var earlier = Path.Combine(folder, "earlier.json");
        var current = Path.Combine(folder, "current.json");
        File.WriteAllText(earlier, "{\"StartKey\":117}");
        Check("settings from the earlier name are kept", Settings.Load(current, earlier).StartKey == 117);
        File.WriteAllText(current, "{\"StartKey\":0}");
        Check("no key in earlier settings becomes F1", Settings.Load(current, earlier).StartKey == 0x70);
        File.WriteAllText(current, "{\"MacroKey\":0}");
        Check("newer settings win and can have no key", Settings.Load(current, earlier).StartKey == 0);
        var marker = Path.Combine(folder, "ran.txt");
        var script = Path.Combine(folder, "macro.bat");
        File.WriteAllText(script, $"@echo ran>>\"{marker}\"\r\n@exit\r\n");
        var pipe = "OpenHive-test-" + Environment.ProcessId;
        var link = new Link(pipe, 1);
        var said = new List<string>();
        link.AgentSaid += said.Add;
        link.AgentConnected += () => link.Send(new Order([script, Path.Combine(folder, "missing.exe")], 0, 0, "first"));
        link.Listen();
        Task.Run(() => Agent.Run(pipe, 2, 5000, false));
        SpinWait.SpinUntil(() => File.Exists(marker) && said.Count > 0, 10_000);
        Check("agent opens a program", File.Exists(marker));
        Check("agent reports a missing program", said.Contains("failed missing"));
        link.Send(new Order([script], 0x86, 0, "first"));
        Thread.Sleep(1500);
        Check("agent opens programs only once", File.Exists(marker) && File.ReadAllLines(marker).Length == 1);
        Check("the same start never presses twice", !said.Contains("pressed 134"));
        link.Send(new Order([script], 0x85, 0, "second"));
        SpinWait.SpinUntil(() => said.Contains("pressed 133"), 5000);
        Thread.Sleep(500);
        Check("a new start in an open desktop presses the key but opens nothing", said.Contains("pressed 133") && File.ReadAllLines(marker).Length == 1);
        Check("a free key is not claimed", !Native.IsClaimed(0x84));
        var release = new ManualResetEventSlim();
        var claimed = new ManualResetEventSlim();
        var macro = new Thread(() =>
        {
            Native.RegisterHotKey(IntPtr.Zero, 7, 0, 0x84);
            claimed.Set();
            release.Wait();
            Native.UnregisterHotKey(IntPtr.Zero, 7);
        });
        var clock = System.Diagnostics.Stopwatch.StartNew();
        link.Send(new Order([], 0x84, 25, "third"));
        Thread.Sleep(1500);
        Check("the key waits for the macro", !said.Contains("pressed 132"));
        macro.Start();
        claimed.Wait();
        Check("a claimed key is noticed", Native.IsClaimed(0x84));
        SpinWait.SpinUntil(() => said.Contains("pressed 132"), 8000);
        Check("the key is pressed soon after the macro is ready", said.Contains("pressed 132") && clock.Elapsed < TimeSpan.FromSeconds(8));
        release.Set();
        link.Press(0x87);
        SpinWait.SpinUntil(() => said.Contains("pressed 135"), 5000);
        Check("agent presses a key on request", said.Contains("pressed 135"));
        Check("a copy in the same session steps aside", Agent.Run(pipe, 1, 2000, false));
        Check("key input has the layout Windows expects", System.Runtime.InteropServices.Marshal.SizeOf<Native.Input>() == 40 && System.Runtime.InteropServices.Marshal.OffsetOf<Native.Input>("Key") == 8);

        using (var form = new System.Windows.Forms.Form())
        using (var desktop = new SecondDesktop())
        {
            form.Controls.Add(desktop);
            Check("remote desktop control accepts the child session settings", desktop.Prepare(false));
            Check("sound is off unless switched on", !new Settings().Sound && !desktop.HasSound && desktop.Prepare(true) && desktop.HasSound);
        }

        File.WriteAllLines(Path.Combine(Path.GetTempPath(), "openhive-selftest.txt"), log);
        return log.Any(l => l.StartsWith("FAIL")) ? 1 : 0;
    }
}
