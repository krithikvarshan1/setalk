using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;

namespace SeTalk;

internal partial class SettingsWindow : Window
{
    private readonly Reader _reader;
    public event Action<bool>? AutomaticChanged;

    public SettingsWindow(Reader reader)
    {
        InitializeComponent();
        _reader = reader;
        Voices.ItemsSource = reader.Voices;
        Voices.SelectedItem = reader.Voice;
        Rate.Value = reader.Rate;
        Automatic.IsChecked = Preferences.Automatic;
        Startup.IsChecked = Preferences.StartAtLogin;
        UpdateRateLabel();

        Voices.SelectionChanged += (_, _) =>
        {
            if (Voices.SelectedItem is string name)
            {
                _reader.Voice = Preferences.Voice = name;
                Save();
            }
        };
        Rate.ValueChanged += (_, _) =>
        {
            _reader.Rate = Preferences.Rate = (int)Rate.Value;
            UpdateRateLabel();
            Save();
        };
        Automatic.Click += (_, _) =>
        {
            Preferences.Automatic = Automatic.IsChecked == true;
            AutomaticChanged?.Invoke(Preferences.Automatic);
            Save();
        };
        Startup.Click += (_, _) =>
        {
            if (Preferences.SetStartup(Startup.IsChecked == true)) return;
            Startup.IsChecked = Preferences.StartAtLogin;
            Hint.Text = "Windows blocked the change to startup settings.";
        };
    }

    public void ShowSettings()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    private void Save()
    {
        if (!Preferences.Save()) Hint.Text = "Windows couldn't save these changes. They apply to this session only.";
    }

    private void UpdateRateLabel() =>
        RateLabel.Text = _reader.Rate == 0 ? "Normal" : _reader.Rate.ToString("+0;-0");

    private void PreviewClick(object sender, RoutedEventArgs e) => _reader.Read(Sample.Text);
    private void HideClick(object sender, RoutedEventArgs e) => Hide();

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && !Voices.IsDropDownOpen) Hide();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
        base.OnClosing(e);
    }
}
