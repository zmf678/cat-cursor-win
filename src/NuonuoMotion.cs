using System;
using CatCursorWin.Paw;

namespace CatCursorWin
{
    internal sealed partial class PawCompanion
    {
        internal static readonly string[] NuoLabels={"糯糯","左右摇摆","委屈回头"};
        internal static readonly string[] NuoTakeNames={
            "原声","轻快","温柔","困倦","兴奋","拖长","疑问","惊喜","好奇","轻声" };
        internal static readonly string[] NuoFiles={
            "Call","Bright","Gentle","Sleepy","Excited","Long","Ask","Surprise","Curious","Quiet" };
        static readonly string[] NuoWords={"糯糯","糯糯！","糯糯","糯糯～","糯糯！","糯糯——","糯糯？","糯糯！","糯糯？","糯糯"};
        static readonly VoiceClip[] NuoClips=new VoiceClip[NuoFiles.Length];
        int _nuoNext, _nuoHit, _nuoQuestion;
        double _lastNuoPet=-30;
        internal static VoiceClip NuoClip(int i)
        {
            return NuoClips[i]??(NuoClips[i]=new VoiceClip("Nuonuo"+NuoFiles[i],NuoWords[i]));
        }

        int ChooseNuoVoice(string previous,string demo)
        {
            if(Animal.voice) return _nuoNext;
            if(Animal.hit==3) return (_nuoHit++%2==0)?4:7;
            if(Animal.state=="earScratch" && previous!="earScratch" && demo!=null)
                return (_nuoQuestion++%2==0)?6:8;
            if(Animal.state=="pet" && previous!="pet" && (demo!=null || _time-_lastNuoPet>12))
            {
                _lastNuoPet=_time;
                return 2;
            }
            return -1;
        }
        CatAction _nuoDemo;
        double _nuoAge;
        bool _nuoActive, _nuoFront;

        void AdvanceNuo(CatState settings,FrameInput frame)
        {
            _nuoActive=settings.IsNuonuo;
            _nuoFront=frame.stage && !frame.toyReaction;
            if(!_nuoActive || (frame.demo==null && (frame.press!=0||frame.grab||frame.scroll!=0||frame.volume!=0)))
                _nuoDemo=CatAction.Idle;
            if(_nuoDemo==CatAction.Idle)return;
            double prev=_nuoAge;
            _nuoAge+=frame.dt;
            bool turn=_nuoDemo==CatAction.NuoTurn;
            if(turn && prev<4.48 && _nuoAge>=4.48)_requestedLine=5;
            if(!turn && prev<.6 && _nuoAge>=.6)_requestedLine=1;
            if(_nuoAge>=(turn?6.15:3.6))_nuoDemo=CatAction.Idle;
        }

        // Only change the rendered skeleton. The desktop position, hit targets
        // and the shared animation clock continue to belong to the cursor engine.
        void ApplyNuo(ref Posture v)
        {
            if(!_nuoActive)return;
            if(_nuoFront && (Animal.state=="idle" || Animal.state=="sit" || Animal.state=="meow" || _nuoDemo!=CatAction.Idle))
            {
                v.yaw=0;
                v.look=new V();
                v.gazeX=v.gazeY=0;
                if(Animal.state=="idle" && _nuoDemo==CatAction.Idle)
                {
                    v.biped=DoroPose.Rest();
                    v.scale=1;
                }
            }
            if(_line!=null)
            {
                double elapsed=_time-_lineStart;
                double expression=Ease.Window(elapsed,0,.10,_line.seconds,_line.seconds+.20);
                v.happy=0;
                v.open=1;
                if(_line==NuoClips[6] || _line==NuoClips[8])
                    v.look.z-=.22*expression;
                if(_line==NuoClips[3] || _line==NuoClips[9])
                    v.open-=.78*expression;
                if(_line==NuoClips[2] || _line==NuoClips[1])
                {
                    v.blush=expression;
                    v.look.y+=.093*expression;
                    if(_line==NuoClips[2] && _nuoDemo==CatAction.Idle)
                    {
                        // A small shy bow with the hands gathered at the ribbon.
                        v.open=Ease.Mix(v.open,.04,expression);
                        v.biped.l=V.Mix(v.biped.l,new V(6,30,16),expression);
                        v.biped.r=V.Mix(v.biped.r,new V(-6,30,16),expression);
                        v.biped.lean+=.08*expression;
                    }
                }
                if(_line==NuoClips[4] || _line==NuoClips[7])
                    v.biped.bob+=1.28*expression;
            }
            if(_nuoDemo==CatAction.Idle)return;
            double t=_nuoAge;
            bool turn=_nuoDemo==CatAction.NuoTurn;
            double blend=turn?Ease.Window(t,0,.52,5.54,6.15):Ease.Window(t,0,.25,3.23,3.6);
            double dance=turn?Ease.Window(t,.47,.68,1.92,2.37):1;
            double swing=Ease.Osc((t-.24)*1.23)*dance;
            double pivot=turn?Ease.Ramp(t,2.32,3.31):1;
            double hurt=turn?Ease.Window(t,3.71,4.40,5.13,5.67):0;
            double lift=turn?Ease.Window(t,4.41,4.85,5.14,5.5):0;
            v.tears=hurt;
            v.sway=swing*blend;
            v.yaw=Ease.Mix(v.yaw,-Math.PI*(1-pivot),blend);
            v.look=V.Mix(v.look,new V(.085*swing-.13*Math.Sin(pivot*Math.PI),
                .033*dance+.043*hurt,.025*Math.Sin(t*2.6)-.095*swing),blend);
            v.gazeX=Ease.Mix(v.gazeX,.43*Math.Sin(t*3)*dance,blend);
            v.gazeY*=1-blend;
            v.open=Ease.Mix(v.open,1-Ease.Pulse(t,turn?3.48:1.74,.095),blend);
            v.happy*=1-blend;
            v.blush=Ease.Mix(v.blush,.25+.50*hurt,blend);
            var q=DoroPose.Rest();
            q.roll=-swing*.085;
            q.pelvis.x=2.1*swing;
            q.shoulders.x=2.8*swing;
            q.bob=.67*dance*Ease.Osc(t*2.46)+2.1*lift;
            q.lean=.14*lift;
            q.leftFoot.y+=3.3*Ease.Pulse(pivot,.32,.29);
            q.rightFoot.y+=3.3*Ease.Pulse(pivot,.69,.29);
            q.l+=new V(5*dance,5*dance+5*swing,2);
            q.r+=new V(-5*dance,5*dance-5*swing,2);
            q.l=V.Mix(q.l,new V(14,36,27),lift);
            q.r=V.Mix(q.r,new V(-14,36,27),lift);
            v.biped=DoroPose.Mix(v.biped,q,blend);
        }
    }
}
