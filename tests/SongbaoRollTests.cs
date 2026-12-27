using System;
using System.Drawing;
using System.IO;
using CatCursorWin.Paw;

namespace CatCursorWin.Paw
{
    internal sealed partial class Cat
    {
        // Read the posed mesh BEFORE the floor clamp. The solver shouldn't have
        // to lift a rolling helmet or tail back out of the floor.
        internal double[] SongbaoBounds(Posture value,double clock)
        {
            p=value;coat=Songbao;beat=clock;
            SolveSongbao();
            double top=1000,tip=-1000,tailLow=-1000,side=0,feet=-1000;
            for(int i=0;i<SongbaoMesh.Rest.Length;i++)
            {
                int group=SongbaoMesh.Group[i];
                if(group==10)continue;
                V q=PosePoint(SongbaoMesh.Rest[i],group);
                top=Math.Min(q.y,top);side=Math.Max(Math.Abs(q.x),side);
                if(group==1)tip=Math.Max(q.y,tip);
                if(group==7)tailLow=Math.Max(q.y,tailLow);
                if(group>=3 && group<=6)feet=Math.Max(q.y,feet);
            }
            return new[]{-top,-tip,-tailLow,side,feet};
        }
    }
}

namespace CatCursorWin
{
    internal static partial class CompanionTests
    {
        static void VerifySongbaoRoll()
        {
            double minBox=999,minTail=999,height=0,width=0,land=0;
            using(var model=new Cat(2))
            {
                for(int view=0;view<12;view++)
                for(int side=-1;side<=1;side+=2)
                for(int n=0;n<=59;n++)
                {
                    double t=n/60.0;
                    var pose=SongbaoRoll.At(t,side);
                    pose.yaw=Ease.Tau*view/12;
                    var b=model.SongbaoBounds(pose,t);
                    height=Math.Max(height,b[0]);
                    minBox=Math.Min(minBox,b[1]);
                    minTail=Math.Min(minTail,b[2]);
                    width=Math.Max(width,b[3]);
                    if(t>.77)land=Math.Max(land,Math.Abs(Math.Min(b[4],2.55)));
                }
            }
            Console.WriteLine("Songbao before ground clamp: min box {0:F2}, min tail {1:F2}, peak {2:F2}, half-width {3:F2}, ground {4:F2}",minBox,minTail,height,width,land);
            Check(minBox>1.5 && minTail>1 && height<100 && width<68 && land<3,"Songbao roll ground or framing");
            foreach(int hz in new[]{30,60,120})
            foreach(int side in new[]{-1,1})
            using(var host=new PawCompanion(112))
            using(var surface=new LayeredSurface(224,224))
            {
                var s=new CatState {Coat=CatCoat.Songbao3D,SoundEnabled=false};
                var mouse=new MouseSnapshot{CursorX=800,CursorY=450};
                var area=new Rectangle(0,0,1600,900);
                double now=0,dt=1.0/hz,angle=0;
                Action tick=delegate {host.Step(s,mouse,area,1,now+=dt,dt,false,false);};
                for(int i=0;i<hz;i++)tick();
                mouse.ScrollDelta=120*side;
                tick();
                mouse.ScrollDelta=0;
                int frames=0;
                while(host.ActionName=="roll" && frames<hz*2)
                {
                    var p=host.RenderPose;
                    double spin=side*p.songSpin;
                    Check(spin>=angle-.00001 && spin-angle<14.0/hz,"Songbao roll reversed or snapped");
                    if(frames%(hz/10)==0){host.RenderDesktop(surface,s);Pixels(surface);}
                    angle=spin;frames++;
                    tick();
                }
                Check(Math.Abs(angle-Ease.Tau)<.0001 && Math.Abs(frames*dt-SongbaoRoll.Period)<dt+.001,"Single wheel must complete one turn");
                for(int i=0;i<hz/4;i++)tick();
                Check(!host.RenderPose.songRolling && host.RenderPose.songTuck==0,"Roll must end");
                double previous=0;
                int positive=0,negative=0;
                for(int n=0;n<3*hz;n++)
                {
                    mouse.ScrollDelta=n<hz && n%(hz/10)==0?(n<hz/2?480:-480):0;
                    tick();
                    var p=host.RenderPose;
                    double spin=p.songSpin;
                    if(spin>0 && previous<=0)positive++;
                    if(spin<0 && previous>=0)negative++;
                    if(n>hz/5 && n<hz*.85)Check(spin>0,"Wheel changed direction in midair");
                    Check(Math.Abs(Ease.Delta(spin-previous))<14.0/hz,"Direction change jump");
                    previous=spin;
                }
                Check(positive==1 && negative==1 && host.ActionName!="roll","Unbounded wheel queue");
                host.Preview(CatAction.Scroll);
                for(int n=0;n<hz/2;n++)tick();
                Check(Math.Abs(host.RenderPose.songSpin)>Math.PI*.8,"Preview did not turn");
                host.Preview(CatAction.SongSticker);
                for(int n=0;n<hz/3;n++)tick();
                Check(!host.RenderPose.songRolling && host.RenderPose.sticker>.1,"Interrupted by sticker");
                host.Reset();s.Coat=CatCoat.PawBlack;
                host.Preview(CatAction.Scroll);
                for(int n=0;n<hz/4;n++)tick();
                Check(!host.RenderPose.songRolling && host.RenderPose.pitch>1,"Original roll affected");
            }
            Console.WriteLine("PASS - Songbao roll: both directions, 12 views, 30/60/120 Hz, reversal, release, interruption and cat isolation");
        }
    }
}
