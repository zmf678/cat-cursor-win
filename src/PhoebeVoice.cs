using System;
using System.IO;
using CatCursorWin.Paw;

namespace CatCursorWin.Paw
{
    internal static class PhoebeVoice
    {
        internal static readonly string[] Titles = { "哇菲比啾比", "菲啾比", "菲八" };
        internal static readonly string[] Sounds = { "PhoebeWow", "PhoebeChirp", "PhoebeBa" };
        static readonly VoiceClip[] clips = new VoiceClip[Sounds.Length];
        internal static VoiceClip Get(int index)
        {
            return clips[index] ?? (clips[index] = new VoiceClip(Sounds[index],Titles[index]));
        }
    }

    // Detect syllables once from the mono PCM16 recordings, including the
    // short silences. The envelope clock is independent of the frame rate.
    internal sealed class VoiceClip
    {
        internal readonly string sound, title;
        internal readonly byte[] pcm;
        internal readonly double seconds;
        readonly double[] levels;
        const int Rate=50;

        internal VoiceClip(string name,string caption)
        {
            sound=name;
            title=caption;
            using(var source=typeof(VoiceClip).Assembly.GetManifestResourceStream(sound+".wav"))
            {
                if(source==null) throw new InvalidDataException(sound);
                using(var reader=new BinaryReader(source)) pcm=reader.ReadBytes((int)source.Length);
            }
            if(pcm.Length<46 || BitConverter.ToInt16(pcm,20)!=1 || BitConverter.ToInt16(pcm,22)!=1 ||
                BitConverter.ToInt16(pcm,34)!=16 || BitConverter.ToInt32(pcm,36)!=0x61746164)
                throw new InvalidDataException("Expected mono PCM16: "+sound);
            int hz=BitConverter.ToInt32(pcm,24), n=(pcm.Length-44)/2;
            seconds=n/(double)hz;
            levels=new double[(int)Math.Ceiling(seconds*Rate)+1];
            for(int k=0;k<levels.Length-1;k++)
            {
                int lo=k*hz/Rate, hi=Math.Min((k+1)*hz/Rate,n);
                double energy=0;
                for(int j=lo;j<hi;j++)
                {
                    double x=BitConverter.ToInt16(pcm,44+2*j)/32768.0;
                    energy+=x*x;
                }
                levels[k]=Ease.Limit(Math.Sqrt(energy/Math.Max(1,hi-lo))*5.85);
            }
        }

        internal double Mouth(double t)
        {
            if(t<0 || t>=seconds)return 0;
            int i=(int)(t*Rate);
            return Ease.Mix(levels[i],levels[i+1],t*Rate-i);
        }
    }
}

namespace CatCursorWin
{
    internal sealed partial class PawCompanion
    {
        VoiceClip _line;
        int _requestedLine=-1;
        double _lineStart;
        bool _speakingPet;

        void ApplySpeech(ref Posture pose)
        {
            if(!_speakingPet)return;
            if(_doroSpeaking && pose.call>0 && _line==null)pose.mouth=0;
            pose.call=0;
            if(_line==null)return;
            double t=_time-_lineStart;
            pose.words=_line.title;
            pose.call=Ease.Window(t,0,.09,_line.seconds+.03,_line.seconds+.23);
            pose.mouth=_line.Mouth(t);
            // Match the wide-eyed call in the clip. Ease back to the shared smile.
            if(_line.title==PhoebeVoice.Titles[0])
            {
                double surprised=Ease.Window(t,0,.10,.62,.92);
                pose.open=Ease.Mix(pose.open,1.04,surprised);
                pose.happy*=1-surprised;
                pose.look.z-=.09*surprised;
            }
        }

        // The animation and silent captions also work with sound disabled.
        // Ordinary mouse clicks never interrupt an ongoing spoken line.
        bool StepSpeech(CatState settings,string previous,string demo)
        {
            _speakingPet=settings.IsBiped;
            _doroSpeaking=settings.IsDoro3D || settings.IsNuonuo;
            int line=_requestedLine;
            _requestedLine=-1;
            if(settings.IsSongbao)return StepSongbao(line,previous,demo);
            if(_songActive)ClearSongbao();
            if(!_speakingPet) { _line=null; return false; }
            if(_line!=null && _time-_lineStart>=_line.seconds+.23)_line=null;
            if(line<0)
            {
                if(settings.IsNuonuo)
                {
                    line=ChooseNuoVoice(previous,demo);
                    if(line<0)return false;
                }
                else if(Animal.voice)line=0;
                else if(Animal.hit==3)line=1;
                else if(!settings.IsNuonuo && Animal.state=="stretch" && previous!="stretch")line=2;
                else if(settings.IsDoro3D && Animal.state=="spinFall" && previous!="spinFall")line=1;
                else return false;
                if(_line!=null && demo==null && !Animal.voice)return false;
                if(_line!=null && demo==null && _time-_lineStart<_line.seconds)return false;
            }
            _lineStart=_time;
            if(settings.IsNuonuo && Animal.voice)_nuoNext=(line+1)%NuoFiles.Length;
            _line=settings.IsNuonuo ? NuoClip(line) : settings.IsDoro3D ? NextDoroClip(line) : PhoebeVoice.Get(line);
            return true;
        }
    }
}
