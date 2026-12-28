using System;
using System.Drawing;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Media;
using SeTalk.Core;
using Screen = System.Windows.Forms.Screen;
using Point = System.Drawing.Point;

namespace SeTalk;

internal partial class Flyout : Window
{
    private readonly Reader _reader;
    private readonly bool _player;
    private Selection? _selection;
    public event Action? Dismissed;

    public Flyout(Reader reader, bool player)
    {
        InitializeComponent();
        _reader = reader;
        _player = player;
        if (player)
        {
            Width = 238;
            Offer.Visibility = Visibility.Collapsed;
            Player.Visibility = Visibility.Visible;
            reader.Changed += UpdatePlayer;
            reader.Progress += fraction => Fill.Width = Math.Max(0, Math.Min(1, fraction)) * 104;
        }
        Native.MakePassive(this);
    }

    public void Suggest(Selection? selection)
    {
        _selection = selection;
        if (selection == null) Hide();
        else Display(selection.Anchor);
    }

    private void UpdatePlayer()
    {
        if (!_reader.IsPlaying) { Hide(); return; }
        bool paused = _reader.IsPaused;
        Status.Text = paused ? "Paused" : "Reading aloud";
        Pause.ToolTip = paused ? "Resume" : "Pause";
        AutomationProperties.SetName(Pause, (string)Pause.ToolTip);
        Symbol.Data = Geometry.Parse(paused ? "M1,0 L13,7 L1,14 Z" : "M1,0 H5 V14 H1 Z M9,0 H13 V14 H9 Z");
        if (!IsVisible) Display(System.Windows.Forms.Cursor.Position);
    }

    private void Display(Point point)
    {
        var work = Screen.FromPoint(point).WorkingArea;
        // Moving the HWND to the destination screen first lets Windows update its DPI.
        Native.Move(this, point.X, point.Y);
        double scale = Native.GetDpiForWindow(new WindowInteropHelper(this).Handle) / 96.0;
        int width = (int)Math.Ceiling(Width * scale);
        int height = (int)Math.Ceiling(Height * scale);
        int gap = (int)Math.Ceiling(10 * scale);
        var (x, y) = _player
            ? (work.Right - width - gap, work.Bottom - height - gap)
            : Placement.Near(point.X, point.Y, width, height, work.Left, work.Top, work.Right, work.Bottom, gap);
        Native.Move(this, x, y);
        Show();
    }

    private void ListenClick(object sender, RoutedEventArgs e)
    {
        var text = _selection?.Text;
        Dismissed?.Invoke();
        if (text != null) _reader.Read(text);
    }

    private void DismissClick(object sender, RoutedEventArgs e) => Dismissed?.Invoke();
    private void PauseClick(object sender, RoutedEventArgs e) => _reader.TogglePause();
    private void StopClick(object sender, RoutedEventArgs e) => _reader.Stop();
}
