using System;
using System.Collections.Generic;
using System.Linq;
using System.Speech.Synthesis;
using SeTalk.Core;

namespace SeTalk;

internal sealed class Reader : IDisposable
{
    private readonly SpeechSynthesizer _synth;
    private Prompt? _prompt;
    private IEnumerator<string>? _parts;
    private int _total, _finished;

    public string[] Voices { get; }
    public string Voice { get; set; }
    public int Rate { get; set; }
    public bool IsPlaying => _prompt != null;
    public bool IsPaused { get; private set; }
    public event Action? Changed;
    public event Action<double>? Progress;
    public event Action<string>? Failed;

    // Construct on the WPF dispatcher so speech events return to the UI thread.
    public Reader(SpeechSynthesizer synth, string preferredVoice, int rate)
    {
        _synth = synth;
        Voices = synth.GetInstalledVoices().Where(v => v.Enabled)
            .Select(v => v.VoiceInfo.Name).ToArray();
        if (Voices.Length == 0) throw new InvalidOperationException("No speech voices installed.");
        Voice = Voices.Contains(preferredVoice) ? preferredVoice : synth.Voice.Name;
        Rate = rate;
        _synth.SpeakProgress += OnProgress;
        _synth.SpeakCompleted += OnCompleted;
    }

    public void Read(string text)
    {
        Stop();
        text = Passage.Clean(text);
        if (text.Length == 0)
        {
            Failed?.Invoke("Copy some text first, then try again.");
            return;
        }
        _total = text.Length;
        _finished = 0;
        _parts = Passage.Split(text).GetEnumerator();
        Run(() =>
        {
            _synth.SelectVoice(Voice);
            _synth.Rate = Rate;
            Next();
        });
    }

    private void Next()
    {
        while (_parts != null && _parts.MoveNext())
        {
            string text = _parts.Current;
            if (string.IsNullOrWhiteSpace(text))
            {
                _finished += text.Length;
                continue;
            }
            _prompt = new Prompt(text, SynthesisTextFormat.Text);
            _synth.SpeakAsync(_prompt);
            Changed?.Invoke();
            return;
        }
        Reset();
    }

    private void OnProgress(object sender, SpeakProgressEventArgs e)
    {
        if (e.Prompt == _prompt)
            Progress?.Invoke((double)(_finished + e.CharacterPosition + e.CharacterCount) / _total);
    }

    private void OnCompleted(object sender, SpeakCompletedEventArgs e)
    {
        // A cancelled prompt can finish after its replacement has already started.
        if (e.Prompt != _prompt || _parts == null) return;
        if (e.Error != null)
        {
            PlaybackError();
            return;
        }
        if (e.Cancelled) { Reset(); return; }
        _finished += _parts.Current.Length;
        Run(Next);
    }

    public void TogglePause()
    {
        if (!IsPlaying) return;
        Run(() =>
        {
            if (IsPaused) _synth.Resume();
            else _synth.Pause();
            IsPaused = !IsPaused;
            Changed?.Invoke();
        });
    }

    public void Stop()
    {
        if (!IsPlaying) return;
        bool resume = IsPaused;
        Reset();
        Run(() =>
        {
            _synth.SpeakAsyncCancelAll();
            if (resume) _synth.Resume();
        });
    }

    private void Run(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException ||
            ex is PlatformNotSupportedException || ex is System.Runtime.InteropServices.COMException ||
            ex is System.IO.IOException || ex is System.FormatException)
        {
            PlaybackError();
        }
    }

    private void PlaybackError()
    {
        Reset();
        Failed?.Invoke("Couldn't play speech. Check your audio output and try another Windows voice.");
    }

    private void Reset()
    {
        _prompt = null;
        _parts?.Dispose();
        _parts = null;
        IsPaused = false;
        Progress?.Invoke(0);
        Changed?.Invoke();
    }

    public void Dispose()
    {
        Changed = null;
        Progress = null;
        Failed = null;
        Stop();
        _synth.SpeakCompleted -= OnCompleted;
        _synth.SpeakProgress -= OnProgress;
        _synth.Dispose();
    }
}
