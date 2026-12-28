using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace SeTalk;

public partial class App : Application
{
    private readonly Action<SpeechSynthesizer> _setOutput;

    public App() : this(synth => synth.SetOutputToDefaultAudioDevice()) { }

    internal App(Action<SpeechSynthesizer> setOutput) => _setOutput = setOutput;

    private EventWaitHandle? _open;
    private RegisteredWaitHandle? _openRegistration;
    private Forms.NotifyIcon? _tray;
    private SettingsWindow? _settings;
    private Reader? _reader;
    private SelectionMonitor? _monitor;
    private IntPtr _hwnd;
    private bool _hotkey;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _open = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\SeTalk.Open", out bool first);
        if (!first)
        {
            _open.Set();
            Shutdown();
            return;
        }

        bool loaded = Preferences.Load();
        try
        {
            var synth = new SpeechSynthesizer();
            _setOutput(synth);
            _reader = new Reader(synth, Preferences.Voice, Preferences.Rate);
        }
        catch (Exception)
        {
            MessageBox.Show("SeTalk couldn't start Windows speech. Check your audio output and install a desktop voice in Windows speech settings, then reopen SeTalk.",
                "SeTalk", MessageBoxButton.OK, MessageBoxImage.Warning);
            Shutdown(1);
            return;
        }

        _settings = new SettingsWindow(_reader);
        MainWindow = _settings;
        _hwnd = new WindowInteropHelper(_settings).EnsureHandle();
        HwndSource.FromHwnd(_hwnd).AddHook(OnMessage);
        _hotkey = Native.RegisterHotKey(_hwnd, Native.ClipboardHotkey, Native.CtrlAltNoRepeat, Native.Space);
        if (!_hotkey) _settings.Hint.Text = "Shortcut in use. Right-click SeTalk in the tray and choose Read clipboard.";

        var popup = new Flyout(_reader, player: false);
        var player = new Flyout(_reader, player: true);
        _monitor = new SelectionMonitor(popup.Suggest, () => popup.IsMouseOver || player.IsMouseOver);
        popup.Dismissed += _monitor.Dismiss;
        _monitor.Enabled = Preferences.Automatic;
        _settings.AutomaticChanged += enabled => _monitor.Enabled = enabled;
        _tray = CreateTray(_settings, _reader);
        _reader.Failed += Notify;
        _openRegistration = ThreadPool.RegisterWaitForSingleObject(_open,
            (_, _) => Dispatcher.BeginInvoke(new Action(_settings.ShowSettings)), null, Timeout.Infinite, false);
        if (!e.Args.Contains("--background")) _settings.ShowSettings();
        if (!loaded) Notify("Your saved preferences couldn't be loaded. Using defaults.");
    }

    private Forms.NotifyIcon CreateTray(SettingsWindow settings, Reader reader)
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Open SeTalk", null, (_, _) => settings.ShowSettings());
        menu.Items.Add("Read clipboard", null, (_, _) => ReadClipboard());
        var pause = menu.Items.Add("Pause", null, (_, _) => reader.TogglePause());
        var stop = menu.Items.Add("Stop", null, (_, _) => reader.Stop());
        menu.Opening += (_, _) =>
        {
            pause.Text = reader.IsPaused ? "Resume" : "Pause";
            pause.Enabled = stop.Enabled = reader.IsPlaying;
        };
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Exit SeTalk", null, (_, _) => Shutdown());
        var tray = new Forms.NotifyIcon
        {
            Text = "SeTalk • Select text to listen",
            Icon = Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath) ?? SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true
        };
        tray.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) settings.ShowSettings();
        };
        return tray;
    }

    private IntPtr OnMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == Native.HotkeyMessage && wParam.ToInt32() == Native.ClipboardHotkey)
        {
            handled = true;
            ReadClipboard();
        }
        return IntPtr.Zero;
    }

    private void ReadClipboard()
    {
        _monitor?.Dismiss();
        try { _reader?.Read(Clipboard.GetText()); }
        catch (ExternalException) { Notify("The clipboard is busy. Copy the text and try again."); }
    }

    private void Notify(string message) =>
        _tray?.ShowBalloonTip(4000, "SeTalk", message, Forms.ToolTipIcon.Warning);

    protected override void OnExit(ExitEventArgs e)
    {
        _openRegistration?.Unregister(null);
        _open?.Dispose();
        if (_hotkey) Native.UnregisterHotKey(_hwnd, Native.ClipboardHotkey);
        _monitor?.Dispose();
        _tray?.Dispose();
        _reader?.Dispose();
        base.OnExit(e);
    }
}
