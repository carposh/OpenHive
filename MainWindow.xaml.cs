using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms.Integration;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace OpenHive;

public record ProgramRow(string Path, bool IsOn, ImageSource? Icon)
{
    public string Name => System.IO.Path.GetFileNameWithoutExtension(Path);
}

public partial class MainWindow : Window
{
    enum Phase { Ready, Opening, Running, Closing }

    const string Tutorial = "https://github.com/carposh/OpenHive/blob/main/TUTORIAL.md#";
    const string RunOnceKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\RunOnce";
    const string ClientKey = @"HKEY_CURRENT_USER\Software\Microsoft\Terminal Server Client";

    const double StageRatio = 16.0 / 9;
    const double UsualStage = 996;
    const double SmallestStage = 660;
    const double Overhang = 16;
    static readonly Thickness WoodEdges = new(10, 0, 10, 10);
    static readonly Thickness StageMargin = new(20, 10, 20, 16);

    readonly Settings settings = Settings.Load();
    readonly Link link = new(Link.PipeName, Process.GetCurrentProcess().SessionId);
    readonly Planner planner;
    readonly StartupApps startupApps = new();
    readonly ToggleButton[] days = new ToggleButton[7];

    WindowsFormsHost? host;
    SecondDesktop? desktop;
    Phase phase;
    DateTime openedAt;
    DateTime closingSince;
    bool startedBySchedule;
    bool closeWhenDone;
    bool isInCorner;
    bool cornerOnReturn;
    bool soundWhenOpened;
    DateTime putBackAt = DateTime.MaxValue;
    string? note;
    string? problemTitle;
    string pressed = "";
    string run = "";
    int keyOnItsWay;
    Rect normalBounds;
    WindowState normalState;

    public MainWindow()
    {
        InitializeComponent();
#if LITE
        Title = "OpenHive Lite";
#endif
        VersionLine.Text = $"{Title} {typeof(MainWindow).Assembly.GetName().Version!.ToString(3)}";
        ShowFrame(true);
        Loaded += (_, _) => FitWindow();
        planner = new Planner(settings);
        var names = CultureInfo.GetCultureInfo("en-US").DateTimeFormat;
        for (var i = 0; i < 7; i++)
        {
            days[i] = new ToggleButton
            {
                Style = (Style)FindResource("Day"),
                Content = names.DayNames[i][..1],
                ToolTip = names.DayNames[i],
                IsChecked = settings.Days[i],
            };
            System.Windows.Automation.AutomationProperties.SetName(days[i], names.DayNames[i]);
            days[i].Checked += SaveSettings;
            days[i].Unchecked += SaveSettings;
            DayRow.Children.Add(days[i]);
        }
        ScheduleBox.IsChecked = settings.ScheduleOn;
        ShowSettingValues();
        ScheduleBox.Checked += SaveSettings;
        ScheduleBox.Unchecked += SaveSettings;
        AwayBox.IsChecked = settings.OnlyWhenAway;
        AwayBox.Checked += SaveSettings;
        AwayBox.Unchecked += SaveSettings;
        SoundBox.IsChecked = settings.Sound;
        SoundBox.Checked += SaveSettings;
        SoundBox.Unchecked += SaveSettings;
        ShowPrograms();

        startupApps.PutBack();
        Application.Current.SessionEnding += (_, _) => startupApps.PutBack();
        link.AgentConnected += SendPrograms;
        link.AgentSaid += Hear;
        link.OpenedAgain += BringBack;
        link.Listen();

        planner.Refresh(DateTime.Now);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => Tick();
        timer.Start();
        ShowState();
    }

    void Tick()
    {
        if (DateTime.Now >= putBackAt)
        {
            putBackAt = DateTime.MaxValue;
            startupApps.PutBack();
        }
        var hasEnded = planner.Tick(DateTime.Now);
        if (hasEnded && startedBySchedule && phase is Phase.Running or Phase.Opening) CloseDesktop();
        if (planner.IsDue(Native.Unused))
        {
            if (phase == Phase.Ready)
            {
                planner.Done();
                startedBySchedule = true;
                OpenDesktop();
            }
            else if (phase == Phase.Running && link.HasAgent)
            {
                planner.Done();
                if (settings.StartKey != 0) link.Press(settings.StartKey);
                HideForSchedule();
                Notify("Your schedule started. The second desktop keeps running hidden. Click to show it.");
            }
        }

        if (phase == Phase.Running && !link.HasAgent && note == null && DateTime.Now - openedAt > TimeSpan.FromMinutes(1))
            note = "Your programs didn't open by themselves. Open OpenHive once inside the second desktop and they will.";
        if (phase == Phase.Closing && DateTime.Now - closingSince > TimeSpan.FromSeconds(20)) desktop?.Disconnect();
        if (phase == Phase.Closing && DateTime.Now - closingSince > TimeSpan.FromSeconds(30)) Finish(null);
        ShowState();
    }

    void Hear(string line)
    {
        var word = line.Split(' ', 2);
        if (word[0] == "failed") note = $"{word[1]} didn't open. Check that the file still exists.";
        if (word[0] is not ("pressed" or "blocked")) return;
        var key = KeyInterop.KeyFromVirtualKey(int.Parse(word[1]));
        keyOnItsWay = 0;
        pressed = word[0] == "pressed" ? $"Pressed {key} at {DateTime.Now:HH:mm}. " : $"Windows blocked {key} at {DateTime.Now:HH:mm}. ";
    }

    void Toggle(object sender, RoutedEventArgs e)
    {
        if (phase == Phase.Ready)
        {
            startedBySchedule = false;
            OpenDesktop();
        }
        else
        {
            planner.Done();
            CloseDesktop();
        }
    }

    async void OpenDesktop()
    {
        note = problemTitle = null;
        pressed = "";
        keyOnItsWay = 0;
        run = Guid.NewGuid().ToString();
        soundWhenOpened = settings.Sound;
        phase = Phase.Opening;
        ShowState();
        try
        {
            if (!Native.IsSwitchedOn && !await SwitchOnAsAdmin())
            {
                Finish("OpenHive needs your permission to switch on second desktops in Windows. Press Start to try again.");
                return;
            }
            Registry.SetValue(RunOnceKey, "OpenHive", $"\"{Environment.ProcessPath}\" --agent");
            Registry.SetValue(ClientKey, "RemoteDesktop_SuppressWhenMinimized", 2);
            startupApps.HoldBack();
            desktop = new SecondDesktop();
            desktop.Opened += () =>
            {
                phase = Phase.Running;
                openedAt = DateTime.Now;
                putBackAt = openedAt.AddMinutes(3);
                Native.KeepAwake(true);
                ShowState();
                if (!startedBySchedule) return;
                HideForSchedule();
                Notify("Your schedule started. The second desktop is open and hidden. Click to show it.");
            };
            desktop.Closed += Finish;
            Empty.Visibility = Visibility.Collapsed;
            Screen.Child = host = new WindowsFormsHost { Child = desktop };
            FitStage(null, null);
            UpdateLayout();
            desktop.Open(soundWhenOpened);
        }
        catch (Exception e) when (e is COMException or InvalidOperationException or UnauthorizedAccessException or IOException)
        {
            Finish(e.Message);
        }
    }

    static async Task<bool> SwitchOnAsAdmin()
    {
        try
        {
            using var helper = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--enable") { UseShellExecute = true, Verb = "runas" })!;
            await helper.WaitForExitAsync();
            return helper.ExitCode == 0 && Native.IsSwitchedOn;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    void SendPrograms()
    {
        ForgetRunOnce();
        if (putBackAt != DateTime.MaxValue) putBackAt = DateTime.Now.AddMinutes(1);
        string[] programs = [.. settings.SwitchedOn];
        var key = startedBySchedule || programs.Length > 0 ? settings.StartKey : 0;
        keyOnItsWay = key;
        link.Send(new Order(programs, key, settings.StartKeyDelay, run));
    }

    static void ForgetRunOnce()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunOnceKey["HKEY_CURRENT_USER\\".Length..], true);
        key?.DeleteValue("OpenHive", false);
    }

    void CloseDesktop()
    {
        if (phase == Phase.Closing) return;
        phase = Phase.Closing;
        closingSince = DateTime.Now;
        if (!Native.LogOffChild())
        {
            if (link.HasAgent) link.LogOff();
            else desktop?.Disconnect();
        }
        ShowState();
    }

    void Finish(string? problem)
    {
        if (phase == Phase.Closing) problem = null;
        if (startedBySchedule && problem != null) Notify("Your schedule couldn't run. " + problem);
        cornerOnReturn = false;
        problemTitle = problem == null ? null : phase == Phase.Running ? "The second desktop closed" : "The second desktop didn't open";
        phase = Phase.Ready;
        note = problem;
        startedBySchedule = false;
        Native.KeepAwake(false);
        putBackAt = DateTime.MaxValue;
        startupApps.PutBack();
        ForgetRunOnce();
        if (isInCorner) LeaveCorner(null, null);
        Empty.Visibility = Visibility.Visible;
        CloseScreen();
        ShowState();
        if (closeWhenDone) Close();
    }

    void CloseScreen()
    {
        if (host == null) return;
        host.Child = null;
        Screen.Child = null;
        host.Dispose();
        desktop?.Dispose();
        (host, desktop) = (null, null);
    }

    void ShowState()
    {
        var elapsed = DateTime.Now - openedAt;
        var length = elapsed.TotalHours >= 1 ? $"{(int)elapsed.TotalHours} h {elapsed.Minutes} min" : $"{Math.Max(0, (int)elapsed.TotalMinutes)} min";
        State.Text = phase switch { Phase.Opening => "Opening", Phase.Running => "Running", Phase.Closing => "Closing", _ => problemTitle ?? "Ready" };
        Detail.Text = note ?? phase switch
        {
            Phase.Opening => "Windows may ask for permission, then for your Windows password. A PIN won't work.",
            Phase.Running when keyOnItsWay != 0 => $"Pressing {KeyInterop.KeyFromVirtualKey(keyOnItsWay)} as soon as your macro is ready, or after {settings.StartKeyDelay} seconds at most. Keep this open.",
            Phase.Running => $"{pressed}Stop closes everything in the second desktop.",
            Phase.Closing => "Closing the programs in the second desktop.",
            _ when planner.IsWaiting => "Starts once this PC has been left alone for 5 minutes.",
            _ when settings.ScheduleOn => $"Starts at {settings.From} on the days you chose. Keep OpenHive open.",
            _ => "Your own desktop stays as it is.",
        };
        Length.Text = phase == Phase.Running ? length : "";
        CornerTime.Text = $"{State.Text} {Length.Text}";
        Go.Content = phase != Phase.Ready ? "Stop" : problemTitle == null ? "Start" : "Try again";
        Go.IsEnabled = phase is Phase.Ready or Phase.Running;
        Shrink.Visibility = phase == Phase.Running ? Visibility.Visible : Visibility.Collapsed;
        SoundNote.Visibility = phase == Phase.Ready || settings.Sound == soundWhenOpened ? Visibility.Collapsed : Visibility.Visible;
    }

    void FitStage(object? sender, SizeChangedEventArgs? e)
    {
        var pixel = PresentationSource.FromVisual(this)?.CompositionTarget.TransformFromDevice.M11 ?? 1;
        var scale = Math.Min(pixel, Math.Min((StageArea.ActualWidth - Wood.Width) / SecondDesktop.PixelsWide, (StageArea.ActualHeight - Wood.Height) / SecondDesktop.PixelsHigh));
        Stage.Width = Math.Max(0, SecondDesktop.PixelsWide * scale);
        Stage.Height = Math.Max(0, SecondDesktop.PixelsHigh * scale);
        Beam.Width = Stage.Width + WoodEdges.Left + WoodEdges.Right + 2 * Overhang;
        var tile = Honeycomb.Viewport;
        Honeycomb.Viewport = new Rect((Stage.Width - tile.Width) / 2, Stage.Height / 2 - tile.Height / 3, tile.Width, tile.Height);
    }

    Size Wood => isInCorner ? new Size(0, 0) : new Size(
        StageMargin.Left + StageMargin.Right + WoodEdges.Left + WoodEdges.Right + 2 * Overhang,
        StageMargin.Top + StageMargin.Bottom + WoodEdges.Bottom + Beam.Height);

    void ShowFrame(bool isShown)
    {
        Beam.Visibility = isShown ? Visibility.Visible : Visibility.Collapsed;
        Frame.BorderThickness = isShown ? WoodEdges : new Thickness(0);
        Framed.Margin = isShown ? StageMargin : new Thickness(0);
    }

    Size Surroundings()
    {
        var inside = (FrameworkElement)Content;
        return new Size(ActualWidth - inside.ActualWidth + Side.Width + Wood.Width, ActualHeight - inside.ActualHeight + Wood.Height);
    }

    void FitWindow()
    {
        var around = Surroundings();
        var room = SystemParameters.WorkArea;
        var wide = Math.Min(UsualStage, Math.Min(room.Width * 0.95 - around.Width, (room.Height * 0.95 - around.Height) * StageRatio));
        var width = Math.Max(MinWidth, wide + around.Width);
        var height = Math.Max(MinHeight, wide / StageRatio + around.Height);
        Left += (Width - width) / 2;
        Top += (Height - height) / 2;
        (Width, Height) = (width, height);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        ((HwndSource)PresentationSource.FromVisual(this)).AddHook(KeepRatio);
        Native.DarkenTitleBar(new WindowInteropHelper(this).Handle);
    }

    IntPtr KeepRatio(IntPtr window, int message, IntPtr edge, IntPtr bounds, ref bool handled)
    {
        const int sizing = 0x214;
        if (message != sizing || isInCorner) return IntPtr.Zero;
        var zoom = PresentationSource.FromVisual(this)!.CompositionTarget.TransformToDevice.M11;
        var around = Surroundings();
        var (aroundWide, aroundHigh) = (around.Width * zoom, around.Height * zoom);
        var area = Marshal.PtrToStructure<Native.Area>(bounds);
        var isHeightDragged = edge is Native.TopEdge or Native.BottomEdge;
        var wide = isHeightDragged ? (area.Bottom - area.Top - aroundHigh) * StageRatio : area.Right - area.Left - aroundWide;
        wide = Math.Clamp(wide, SmallestStage * zoom, Math.Max(SmallestStage * zoom, SecondDesktop.PixelsWide));
        var width = (int)Math.Round(wide + aroundWide);
        var height = (int)Math.Round(wide / StageRatio + aroundHigh);
        if (edge is Native.LeftEdge or Native.TopLeftEdge or Native.BottomLeftEdge) area.Left = area.Right - width;
        else area.Right = area.Left + width;
        if (edge is Native.TopEdge or Native.TopLeftEdge or Native.TopRightEdge) area.Top = area.Bottom - height;
        else area.Bottom = area.Top + height;
        Marshal.StructureToPtr(area, bounds, false);
        handled = true;
        return 1;
    }

    void EnterCorner(object? sender, RoutedEventArgs? e)
    {
        isInCorner = true;
        normalState = WindowState;
        WindowState = WindowState.Normal;
        normalBounds = new Rect(Left, Top, Width, Height);
        ShowFrame(false);
        Side.Visibility = Visibility.Collapsed;
        CornerBar.Visibility = Visibility.Visible;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.CanMinimize;
        Topmost = true;
        MinWidth = MinHeight = 0;
        Width = 400;
        Height = 225 + 30;
        Left = SystemParameters.WorkArea.Right - Width - 16;
        Top = SystemParameters.WorkArea.Bottom - Height - 16;
    }

    void LeaveCorner(object? sender, RoutedEventArgs? e)
    {
        isInCorner = false;
        Topmost = false;
        ResizeMode = ResizeMode.CanResize;
        WindowStyle = WindowStyle.SingleBorderWindow;
        CornerBar.Visibility = Visibility.Collapsed;
        Side.Visibility = Visibility.Visible;
        ShowFrame(true);
        MinWidth = 860;
        MinHeight = 450;
        (Left, Top, Width, Height) = (normalBounds.X, normalBounds.Y, normalBounds.Width, normalBounds.Height);
        if (WindowState != WindowState.Minimized) WindowState = normalState;
    }

    void HideForSchedule()
    {
        cornerOnReturn = true;
        WindowState = WindowState.Minimized;
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (!cornerOnReturn || WindowState == WindowState.Minimized) return;
        cornerOnReturn = false;
        if (!isInCorner) EnterCorner(null, null);
    }

    void Notify(string text)
    {
        var message = new System.Windows.Forms.NotifyIcon
        {
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!),
            Text = Title,
            Visible = true,
        };
        message.BalloonTipClosed += (_, _) => message.Dispose();
        message.BalloonTipClicked += (_, _) =>
        {
            message.Dispose();
            BringBack();
        };
        message.ShowBalloonTip(10_000, Title, text, System.Windows.Forms.ToolTipIcon.None);
    }

    void BringBack()
    {
        closeWhenDone = false;
        Show();
        if (WindowState == WindowState.Minimized) SystemCommands.RestoreWindow(this);
        Activate();
    }

    void HideCorner(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    void DragCorner(object sender, MouseButtonEventArgs e) => DragMove();

    void AddProgram(object sender, RoutedEventArgs e)
    {
        var picker = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Add a program",
            Filter = "Programs and macros|*.exe;*.lnk;*.ahk;*.bat;*.cmd|All files|*.*",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            DereferenceLinks = false,
            Multiselect = true,
        };
        if (picker.ShowDialog(this) != true) return;
        settings.Programs.AddRange(picker.FileNames.Except(settings.Programs));
        settings.Save();
        ShowPrograms();
    }

    void SwitchProgram(object sender, RoutedEventArgs e)
    {
        var box = (CheckBox)sender;
        var path = ((ProgramRow)box.DataContext).Path;
        settings.SwitchedOff.Remove(path);
        if (box.IsChecked != true) settings.SwitchedOff.Add(path);
        settings.Save();
        ShowFirstIcon();
    }

    void ShowProgramMenu(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        var path = ((ProgramRow)button.DataContext).Path;
        var place = settings.Programs.IndexOf(path);
        var menu = new ContextMenu { PlacementTarget = button, Placement = PlacementMode.Bottom };
        void Add(string text, bool canDo, Action change)
        {
            var item = new MenuItem { Header = text, IsEnabled = canDo };
            item.Click += (_, _) =>
            {
                settings.Programs.Remove(path);
                change();
                settings.Save();
                ShowPrograms();
            };
            menu.Items.Add(item);
        }
        Add("Move up", place > 0, () => settings.Programs.Insert(place - 1, path));
        Add("Move down", place < settings.Programs.Count - 1, () => settings.Programs.Insert(place + 1, path));
        Add("Remove", true, () => settings.SwitchedOff.Remove(path));
        menu.IsOpen = true;
    }

    void ShowPrograms()
    {
        ProgramList.ItemsSource = settings.Programs.Select(p => new ProgramRow(p, !settings.SwitchedOff.Contains(p), Native.IconOf(p))).ToList();
        ProgramsHint.Text = settings.Programs.Count == 0
            ? "Add your game and your macro. They open in the second desktop when you press Start."
            : "Switched-on programs open when you press Start, from top to bottom.";
        ShowFirstIcon();
    }

    void ShowFirstIcon()
    {
        var first = settings.SwitchedOn.FirstOrDefault();
        FirstIcon.Source = ProgramList.Items.Cast<ProgramRow>().FirstOrDefault(r => r.Path == first)?.Icon;
        OwnMark.Visibility = FirstIcon.Source == null ? Visibility.Visible : Visibility.Collapsed;
    }

    void ShowTab(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized) return;
        ProgramsPage.Visibility = sender == ProgramsTab ? Visibility.Visible : Visibility.Collapsed;
        SettingsPage.Visibility = sender == SettingsTab ? Visibility.Visible : Visibility.Collapsed;
        HelpPage.Visibility = sender == HelpTab ? Visibility.Visible : Visibility.Collapsed;
        Page.ScrollToTop();
    }

    void OpenTutorial(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(Tutorial + ((Button)sender).Tag) { UseShellExecute = true })?.Dispose();
        }
        catch (Win32Exception) { }
    }

    void SaveSettings(object sender, RoutedEventArgs e)
    {
        settings.ScheduleOn = ScheduleBox.IsChecked == true;
        settings.OnlyWhenAway = AwayBox.IsChecked == true;
        settings.Sound = SoundBox.IsChecked == true;
        if (Settings.IsTime(FromBox.Text)) settings.From = FromBox.Text;
        if (Settings.IsTime(ToBox.Text)) settings.To = ToBox.Text;
        if (int.TryParse(DelayBox.Text, out var delay) && delay >= 0) settings.StartKeyDelay = delay;
        settings.Days = [.. days.Select(d => d.IsChecked == true)];
        settings.Save();
        planner.Refresh(DateTime.Now);
        ShowSettingValues();
        ShowState();
    }

    void ShowSettingValues()
    {
        FromBox.Text = settings.From;
        ToBox.Text = settings.To;
        DelayBox.Text = settings.StartKeyDelay.ToString();
        KeyBox.Text = settings.StartKey == 0 ? "None" : KeyInterop.KeyFromVirtualKey(settings.StartKey).ToString();
        SchedulePart.Visibility = settings.ScheduleOn ? Visibility.Visible : Visibility.Collapsed;
    }

    void PickKey(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Tab) return;
        e.Handled = true;
        settings.StartKey = key == Key.Back ? 0 : KeyInterop.VirtualKeyFromKey(key);
        settings.Save();
        ShowSettingValues();
    }

    void AskForKey(object sender, KeyboardFocusChangedEventArgs e)
    {
        KeyBox.Text = "Press a key";
        KeyHint.Visibility = Visibility.Visible;
    }

    void StopAskingForKey(object sender, KeyboardFocusChangedEventArgs e)
    {
        KeyHint.Visibility = Visibility.Collapsed;
        ShowSettingValues();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (phase == Phase.Ready) return;
        e.Cancel = true;
        if (closeWhenDone) return;
        if (phase != Phase.Closing && MessageBox.Show(this, "Closing OpenHive also closes everything in the second desktop. Close it?", "OpenHive",
            MessageBoxButton.YesNo, MessageBoxImage.None, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        if (phase == Phase.Ready) Dispatcher.BeginInvoke(Close);
        else CloseOutOfSight();
    }

    void CloseOutOfSight()
    {
        closeWhenDone = true;
        Hide();
        CloseDesktop();
    }
}
