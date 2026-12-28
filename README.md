# SeTalk

Select text and click **Listen** to hear it read aloud on Windows 11. SeTalk uses offline Windows voices and stays in your system tray.

<p>
  <img src="docs/listen.png" alt="Listen button beside a selection" width="170">
  <img src="docs/player.png" alt="Floating playback controls with pause, progress and stop" width="238">
</p>

## Get started

1. [Download SeTalk.exe](https://github.com/krithikvarshan1/setalk/raw/refs/heads/main/dist/SeTalk.exe) and save it somewhere you plan to keep it. There is no installer.
2. Open **SeTalk.exe** and click **Listen** to try the sample. Pick a voice and speed you find comfortable.
3. Switch to a browser or text editor. Drag across a paragraph, release the mouse, and click **Listen** beside the selection.
4. Use **Pause**, **Resume**, or **Stop** near the bottom-right corner of your screen.

Closing the settings window leaves SeTalk running. Click the purple waveform in the system tray to reopen it. Right-click the icon for playback controls or **Exit SeTalk**. **Start with Windows** is optional and off by default.

The executable is unsigned. Windows SmartScreen may warn about an unfamiliar publisher. Verify the SHA-256 hash on the [release page](https://github.com/krithikvarshan1/setalk/releases/latest) or build it yourself below.

<details>
<summary>See voice and reading speed settings</summary>

<img src="docs/settings.png" alt="SeTalk settings with a voice sample, speed slider, automatic popup and startup options" width="464">

</details>

## If the popup doesn't appear

- **Copy the passage**, then press **Ctrl + Alt + Space** or right-click the tray icon and choose **Read clipboard**. This also works when another program has reserved the shortcut.
- Check **Show Listen when I select text** in SeTalk. The popup disappears after a few seconds, when you press Escape, or when you switch apps.
- The popup depends on Windows UI Automation. Some PDF viewers, custom editors, remote desktops and elevated apps don't share a text selection. Scanned images need optical character recognition first.
- You can also try double-clicking a word, selecting with Shift and the arrow keys, or pressing Ctrl + A.

SeTalk uses the desktop speech voices available through Windows System.Speech. Some Narrator and online voices aren't available to desktop apps. If speech is silent, check your output device and volume, try another voice, and reopen SeTalk after installing a voice.

## Privacy

SeTalk runs locally. It doesn't send, save or log the text it reads. It checks mouse gestures and selection shortcuts, asks Windows for the selection, and ignores controls marked as passwords. It never changes the clipboard. It only reads clipboard text when you invoke **Read clipboard** or its shortcut. Check what you copied before playing it aloud.

Voice, speed and popup preferences are stored under `HKCU\Software\SeTalk`. Enabling startup adds a per-user `SeTalk` entry to the Windows Run key. To remove the app, turn off **Start with Windows**, exit from the tray and delete the executable.

## Build and test

Windows 11 includes the .NET Framework runtime required by the app. To compile the source, install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and run these commands from the repository root.

```powershell
dotnet build src/SeTalk -c Release
dotnet run --project tests/Logic -c Release
```

The portable app is `src/SeTalk/bin/Release/net48/SeTalk.exe`. The logic tests cover long selections, Unicode boundaries and placement on multiple monitors.

On an interactive Windows desktop with a desktop voice installed, exit any running copy of SeTalk and run the smoke test. It opens a second process with selected text, verifies the popup preserves focus, invokes Listen, and checks audio synthesized to a memory stream. Window renderings are saved in `artifacts`.

```powershell
dotnet build tests/Windows -c Release
.\tests\Windows\bin\Release\net48\WindowsTests.exe
```

The Windows workflow adds `--exercise-mouse` on its isolated runner to drag across the text and click Listen. The standard local test leaves your pointer alone.

## Contributors

- [Krithikvarshan B (@krithikvarshan1)](https://github.com/krithikvarshan1) · Project creator and maintainer
