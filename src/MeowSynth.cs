using System;
using System.Diagnostics;
using System.IO;
using System.Media;

namespace CatCursorWin
{
    internal sealed class MeowSynth
    {
        private readonly byte[][] _variants;
        private readonly Random _rng = new Random();
        private readonly Stopwatch _cooldown = Stopwatch.StartNew();
        private double _lastPlaySec = -10.0;

        public MeowSynth()
        {
            _variants = new byte[][]
            {
                GenerateMeowWav(560.0, 860.0, 500.0, 0.27),
                GenerateMeowWav(620.0, 920.0, 560.0, 0.24),
                GenerateMeowWav(520.0, 780.0, 470.0, 0.30)
            };
        }

        public void Play()
        {
            double now = _cooldown.Elapsed.TotalSeconds;
            if (now - _lastPlaySec < 0.45) return;
            _lastPlaySec = now;

            try
            {
                byte[] wav = _variants[_rng.Next(_variants.Length)];
                using (MemoryStream ms = new MemoryStream(wav, false))
                using (SoundPlayer sp = new SoundPlayer(ms))
                {
                    sp.Play();
                }
            }
            catch
            {
            }
        }

        private static byte[] GenerateMeowWav(double startHz, double peakHz, double endHz, double durationSec)
        {
            const int sampleRate = 22050;
            int samples = (int)(sampleRate * durationSec);
            short[] pcm = new short[samples];
            double phase = 0.0;
            double phase2 = 0.0;
            double phase3 = 0.0;

            for (int i = 0; i < samples; i++)
            {
                double t = (double)i / samples;
                // Smooth feline pitch contour: gentle rise to peak around t=0.35 then soft drop
                double freq;
                if (t < 0.35)
                {
                    double u = t / 0.35;
                    freq = startHz + (peakHz - startHz) * Math.Sin(u * Math.PI * 0.5);
                }
                else
                {
                    double u = (t - 0.35) / 0.65;
                    freq = peakHz + (endHz - peakHz) * (u * u * (3.0 - 2.0 * u));
                }

                // Subtle vibrato
                freq += Math.Sin(t * Math.PI * 8.0) * 14.0;

                // Soft attack & gentle decay envelope
                double env = 1.0;
                if (t < 0.08) env = t / 0.08;
                else if (t > 0.65) env = Math.Max(0.0, (1.0 - t) / 0.35);
                env = Math.Sin(env * Math.PI * 0.5);

                phase += 2.0 * Math.PI * freq / sampleRate;
                phase2 += 2.0 * Math.PI * (freq * 2.0) / sampleRate;
                phase3 += 2.0 * Math.PI * (freq * 3.0) / sampleRate;

                // Warm formant-ish timbre (fundamental + gentle 2nd/3rd harmonics)
                double vowelShift = 0.38 * Math.Sin(t * Math.PI);
                double val = Math.Sin(phase) * 0.65
                           + Math.Sin(phase2) * (0.24 + vowelShift * 0.18)
                           + Math.Sin(phase3) * (0.08 + vowelShift * 0.08);

                double sample = val * env * 0.28; // pleasant, non-startling volume
                int s = (int)(sample * 32767.0);
                if (s > 32767) s = 32767;
                if (s < -32768) s = -32768;
                pcm[i] = (short)s;
            }

            using (MemoryStream ms = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                int dataBytes = samples * 2;
                bw.Write(new char[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataBytes);
                bw.Write(new char[] { 'W', 'A', 'V', 'E' });
                bw.Write(new char[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // mono
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new char[] { 'd', 'a', 't', 'a' });
                bw.Write(dataBytes);
                for (int i = 0; i < samples; i++)
                {
                    bw.Write(pcm[i]);
                }
                return ms.ToArray();
            }
        }
    }
}
