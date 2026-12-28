using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SeTalk;
using Point = System.Drawing.Point;
using Cursor = System.Windows.Forms.Cursor;

internal static class Program
{
    private const string Sample = "Select this sentence to try SeTalk.";

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains("--source")) return ShowSource();
        using var stream = new MemoryStream();
        var app = new App(synth => synth.SetOutputToWaveStream(stream));
        app.InitializeComponent();
        app.Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                await Test(app, stream, args.Contains("--exercise-mouse"));
                Console.WriteLine("Windows smoke test passed.");
                app.Shutdown();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                app.Shutdown(1);
            }
        }, DispatcherPriority.ApplicationIdle);
        return app.Run();
    }

    private static int ShowSource()
    {
        var input = new TextBox { Text = Sample, FontSize = 16, Margin = new Thickness(20) };
        var window = new Window
        {
            Title = "SeTalk test source", Content = input, Left = 50, Top = 50, Width = 500, Height = 200,
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize
        };
        window.ContentRendered += (_, _) =>
        {
            window.Activate();
            input.Focus();
            input.SelectAll();
        };
        return new Application().Run(window);
    }

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint flags, uint x, uint y, uint data, UIntPtr extra);

    // Exercise real mouse input only in the opt-in, isolated Windows runner.
    private static async Task DragSelection(IntPtr source)
    {
        Cursor.Position = new Point(490, 85);
        if (Native.GetForegroundWindow() != source ||
            Native.GetAncestor(Native.WindowFromPoint(Cursor.Position), 2) != source)
            throw new Exception("Test source not under the pointer.");
        mouse_event(2, 0, 0, 0, UIntPtr.Zero);
        try
        {
            await Task.Delay(180);
            Cursor.Position = new Point(72, 85);
            await Task.Delay(180);
        }
        finally { mouse_event(4, 0, 0, 0, UIntPtr.Zero); }
    }

    private static async Task Test(App app, MemoryStream stream, bool exerciseMouse)
    {
        var settings = (SettingsWindow)app.MainWindow;
        if (!settings.IsVisible || settings.Voices.Items.Count == 0) throw new Exception("Missing voices or settings.");
        Render(settings, "settings");
        Console.WriteLine($"Windows voice: {settings.Voices.SelectedItem}");
        settings.Hide();
        var popup = app.Windows.OfType<Flyout>().Single(w => w.Offer.Visibility == Visibility.Visible);
        var player = app.Windows.OfType<Flyout>().Single(w => w != popup);

        using var source = Process.Start(new ProcessStartInfo
        {
            FileName = typeof(Program).Assembly.Location, Arguments = "--source", UseShellExecute = false
        });
        try
        {
            await WaitUntil(() => { source.Refresh(); return source.MainWindowHandle != IntPtr.Zero; }, "source window");
            var hwnd = source.MainWindowHandle;
            await WaitUntil(() => Native.GetForegroundWindow() == hwnd, "foreground");
            await Task.Delay(350);
            var selection = await Task.Run(() => SelectionReader.Read(hwnd, new Point(120, 115), false));
            if (selection?.Text != Sample) throw new Exception("Couldn't read the other process's text selection.");
            Console.WriteLine("UI Automation read the selected sentence.");
            if (exerciseMouse)
            {
                await DragSelection(hwnd);
                await WaitUntil(() => popup.IsVisible, "popup after drag selection");
                Console.WriteLine("Mouse selection triggered the popup.");
            }
            else popup.Suggest(selection);
            await Task.Delay(200);
            if (!popup.IsVisible || Native.GetForegroundWindow() != hwnd) throw new Exception("Popup stole focus.");
            Render(popup, "listen");
            bool started = false;
            player.IsVisibleChanged += (_, _) =>
            {
                if (!player.IsVisible) return;
                started = true;
                player.Dispatcher.InvokeAsync(() => Render(player, "player"), DispatcherPriority.Send);
            };
            var listen = (Button)popup.Offer.Children[0];
            if (exerciseMouse)
            {
                var target = listen.PointToScreen(new System.Windows.Point(45, 18));
                Cursor.Position = new Point((int)target.X, (int)target.Y);
                await Task.Delay(120);
                if (!listen.IsMouseOver) throw new Exception("Listen is not under the pointer.");
                mouse_event(2, 0, 0, 0, UIntPtr.Zero);
                try { await Task.Delay(140); }
                finally { mouse_event(4, 0, 0, 0, UIntPtr.Zero); }
                await WaitUntil(() => started, "playback after mouse click");
                if (Native.GetForegroundWindow() != hwnd) throw new Exception("Listen click stole focus.");
                Console.WriteLine("Listen click started playback without stealing focus.");
            }
            else listen.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (popup.IsVisible || !started) throw new Exception("Listen did not open player.");
            await WaitUntil(() => !player.IsVisible, "speech completion");
            if (stream.Length < 1000) throw new Exception("Speech output is empty.");
            Console.WriteLine($"Synthesized {stream.Length} bytes.");
        }
        finally
        {
            if (!source.HasExited) source.CloseMainWindow();
        }
    }

    private static async Task WaitUntil(Func<bool> ready, string description)
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            if (ready()) return;
            await Task.Delay(100);
        }
        throw new TimeoutException(description);
    }

    private static void Render(Window window, string name)
    {
        var content = window;
        var image = new RenderTargetBitmap((int)Math.Ceiling(content.ActualWidth * 2),
            (int)Math.Ceiling(content.ActualHeight * 2), 192, 192, PixelFormats.Pbgra32);
        image.Render(content);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        Directory.CreateDirectory("artifacts");
        using var file = File.Create($"artifacts/{name}.png");
        encoder.Save(file);
    }
}
