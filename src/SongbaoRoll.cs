using System;

namespace CatCursorWin.Paw
{
    // A cardboard crown cannot support a floor roll. Wind up, tuck and rotate
    // about the plush centre of mass in flight. Only the feet take the landing.
    internal static class SongbaoRoll
    {
        internal const double Period=.98;
        internal const double Takeoff=.165, Touchdown=.755;
        static double TurnFraction(double u)
        {
            // Integrate a trapezoidal angular speed. Zero at both ends, no
            // acceleration on release and no branch cut at the upside-down pose.
            const double ramp=.20;
            if(u<ramp)return u*u/(2*ramp*(1-ramp));
            if(u>1-ramp)return 1-(1-u)*(1-u)/(2*ramp*(1-ramp));
            return (u-.5*ramp)/(1-ramp);
        }

        internal static Posture At(double t,int side)
        {
            var p=Posture.Stand();
            double u=Ease.Ramp(t,0,.12);
            double wind=u*Ease.Ramp(t,.182,.114);
            double flight=Ease.Limit((t-Takeoff)/(Touchdown-Takeoff));
            double curl=Ease.Window(t,.133,.335,.59,.773);
            double soft=Ease.Pulse(t,.806,.066);
            double spring=Ease.Pulse(t,.896,.082);
            double turn=TurnFraction(flight);
            double kick=Ease.Pulse(t,.225,.105);
            double land=Ease.Pulse(t,.722,.095);
            double follow=Ease.Pulse(t,.862,.091);
            double ripple=Ease.Pulse(t,.305,.177)-Ease.Pulse(t,.623,.186);

            p.pivot=33;
            p.songSpin=side*Ease.Tau*turn;
            p.songTuck=Ease.Window(t,.155,.382,.605,.827);
            p.songFlex=side*(.76*wind-.92*kick+.60*land-.8*soft+.38*spring);
            p.songRolling=true;
            p.offset.x=side*(2.1*wind-7.6*Ease.Window(t,.185,.56,.629,.91)+1.06*spring);
            p.offset.y=25.4*4*flight*(1-flight)+1.18*spring;

            double squat=5.75*wind+5.9*soft-1.2*spring;
            p.hips.y-=squat+1.5*curl;
            p.chest.y-=squat+2.9*curl;
            p.head.y-=squat+3.35*curl;
            p.look.x=-.10*side*ripple;
            p.look.y=.105*wind+.13*curl+.158*soft-.066*spring;
            p.look.z=side*(-.14*wind+.185*kick-.106*land+.143*soft-.072*follow);
            p.roll=side*(-.107*wind+.076*soft-.034*spring);
            p.pitch=.05*wind+.086*ripple+.06*soft;
            // The leading pair folds first. Extend the landing paw one beat early.
            for(int i=0;i<4;i++)
            {
                bool fore=i<2;
                int sign=(i&1)==0?1:-1;
                double delay=(sign==side?.026:-.026)+(fore?-.013:.013);
                double inAir=Ease.Window(t,.177+delay,.343+delay,.576+delay,.746+delay);
                double pawHeight=(fore?10.9:11.5)*inAir;
                double z=(fore?17:-17)+(fore?-7.1:10.6)*inAir;
                p.Put(i,new V(sign*(10-2.06*inAir+.16*squat),pawHeight,z));
            }
            p.tailRise=.873+.35*wind-.38*kick+.48*soft-.22*follow;
            p.tailSide=side*(.34*wind-.66*kick+.39*land-.38*follow);
            p.hook=side*(.32*wind-.5*Ease.Pulse(t,.345,.18)+.49*soft-.38*spring);
            p.ground=1-curl;
            return p;
        }
    }

    internal sealed partial class Kitten
    {
        bool songWheel;
        int rollSide;
        double rollFacing;
        void StepSongWheel(FrameInput frame,double dt,bool canStart)
        {
            songWheel=frame.songbao;
            if(frame.scroll!=0 && canStart)
            {
                wheelSign=frame.scroll>0?1:-1;
                if(action!="roll")
                {
                    Change("roll",.103);
                    rollSide=wheelSign;
                    rollFacing=frame.stage && !frame.toyReaction?-.75:path.yaw;
                    path.pivoting=false;
                    calling=-1;
                }
                quietWheel=0;
            }
            if(action!="roll")return;
            quietWheel+=dt;
            rollPhase+=dt;
            if(rollPhase<SongbaoRoll.Period)return;
            if(quietWheel<=.15)
            {
                // Remember only the most recent direction, never a backlog of detents.
                rollPhase-=SongbaoRoll.Period;
                rollSide=wheelSign;
                rollFacing=frame.stage && !frame.toyReaction?-.75:path.yaw;
            }
            else { Change("idle",.12);pause=.12; }
        }
    }
}
