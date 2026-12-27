using System;
using CatCursorWin.Paw;

namespace CatCursorWin.Paw
{
    // Short, isolated calls from BV1w3QEBJE1J. The two greetings and two
    // orange takes alternate only on a new request, never on every frame.
    internal static class DoroVoice
    {
        internal static readonly string[] Titles = { "Doro!", "Doro～!", "Orange!" };
        internal static readonly string[] Sounds = { "DoroHello", "DoroCheer", "DoroOrange", "DoroReply", "DoroSoft" };
        static readonly VoiceClip[] clips = new VoiceClip[Sounds.Length];

        internal static VoiceClip Get(int line,bool alternate)
        {
            int i=alternate && line==0 ? 3 : alternate && line==2 ? 4 : line;
            return clips[i] ?? (clips[i]=new VoiceClip(Sounds[i],Titles[line]));
        }
    }
}

namespace CatCursorWin
{
    internal sealed partial class PawCompanion
    {
        bool _reply, _soft, _doroSpeaking;

        VoiceClip NextDoroClip(int line)
        {
            VoiceClip clip=DoroVoice.Get(line,line==0?_reply:_soft);
            if(line==0)_reply=!_reply;
            if(line==2)_soft=!_soft;
            return clip;
        }

        void EnsureEffects()
        {
            if (_effects != null) return;
            _effects = new Effects(false);
            _effects.SetVolume(35);
        }

        // Classic Doro uses the same clips as the biped without running its
        // chase simulation. Voice requests are one-shot events, not action polling.
        internal void StepClassicDoro(CatState state,double time,bool visible)
        {
            int cue=state.DoroCue;
            bool preview=state.DoroPreview;
            state.DoroCue=-1;
            state.DoroPreview=false;
            if(_line!=null && time>=_lineStart+_line.seconds+.23)_line=null;

            bool audible=visible && state.SoundEnabled;
            if(!audible)StopSound();
            if(cue>=0 && (preview || _line==null || time>=_lineStart+_line.seconds))
            {
                _line=NextDoroClip(cue);
                _lineStart=time;
                if(audible)
                {
                    EnsureEffects();
                    _effects.Speak(_line);
                }
            }
            double t=time-_lineStart;
            state.DoroWords=_line==null ? null : _line.title;
            state.DoroMouth=_line==null ? 0 : (float)_line.Mouth(t);
            state.MeowBubbleTimer=_line==null ? 0 : (float)Math.Max(0,_line.seconds+.23-t);
        }
    }
}
