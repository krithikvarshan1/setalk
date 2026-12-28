using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SeTalk;
using Point = System.Drawing.Point;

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
                await Test(app, stream);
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
            Title = "SeTalk test source", Content = input, Left = 50, Top = 50, Width = 500, Height = 200
        };
        window.ContentRendered += (_, _) =>
        {
            window.Activate();
            input.Focus();
            input.SelectAll();
        };
        return new Application().Run(window);
    }

    private static async Task Test(App app, MemoryStream stream)
    {
        var settings = (SettingsWindow)app.MainWindow;
        if (!settings.IsVisible || settings.Voices.Items.Count == 0) throw new Exception("Missing voices or settings.");
        Render(settings, "settings");
        Console.WriteLine($"Windows voice: {settings.Voices.SelectedItem}");
        settings.Hide();
        var popup = app.Windows.OfType<Flyout>().Single(w => w.Offer.IsVisible || w.Offer.Visibility == Visibility.Visible);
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
            popup.Suggest(selection);
            await Task.Delay(200);
            if (!popup.IsVisible || Native.GetForegroundWindow() != hwnd) throw new Exception("Popup stole focus.");
            Render(popup, "listen");
            ((Button)popup.Offer.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (popup.IsVisible || !player.IsVisible) throw new Exception("Listen did not open player.");
            player.UpdateLayout();
            Render(player, "player");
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
        var content = (FrameworkElement)window.Content;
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
