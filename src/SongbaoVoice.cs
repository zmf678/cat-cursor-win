using System;
using CatCursorWin.Paw;

namespace CatCursorWin.Paw
{
    internal static class SongbaoVoice
    {
        // Context labels are the cues' story situations, not transcripts.
        internal static readonly string[] Titles={"拉钩钩","超棒贴纸","好嘛","不痛不痛","等等我"};
        static readonly VoiceClip[] Clips=new VoiceClip[15];
        internal static VoiceClip Get(int group,int variation)
        {
            int n=group*3+variation;
            return Clips[n]??(Clips[n]=new VoiceClip("Songbao"+(group+1)+(variation+1),Titles[group]));
        }
    }
}

namespace CatCursorWin
{
    internal sealed partial class PawCompanion
    {
        bool _songActive, _songPanel;
        double _rewardAt=-100, _lastAuto=-100, _stickerSide=1;
        readonly int[] _songNext=new int[5];

        void ClearSongbao()
        {
            if(_songActive){ _line=null; StopSound(); }
            _songActive=false;
            _rewardAt=_lastAuto=-100;
        }

        void PoseSongbao(ref Posture pose)
        {
            if(!_songActive)return;
            if(_songPanel && _turn<0 && (Animal.state=="idle" || Animal.state=="roll"))
            {
                pose.yaw=-.75;
                pose.look.x*=.08;
            }
            double age=_time-_rewardAt;
            pose.stickerSide=_stickerSide;
            pose.sticker=age>=0 && age<2.16?age:0;
            pose.call=0;
            pose.words=null;
            pose.mouth=0;
            if(_line!=null)
            {
                // The recordings are short vocalizations. Animate the nod
                // without implying that the entire line of dialogue was recorded.
                double t=_time-_lineStart;
                pose.mouth=_line.Mouth(t);
                pose.look.z+=.086*Math.Sin(t*7.1)*Ease.Window(t,0,.13,_line.seconds-.2,_line.seconds);
            }
            if(pose.sticker>0)
            {
                double leap=Ease.Pulse(age,.35,.245);
                pose.offset.y+=leap*6.8;
                pose.look.z+=.13*Ease.Window(age,0,.17,.76,1.14);
                pose.tailSide+=.52*Math.Sin(12*age)*Ease.Window(age,.04,.24,.88,1.42);
            }
        }

        bool StepSongbao(int group,string before,string demo)
        {
            if(!_songActive) { _line=null; _songActive=true; }
            if(_line!=null && _time-_lineStart>=_line.seconds+.12)_line=null;
            bool explicitCue=group>=0 || demo!=null;
            if(group<0)
            {
                if(demo=="pawBoth" || Animal.hit==3)group=1;
                else if(demo=="meow" || Animal.voice)group=4;
                else if(demo=="stretch" || Animal.state=="stretch" && before!="stretch")group=4;
                else if(demo=="pet" || Animal.state=="pet" && before!="pet")group=0;
                else if(demo=="spinFall" || Animal.state=="spinFall" && before!="spinFall")group=2;
                else if(demo=="pawRight" || Animal.hit==2)group=3;
                else if(demo=="pawLeft")group=0;
                else return false;
            }
            // Always show the reward, including during mute or an existing reply.
            // A demo's initial press and its later impact are one event.
            if(group==1 && (explicitCue || _time-_rewardAt>.45))
            {
                _stickerSide=Math.Sin(Animal.pose.yaw)>.08?-1:1;
                _rewardAt=_time;
            }
            if(!explicitCue && (_line!=null || _time-_lastAuto<(group==1?2.2:4.5)))return false;
            if(explicitCue && group!=1)_rewardAt=-100;
            _line=SongbaoVoice.Get(group,_songNext[group]);
            _songNext[group]=(_songNext[group]+1)%3;
            _lastAuto=_lineStart=_time;
            return true;
        }
    }
}
