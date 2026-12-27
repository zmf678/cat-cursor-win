using System;

namespace CatCursorWin.Paw
{
    // Biped retargeting lives after the shared gait, input and action solver.
    // No second animation clock. Strike timing and stride are sampled from Kitten.
    internal struct DoroPose
    {
        public V pelvis, shoulders, l, r, leftFoot, rightFoot;
        public double crouch, roll, lean, bob, carry, nod;
        public double tuck, nap, washL, washR, reach, scratch, brush;
        public double batL, batR;
        public bool active;

        public static DoroPose Rest()
        {
            return new DoroPose {
                active=true, pelvis=new V(0,17.4,0), shoulders=new V(0,35.2,0),
                l=new V(20.8,27.4,1),r=new V(-20.8,27.4,1),
                leftFoot=new V(11.8,3.8,0),rightFoot=new V(-11.8,3.8,0)
            };
        }

        public static DoroPose Mix(DoroPose a,DoroPose b,double t)
        {
            if (!a.active || t>=1) return b;
            a.pelvis=V.Mix(a.pelvis,b.pelvis,t);
            a.shoulders=V.Mix(a.shoulders,b.shoulders,t);
            a.tuck=Ease.Mix(a.tuck,b.tuck,t); a.nap=Ease.Mix(a.nap,b.nap,t);
            a.l=V.Mix(a.l,b.l,t); a.r=V.Mix(a.r,b.r,t);
            a.leftFoot=V.Mix(a.leftFoot,b.leftFoot,t);
            a.rightFoot=V.Mix(a.rightFoot,b.rightFoot,t);
            a.crouch=Ease.Mix(a.crouch,b.crouch,t);
            a.lean=Ease.Mix(a.lean,b.lean,t);
            a.roll=Ease.Mix(a.roll,b.roll,t);
            a.bob=Ease.Mix(a.bob,b.bob,t);
            a.carry=Ease.Mix(a.carry,b.carry,t);
            a.nod=Ease.Mix(a.nod,b.nod,t);
            a.washL=Ease.Mix(a.washL,b.washL,t); a.washR=Ease.Mix(a.washR,b.washR,t);
            a.reach=Ease.Mix(a.reach,b.reach,t); a.scratch=Ease.Mix(a.scratch,b.scratch,t);
            a.brush=Ease.Mix(a.brush,b.brush,t);
            a.batL=Ease.Mix(a.batL,b.batL,t); a.batR=Ease.Mix(a.batR,b.batR,t);
            return a;
        }
    }

    internal sealed partial class Kitten
    {
        DoroPose lastStance, startStance;
        string previousStance;

        static V StepFoot(double phase,double run,int side)
        {
            double u=Ease.Fraction(phase-(side==1?.5:0));
            double duty=Ease.Mix(.61,.37,run);
            double swing=Ease.Limit((u-duty)/(1-duty));
            double travel=Ease.Mix(28,52,run)*(duty*.5-u+Ease.Smooth(swing));
            double lift=Math.Sin(Math.PI*swing)*(6+5*run)*(1.35-.65*swing);
            return new V(side*(10.6-run*1.3),3.8+lift,travel);
        }

        DoroPose Retarget(Posture p)
        {
            DoroPose q=DoroPose.Rest();
            bool walking=action=="walk" || action=="run";
            double run=manual=="run"?1:manual=="walk"?0:gaitMix;
            double sit=action=="sit" || action=="loading" || action=="wash" || action=="earScratch" ||
                       action=="peekBug" || (action=="pet"&&petWasSitting)?1:0;
            double nap=action=="sleep"?1:action=="lieDown"?Ease.Ramp(age,.18,1.6):
                action=="wake"?1-Ease.Ramp(age,0,fastWake?.3:1.15):0;
            if(action=="lieDown"||action=="wake")sit=1-nap;
            if (walking)
            {
                q.leftFoot=StepFoot(stride,run,1);
                q.rightFoot=StepFoot(stride,run,-1);
                double swing=Ease.Osc(stride+.06);
                q.bob=(.85+run*2.4)*(.5-.5*Math.Cos(2*Ease.Tau*stride));
                q.lean=.06+.21*run;
                q.l+=new V(.7,1.2+4*run, (6.5+run*6)*swing);
                q.r+=new V(-.7,1.2+4*run,-(6.5+run*6)*swing);
            }
            if (sit>0)
            {
                q.pelvis=V.Mix(q.pelvis,new V(0,12,-3),sit);
                q.shoulders=V.Mix(q.shoulders,new V(0,27.5,1),sit);
                q.leftFoot=V.Mix(q.leftFoot,new V(12.1,5.2,13),sit);
                q.rightFoot=V.Mix(q.rightFoot,new V(-12.1,5.2,13),sit);
                q.l=V.Mix(q.l,new V(12.5,14.6,14),sit);
                q.r=V.Mix(q.r,new V(-12.5,14.6,14),sit);
            }
            if(nap>0)
            {
                q.pelvis=V.Mix(q.pelvis,new V(0,12,-15),nap);
                q.shoulders=V.Mix(q.shoulders,new V(0,14,0),nap);
                q.tuck=q.nap=nap;
                q.leftFoot=V.Mix(q.leftFoot,new V(10,5,-18),nap);
                q.rightFoot=V.Mix(q.rightFoot,new V(-10,5,-18),nap);
                q.l=V.Mix(q.l,new V(14,4,23),nap);
                q.r=V.Mix(q.r,new V(-14,4,23),nap);
                q.roll=-.18*nap;
                q.crouch=nap;
            }
            if(action=="roll")
            {
                q.pelvis=new V(0,14,-7);q.shoulders=new V(0,21,0);q.tuck=1;
                q.l=new V(15,11,12);q.r=new V(-15,11,12);
                q.leftFoot=new V(10,10,2);q.rightFoot=new V(-10,10,2);q.crouch=1;
            }
            if(action=="spinFall")
            {
                double fall=Ease.Window(age/3.6,.49,.60,.82,.95);
                q.pelvis=V.Mix(q.pelvis,new V(0,19,-11),fall);
                q.shoulders=V.Mix(q.shoulders,new V(0,31,1),fall);
                q.tuck=.42*fall;
                q.l=V.Mix(q.l,new V(24,27,15),fall);
                q.r=V.Mix(q.r,new V(-24,26,15),fall);
                q.leftFoot+=new V(2,4+2*Ease.Osc(age*4),0)*fall;
                q.rightFoot+=new V(-2,4-2*Ease.Osc(age*4),0)*fall;
                q.crouch=fall;
            }
            if (action=="pounce")
            {
                double lift=Ease.Ramp(p.offset.y,0,23);
                double gather=Ease.Limit((52-p.head.y)/18)*(1-lift);
                q.lean=.25*gather+.32*lift;
                q.pelvis.y-=6*gather;
                q.shoulders.y-=10*gather;
                q.nod+=.055*gather;
                q.l=V.Mix(q.l,new V(17,24,29),lift);
                q.r=V.Mix(q.r,new V(-17,24,29),lift);
                q.leftFoot+=new V(-1,5,-10)*lift;
                q.rightFoot+=new V(0,8,-13)*lift;
            }
            if(action=="wake")
            {
                double stretch=Ease.Window(age/2.8,.31,.47,.63,.86);
                q.l=V.Mix(q.l,new V(27,58,14),stretch);
                q.r=V.Mix(q.r,new V(-27,58,14),stretch);
                q.bob+=3*stretch;
                q.reach=stretch;
                q.nod=-.18*stretch;
            }
            if(action=="purr360")
            {
                q.l+=new V(4,7,9)*p.hearts;
                q.r+=new V(-4,7,9)*p.hearts;
                q.leftFoot.y+=p.bl.y*.74;
                q.rightFoot.y+=p.br.y*.74;
                q.bob+=p.hips.y-28;
            }
            if(action=="pet")
            {
                q.shoulders.x+=p.head.x*.34;
                q.roll-=p.look.z*.16;
                q.l+=new V(1,2,3)*p.hearts;
                q.r+=new V(-1,2,3)*p.hearts;
            }
            if(action=="wash"||action=="peekBug")
            {
                double l=Ease.Ramp(p.fl.y,0,34), r=Ease.Ramp(p.fr.y,0,34);
                // Let the ribcage rise with the hands. The skull never receives
                // the cat's independent vertical or lateral head translation.
                if(action=="wash")
                {
                    q.washL=l; q.washR=r;
                    q.shoulders+=new V(.31*p.head.x,-1.4*Math.Max(l,r),.6*l);
                }
                else
                {
                    q.batL=l; q.batR=r;
                    double rise=3.4*Math.Max(l,r);
                    q.shoulders+=new V(.46*p.head.x,rise,0);
                    q.pelvis.y+=.42*rise;
                }
            }
            if(action=="earScratch")
            {
                double f=Ease.Ramp(p.bl.y,4,25);
                // The cat reaches with a hind leg. On a seated biped keep both
                // feet on the mat and transfer its five taps to the wrist.
                q.shoulders+=new V(1.25,-.85,.4)*f;
                q.scratch=f;
                q.brush=Ease.Ramp(p.bl.y,25.5,34);
                q.nod-=.12*f;
            }
            if(action=="knead"||action=="startle")
            {
                bool knead=action=="knead";
                q.lean=knead?.28:-.1;
                double baseHeight=knead?10:23;
                q.l=new V(11,baseHeight+p.fl.y*.66,24);
                q.r=new V(-11,baseHeight+p.fr.y*.66,24);
                q.bob+=(p.head.y-52)*.28;
                if(knead) q.shoulders.x+=p.chest.x*.50;
            }
            if(action=="idle"||action=="sit"||walking||action=="pet")
            {
                q.shoulders.y+=.5*Math.Sin(step*3.14);
                q.shoulders.x+=p.hips.x*.23;
            }
            if(previousStance!=action)
            {
                startStance=lastStance; previousStance=action;
            }
            q=DoroPose.Mix(startStance,q,Ease.Smooth(age/Math.Max(.05,Math.Min(.25,blend))));
            lastStance=q;

            // Swat and hold are overlays. They use the shared paw, contact and
            // carry channels, so impacts and effects stay in step with the cat.
            if (paw!=0)
            {
                double t=swatTime;
                double high=Ease.Window(t,.01,.22,.28,.42);
                double hitWeight=Ease.Window(t,.24,.4,.55,.89);
                double lift=Ease.Window(t,0,.2,.56,.95);
                q.lean+=.56*hitWeight;
                q.pelvis.y-=3*hitWeight;
                q.shoulders.y+=1.5*high-8*hitWeight;
                q.nod+=.04*hitWeight;
                for(int i=0;i<2;i++)
                {
                    if(paw!=3 && i+1!=paw)continue;
                    int sign=i==0?1:-1;
                    V rest=i==0?q.l:q.r;
                    V raised=new V(sign*27,34+17*high,12+9*high);
                    V contact=new V(p.Foot(i).x,4.7,p.Foot(i).z);
                    V hand=V.Mix(V.Mix(rest,raised,lift),contact,hitWeight);
                    if(i==0)q.l=hand; else q.r=hand;
                }
            }
            q.carry=Ease.Limit(p.stretch/.9);
            if(q.carry>0)
            {
                double c=q.carry;
                q.lean+=.32*c;
                q.pelvis.y-=4*c;q.shoulders.y-=7*c;
                q.l=V.Mix(q.l,new V(8,p.fl.y+3,28),c);
                q.r=V.Mix(q.r,new V(-8,p.fr.y+3,28),c);
            }
            q.nod-=.095*p.call;
            q.pelvis.y+=.90*p.call;
            q.shoulders.y+=2.20*p.call;
            return q;
        }
    }
}
