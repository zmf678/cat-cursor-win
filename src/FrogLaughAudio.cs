using System;
using System.IO;
using System.Media;

namespace CatCursorWin
{
    // The player owns the embedded stream for the full asynchronous playback.
    internal sealed class FrogLaughAudio : IDisposable
    {
        private Stream _stream;
        private SoundPlayer _player;
        private int _last = -1;
        private bool _playing;

        public void Sync(CatState s, bool visible)
        {
            if (!visible || !s.SoundEnabled || s.Coat != CatCoat.Frog || s.Action != CatAction.Laugh)
            {
                Stop();
                return;
            }
            if (_last == s.LaughNumber) return;
            _last = s.LaughNumber;
            try
            {
                if (_player == null)
                {
                    _stream = typeof(FrogLaughAudio).Assembly.GetManifestResourceStream("CatCursorWin.FrogLaugh.wav");
                    if (_stream == null) return;
                    _player = new SoundPlayer(_stream);
                    _player.Load();
                }
                _player.Play();
                _playing = true;
            }
            catch (InvalidOperationException) { Stop(); }
            catch (System.ComponentModel.Win32Exception) { Stop(); }
        }

        public void Stop()
        {
            if (!_playing) return;
            _playing = false;
            _player.Stop();
        }

        public void Dispose()
        {
            Stop();
            if (_player != null) _player.Dispose();
            if (_stream != null) _stream.Dispose();
        }
    }
}
