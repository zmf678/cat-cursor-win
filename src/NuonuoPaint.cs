using System;
using N=CatCursorWin.Paw.NuonuoMesh;

namespace CatCursorWin.Paw
{
    internal sealed partial class Cat
    {
        // Use one fine line on the outside and coloured shading at overlaps.
        // Never put two dark outlines along a shared edge of the hair or clothing.
        int NuoContour(int id,int other)
        {
            int b=parts[other];
            if(b==id)return 0;
            if(b==0)return 3;
            if(id>=N.Crown && id<=N.CurlB && b>=N.Crown && b<=N.CurlB)return 0;
            if(id==N.Skin || b==N.Skin || id==N.Bow || id==N.Collar)return 2;
            return 1;
        }

        int NuonuoPigment(int i,double x,double y,double z,int id,double unused)
        {
            int index=id==N.Control?-1:nuoUV[i];
            double light=nuoLight[i];
            int color=NuoMaterial(new V(x,y,z),id,light,index);
            double alpha=index>=0?1:index<-1?Ease.Ramp(id<=N.CurlB?face.nose.z:torso.nose.z,.86,.99):0;
            int d=Math.Max(1,(int)Math.Round(.27*samples));
            int edge=Math.Max(Math.Max(NuoContour(id,i-d),NuoContour(id,i+d)),
                Math.Max(NuoContour(id,i-d*w),NuoContour(id,i+d*w)));
            if(edge==0)return color;
            int ink=id>=N.Crown && id<=N.CurlB?0x53686e:id==N.Skin?0x684045:0x6b303b;
            if(edge==3)return Blend(color,ink,.88);
            double weight=(edge==2?.62:.34)*(1-.94*alpha);
            return Blend(color,ink,weight);
        }

        // The iris, eyelid and fringe share one reference coordinate
        // system. Shift just the near eye around the cheek in profile.
        int NuoMaterial(V point,int id,double light,int index)
        {
            int color=NuoColor(point,id,light);
            double facing=id<=N.CurlB?face.nose.z:torso.nose.z;
            double alpha=index>=0?1:index<-1?Ease.Ramp(facing,.86,.99):0;
            if(id>=N.Wave && id<=N.CurlB)alpha*=Ease.Ramp(facing,.969,.998);
            if(id==N.Skin || id==N.Fringe || id==N.Side || id==N.Crown)
            {
                V q=face.Inverse(point-head)/NuonuoArt.Unit;
                double u=q.x+161, v=110-q.y, turn=face.side.z;
                double side=turn>0?1:-1;
                bool nearEye=side*q.x>10;
                if(id==N.Skin && nearEye && q.z>36 && v>=113 && v<166)
                {
                    double angle=Ease.Ramp(Math.Abs(turn),.56,.955);
                    double tx=Ease.Mix(u,(side>0?188:100)+side*(75-q.z)*1.43,angle);
                    double centre=side>0?188:100;
                    if(Math.Abs(tx-centre)<24)
                    {
                        index=(int)(v+.5)*NuonuoArt.Width+(int)(tx+.5);
                        alpha=Ease.Ramp(facing,-.37,-.06);
                    }
                }
                if(id==N.Skin && q.z>68 && v>166 && v<187)
                {
                    double tx=Ease.Mix(u,149+side*(86-q.z)*2.1,Ease.Ramp(Math.Abs(turn),.70,.98));
                    if(tx>128 && tx<166)
                    {
                        index=(int)(v+.5)*NuonuoArt.Width+(int)(tx+.5);
                        alpha=Ease.Ramp(facing,-.21,.05);
                    }
                }
                if(id!=N.Skin)
                {
                    // Never carry the captured eyelid over the rim of a
                    // turning bang. Continue the fine strands in local space.
                    double fade=Ease.Ramp(facing,.76,.969);
                    if(v>=23 && v<=150 && u>61 && u<240 && q.z>41 &&
                        NuonuoArt.InsideContour((int)(u+.5),(int)(v+.5)) &&
                        (id==N.Fringe || id==N.Crown && v<110 || v>91 && v<132))
                    {
                        index=(int)(v+.5)*NuonuoArt.Width+(int)(u+.5);
                        alpha=Math.Max(alpha,Ease.Ramp(q.z,41,57));
                    }
                    alpha*=fade;
                    if(fade<1 && (id==N.Fringe || id==N.Crown) && q.z>35 && facing>-.22)
                    {
                        double line=0;
                        double sign=u<146?-1:1;
                        double a=u-(sign<0?100:188);
                        if(v>77 && v<116 && Math.Abs(a)<26)
                            line=Ease.Pulse(v,93+sign*.2*a-p.tears*.41*sign*a,1.52);
                        if(v<140 && v>41)
                        {
                            line=Math.Max(line, Ease.Pulse(u,121+.0022*(v-105)*(v-105),1.46));
                            line=Math.Max(line, Ease.Pulse(u,167.5-.00029*(v-71)*(v-71),1.44));
                        }
                        if(id==N.Fringe || id==N.Crown)
                        {
                            double x0=(u-151)/89;
                            double arc=30+96*(1-Math.Sqrt(Math.Max(0,1-x0*x0)));
                            if(Math.Abs(x0)<.98)line=Math.Max(line,Ease.Pulse(v,arc+2,2.25));
                        }
                        color=Blend(color,0x394952,.86*line*Ease.Ramp(q.z,35,52));
                    }
                }
                if(id==N.Skin)
                {
                    if(!nearEye)alpha*=Ease.Ramp(facing,.14,.48);
                    if(v<124)alpha*=Ease.Ramp(facing,.53,.958);
                    if(v>165 && Math.Abs(u-149)>18)alpha*=Ease.Ramp(facing,.57,.935);
                }
            }
            if(id==N.Wrap||id==N.Red||id==N.Hand)alpha*=nuoSleeveArt;
            if(alpha<=0 || index==-1)return color;
            int pixel=NuonuoArt.Pigment(index>=0?index:-2-index,p);
            return Blend(color,pixel,alpha);
        }

        int NuoColor(V point,int id,double shade)
        {
            int ink=RGB(0x693044);
            if(id<=N.CurlB)
            {
                if(id==N.Skin)return RGB(0xfcf2ed);
                V q=face.Inverse(point-head)/NuonuoArt.Unit;
                double y=110-q.y, z=q.z, ax=Math.Abs(q.x);
                int sea=Blend(0x94b0b2,0xc2d6d5,.42+.50*shade);
                if(id>=N.Wave || id==N.Flick && y>210)
                {
                    double cast=Ease.Ramp(z,-99,-46)*(1-Ease.Ramp(ax,84,123)*.90);
                    sea=Blend(sea,0x748c89,.86*cast);
                }
                if(z<-70)
                {
                    double wave=Math.Sin((y-204)*.045);
                    double groove=Ease.Pulse(q.x,7*wave-3,8)+Ease.Pulse(ax,67+8*wave,9);
                    double merge=Ease.Ramp(-z,70,100);
                    int back=Blend(0x9bb6b6,0xc2d6d4,.59+.22*shade-.17*Ease.Ramp(y,170,315));
                    sea=Blend(sea,back,merge);
                    sea=Blend(sea,0x738e93,.25*groove*Ease.Window(y,144,187,270,316));
                }
                if(z<-86 && y>153 && y<316)
                {
                    double middle=4+10*Math.Sin((y-215)*.061);
                    double flank=72+8*Math.Sin((y-187)*.059);
                    double strand=Ease.Pulse(q.x,middle,1.75)+Ease.Pulse(ax,flank,1.80);
                    sea=Blend(sea,0x627d7e,.44*strand*Ease.Window(y,154,201,270,316));
                }
                return sea;
            }
            int red=Blend(0xba2532,0xe64948,.45+.42*shade);
            int cream=Blend(0xd6b9b6,0xfff8ee,.81+shade*.36);
            if(id==N.Shoe)return Blend(0x2e2028,0x503c40,.14+.55*shade);
            if(id==N.Tight)return Blend(0xe2c4c3,0xfff8f3,.30+.57*shade);
            if(id==N.Hand)return Blend(0xf2c2bb,0xfff1e8,.67+.39*shade);
            if(id==N.Control)return RemoteColor(point);
            if(id==N.Red||id==N.Wrap)
            {
                int arm=id==N.Wrap?0:1;
                V d=point-mounts[arm];
                double h=d.Dot(nuoAxis[arm]);
                double s=d.Dot(pawAxes[arm].side)/(N.Unit*34);
                double a=Math.Abs(h-.34+.128*s);
                double b=Math.Abs(h-.55-.15*s);
                if(h>.78)return Blend(red,0x762531,.34);
                if(id==N.Red)return Blend(cream,red,Ease.Ramp(h,.135,.163));
                double stripe=Math.Min(a,b);
                return Blend(cream,red,Ease.Ramp(stripe,.094,.062));
            }
            if(id==N.Knot)return RGB(0x7b222d);
            if(id==N.Collar)return Blend(red,ink,.23);
            if(id==N.Bow)return Blend(0x9c2330,0xf34e4b,.16+.72*shade);
            V axis=hips-chest;
            double t=(point-chest).Dot(axis)/Math.Max(.01,axis.Squared);
            double x=(point-chest).Dot(torso.side)/N.Unit;
            double front=(point-chest).Dot(torso.nose)/N.Unit;
            double py=596-(35.2-17.8*t)/N.Unit;
            if(id==N.Skirt)
            {
                double edge=Math.Abs(x+18)-Math.Max(1,(py-414)*.201);
                if(front>0 && edge<0)return Blend(0x261923,0x493440,.45+shade);
                if(front>0 && edge<1.6)return Blend(red,ink,.48);
                return Blend(red,0x79132c,.17*Ease.Ramp(py,498,548));
            }
            if(front>0 && py>351 && py<430)
            {
                if(Math.Abs(Math.Abs(x+13)-51-.42*(py-353))<1.45)return Blend(cream,ink,.49);
            }
            return cream;
        }

        int RemoteColor(V point)
        {
            V q=nuoRemote.Inverse(point-yarnPos)/(N.Unit*yarnRadius);
            if(q.z<0)return RGB(0x333644);
            if((q.x+9)*(q.x+9)+(q.y-61)*(q.y-61)<47)return RGB(0xfa5a55);
            if(q.x*q.x+(q.y-12)*(q.y-12)<195)return RGB(0x8393ac);
            if(Math.Abs(q.x)<16 && (Math.Abs(q.y-40)<4 || Math.Abs(q.y+24)<4 ||
                Math.Abs(q.y+44)<4 || Math.Abs(q.y+62)<4))return RGB(0xc5cfde);
            return RGB(0x373946);
        }
    }
}
