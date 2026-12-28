using System;
using System.IO;
using System.Reflection;
using System.Security;
using Microsoft.Win32;

namespace SeTalk;

internal static class Preferences
{
    private const string SettingsKey = @"Software\SeTalk";
    private const string StartupKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private static string StartupCommand => $"\"{Assembly.GetEntryAssembly()!.Location}\" --background";

    public static string Voice { get; set; } = "";
    public static int Rate { get; set; }
    public static bool Automatic { get; set; } = true;
    public static bool StartAtLogin { get; private set; }

    public static bool Load() => Access(() =>
    {
        using var key = Registry.CurrentUser.OpenSubKey(SettingsKey);
        Voice = key?.GetValue("Voice") as string ?? "";
        Rate = key?.GetValue("Rate") is int value && value >= -5 && value <= 5 ? value : 0;
        Automatic = !Equals(key?.GetValue("Automatic"), 0);
        using var run = Registry.CurrentUser.OpenSubKey(StartupKey);
        StartAtLogin = run?.GetValue("SeTalk") as string == StartupCommand;
    });

    public static bool Save() => Access(() =>
    {
        using var key = Registry.CurrentUser.CreateSubKey(SettingsKey);
        key.SetValue("Voice", Voice);
        key.SetValue("Rate", Rate);
        key.SetValue("Automatic", Automatic ? 1 : 0);
    });

    public static bool SetStartup(bool enable) => Access(() =>
    {
        using var run = Registry.CurrentUser.CreateSubKey(StartupKey);
        if (enable) run.SetValue("SeTalk", StartupCommand);
        else run.DeleteValue("SeTalk", false);
        StartAtLogin = enable;
    });

    private static bool Access(Action action)
    {
        try { action(); return true; }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is SecurityException || ex is IOException)
        {
            return false;
        }
    }
}
