using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace SeTalk;

internal sealed class SelectionMonitor : IDisposable
{
    private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(32) };
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly int _myProcess = Process.GetCurrentProcess().Id;
    private readonly Action<Selection?> _show;
    private readonly Func<bool> _overPopup;
    private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
    private readonly AutoResetEvent _signal = new AutoResetEvent(false);
    private volatile bool _disposed;
    private Action? _pending;
    private int _revision;
    private Point _downAt, _anchor;
    private bool _mouseDown, _ignoreMouse, _doubleClick, _keyboard, _selecting, _enabled;
    private long _lastClick = -10000, _readAt, _hideAt;
    private IntPtr _source;

    public SelectionMonitor(Action<Selection?> show, Func<bool> overPopup)
    {
        _show = show;
        _overPopup = overPopup;
        _timer.Tick += Tick;
        // Keep at most one pending query, even if a third-party provider stops responding.
        var worker = new Thread(Work) { IsBackground = true, Name = "Selection reader" };
        worker.SetApartmentState(ApartmentState.MTA);
        worker.Start();
    }

    public bool Enabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            _timer.IsEnabled = value;
            if (!value) Dismiss();
        }
    }

    public void Dismiss()
    {
        _revision++;
        _readAt = _hideAt = 0;
        _source = IntPtr.Zero;
        _show(null);
    }

    private static bool Down(int key) => Native.GetAsyncKeyState(key) < 0;

    private void Tick(object sender, EventArgs args)
    {
        long now = _clock.ElapsedMilliseconds;
        var foreground = Native.GetForegroundWindow();
        if (_source != IntPtr.Zero && (foreground != _source || Down(0x1B))) Dismiss();
        if (_hideAt != 0 && now >= _hideAt && !_overPopup()) Dismiss();

        bool pressed = Down(Forms.SystemInformation.MouseButtonsSwapped ? 2 : 1);
        bool shift = Down(0x10);
        if (pressed && !_mouseDown)
        {
            _mouseDown = true;
            _ignoreMouse = _overPopup();
            if (_ignoreMouse) return;
            Dismiss();
            var point = Forms.Cursor.Position;
            _doubleClick = now - _lastClick <= Native.GetDoubleClickTime()
                && Math.Abs(point.X - _downAt.X) <= 5 && Math.Abs(point.Y - _downAt.Y) <= 5;
            _lastClick = now;
            _downAt = point;
        }
        else if (!pressed && _mouseDown)
        {
            _mouseDown = false;
            var point = Forms.Cursor.Position;
            if (!_ignoreMouse && !_overPopup() && (shift || _doubleClick ||
                Math.Abs(point.X - _downAt.X) >= 3 || Math.Abs(point.Y - _downAt.Y) >= 3))
                Schedule(foreground, point, false, now);
        }

        // Only sample selection shortcuts. No keyboard hook, typing buffer or clipboard copy.
        bool navigation = shift && (Down(0x25) || Down(0x26) || Down(0x27) || Down(0x28) ||
            Down(0x21) || Down(0x22) || Down(0x23) || Down(0x24));
        if (navigation || (Down(0x11) && Down(0x41))) _selecting = true;
        else if (_selecting && !shift)
        {
            _selecting = false;
            Schedule(foreground, Forms.Cursor.Position, true, now);
        }

        if (_readAt == 0 || now < _readAt) return;
        _readAt = 0;
        var version = _revision;
        var source = _source;
        var anchor = _anchor;
        bool keyboard = _keyboard;
        Interlocked.Exchange(ref _pending, () =>
        {
            var selection = SelectionReader.Read(source, anchor, keyboard);
            if (_disposed) return;
            _ui.BeginInvoke(new Action(() =>
            {
                if (_disposed || version != _revision || source != Native.GetForegroundWindow()) return;
                if (selection == null || _clock.ElapsedMilliseconds - now > 2000) Dismiss();
                else
                {
                    _hideAt = _clock.ElapsedMilliseconds + 8500;
                    _show(selection);
                }
            }));
        });
        _signal.Set();
    }

    private void Schedule(IntPtr foreground, Point anchor, bool keyboard, long now)
    {
        Dismiss();
        Native.GetWindowThreadProcessId(foreground, out int pid);
        if (foreground == IntPtr.Zero || pid == _myProcess) return;
        _source = foreground;
        _anchor = anchor;
        _keyboard = keyboard;
        _readAt = now + 110;
    }

    private void Work()
    {
        while (true)
        {
            _signal.WaitOne();
            if (_disposed) break;
            Interlocked.Exchange(ref _pending, null)?.Invoke();
        }
        _signal.Dispose();
    }

    public void Dispose()
    {
        _disposed = true;
        _timer.Stop();
        _signal.Set();
    }
}
