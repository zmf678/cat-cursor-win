// Adapted from miniongk/PawCursor, copyright (c) 2026 miniongk. See PawCursor.LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Media;

namespace CatCursorWin.Paw
{
sealed class Effects : IDisposable
{
    readonly Dictionary<string, SoundPlayer> players = new Dictionary<string, SoundPlayer>();
    readonly bool silent;
    bool disposed;
    string playing = "";
    string previous = "";
    double lastPat = -1, lastVoice = -1, lastSleep = -10, sleepStart;
    public int Volume
    {
        get; private set;
    }
    public readonly HashSet<string> Tested = new HashSet<string>();
    public static readonly string[] Names = { "meow", "chirp", "pat", "tap", "both", "rub", "drop", "roll", "fall", "purr", "sleep" };

    public Effects(bool testing)
    {
        silent = testing;
    }
    public void SetVolume(int level)
    {
        Stop();
        foreach (var sound in players.Values)
        {
            var stream = sound.Stream;
            sound.Dispose();
            stream.Dispose();
        }
        players.Clear();
        Volume = level;
        if (level == 0)
            return;
        foreach (string name in Names)
        {
            using (var source = typeof(Effects).Assembly.GetManifestResourceStream(name + ".wav"))
            {
                if (source == null)
                    throw new InvalidDataException(name);
                byte[] pcm;
                using (var input = new BinaryReader(source))
                    pcm = input.ReadBytes((int)source.Length);
                LoadPcm(name, pcm, level);
            }
        }
    }
    public void Speak(VoiceClip cue)
    {
        if (Volume == 0) return;
        if (!players.ContainsKey(cue.sound)) LoadPcm(cue.sound, (byte[])cue.pcm.Clone(), Volume);
        Play(cue.sound);
    }

    void LoadPcm(string name, byte[] pcm, int level)
    {
        if (pcm.Length < 48 || BitConverter.ToUInt32(pcm, 36) != 0x61746164 || BitConverter.ToInt16(pcm, 34) != 16)
            throw new InvalidDataException("Expected PCM16 WAV: " + name);
        for (int i = 44; i < pcm.Length - 1; i += 2)
        {
            int sample = BitConverter.ToInt16(pcm, i) * level / 100;
            pcm[i] = (byte)sample;
            pcm[i + 1] = (byte)(sample >> 8);
        }
        var player = new SoundPlayer(new MemoryStream(pcm, false));
        player.Load();
        players.Add(name, player);
    }
    void Play(string name)
    {
        if (Volume == 0)
            return;
        if (silent)
        {
            Tested.Add(name);
            return;
        }
        try
        {
            players[name].Play();
            playing = name;
        }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception) { }
    }
    public void Step(string state, double now, bool orange, int hit, bool voice)
    {
        if (state != previous)
        {
            if (playing == "sleep" || playing == "purr" || playing == "roll")
                Stop();
            if (previous == "stretch" && state != "spinFall")
                Play("drop");
            switch (state)
            {
                case "stretch":
                    Play("rub");
                    break;
                case "spinFall":
                    Play("fall");
                    break;
                case "roll":
                    Play("roll");
                    break;
                case "purr360":
                case "pet":
                    Play("purr");
                    break;
                case "sleep":
                    sleepStart = now;
                    lastSleep = now - 4;
                    break;
                case "meow":
                    voice = true;
                    break;
            }
            previous = state;
        }
        if (state == "sleep" && now - lastSleep > 3.5 && now - sleepStart < 14)
        {
            lastSleep = now;
            Play("sleep");
        }
        if (hit > 0 && now - lastPat > .105)
        {
            lastPat = now;
            Play(hit == 3 ? "both" : hit == 2 ? "tap" : "pat");
        }
        if (voice && now - lastVoice > .52)
        {
            lastVoice = now;
            Play(orange ? "chirp" : "meow");
        }
    }
    public void Stop()
    {
        string toStop = playing;
        playing = "";
        previous = "";
        if (silent || toStop == "")
            return;
        try { players[toStop].Stop(); }
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception) { }
    }
    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        SetVolume(0);
    }
}
}
