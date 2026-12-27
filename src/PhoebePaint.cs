using System;
using P = CatCursorWin.Paw.PhoebeMesh;

namespace CatCursorWin.Paw
{
    internal sealed partial class Cat
    {
        // Colour changes on a material (lace, stocking stripes, face) do not
        // create geometry seams. Hair-to-hair creases use a lighter gold ink.
        bool PhoebeEdge(int at,int near)
        {
            int a=parts[at],b=parts[near];
            if(b==0 || a==b)return false;
            if(a>=P.Hair && a<=P.Lock && b>=P.Hair && b<=P.Lock) return false;
            if(a==P.Trim || b==P.Trim || a==P.Enamel || b==P.Enamel || a==P.Star || a==P.Clasp || a==P.Clip || b==P.Clip) return false;
            if(a==P.Face && (b==P.Bangs || b==P.Lock))return false;
            if(b==P.Face && (a==P.Bangs || a==P.Lock))return false;
            return true;
        }

        int PhoebePigment(int i,double x,double y,double z,int id,double shade)
        {
            int d=Math.Max(1,(int)Math.Round(.48*samples));
            int ink=RGB(P.Ink);
            if(PhoebeEdge(i,i-d)||PhoebeEdge(i,i+d)||PhoebeEdge(i,i-w*d)||PhoebeEdge(i,i+w*d))
                return ink;
            V point=new V(x,y,z);
            if(id==Yarn)
            {
                V normal=(point-yarnPos)*invYarnR;
                V ice=peelAxes.Inverse(normal);
                double snow=Math.Sin(ice.y*18+ice.x*13)*Math.Cos(ice.z*9-ice.x*19);
                int blue=Blend(0xaacbea,0xfffefd,.57+.96*shade-.17*normal.y+.045*snow);
                if(snow>.91 || (normal.x+.39)*(normal.x+.39)*25+(normal.y+.56)*(normal.y+.56)*38<1)
                    return RGB(0xffffff);
                return blue;
            }
            if(id>=P.Coat)return PhoebeOutfit(point,id,shade);
            V q=face.Inverse(point-head)/P.Unit;
            double u=q.x, v=184-q.y;
            if((id==P.Face || id==P.Bangs || id==P.Lock) && v>198 && v<247 && q.z>30 &&
                p.open>=.27 && p.happy<=.50 && p.dizzy<=.26 && face.nose.z>-.51)
            {
                // The lashes overlap the fringe, even when the head turns in profile.
                double turn=face.side.z;
                double near=Ease.Ramp(Math.Sign(u)*turn,.45,.97);
                double along=(Math.Abs(u)-58-11*Math.Sign(u)*turn)/(1-.13*turn*turn);
                along=Ease.Mix(along,(77-q.z)*1.26,near);
                double eyeLine=212+.009*(along+7)*(along+7)+p.gazeY*2;
                double thick=6.5-1.8*Ease.Ramp(along,18,42);
                if(along>-31 && along<48 && Math.Abs(v-eyeLine)<thick*Ease.Window(along,-31,-26,42,48))
                    return RGB(0x230d12);
            }
            if(id==P.Face)return PhoebeFace(u,v,q.z);
            if(id==P.Clip || id==P.Tie) return ink;
            if(id==P.Enamel)return Blend(0x1454b9,0x419bf8,.62+shade);
            if(id==P.Crown)
            {
                double band=v+.375*(q.z+23);
                if(band>54)
                {
                    double angle=Math.Atan2(u,q.z+23);
                    double wave=6*Math.Abs(Math.Sin(angle*11));
                    if(band>=64+wave)
                    {
                        if(band<71+wave || band>82+wave && band<92+wave || band>101) return ink;
                        return Blend(0x142573,0x445fbb,.53+shade);
                    }
                }
            }
            if(id==P.Crown || id==P.Brim)
                return Blend(0xebeaf3,0xfffffe,.76+shade*.54);
            if(id==P.Lock || id==P.Bangs)
            {
                if(parts[i-d]==P.Face || parts[i+d]==P.Face || parts[i+w*d]==P.Face ||
                    parts[i-w*d]==P.Face || parts[i+2*w*d]==P.Face)
                    return RGB(0xb28e3c);
                if(id==P.Lock && v>223 && (parts[i+2*d]==P.Hair || parts[i-2*d]==P.Hair || parts[i+2*w*d]==P.Hair)) return RGB(0xb5933d);
                if(q.z>43 && v>154)
                {
                    double t=(v-155)/94;
                    if(v<221 && (Math.Abs(u+27+26*t-15*t*t)<3.2 ||
                        Math.Abs(u-85-28*t+7*t*t)<3.1 ||
                        Math.Abs(u-30-22*t+10*t*t)<3 || Math.Abs(u+77+32*t-12*t*t)<3.1))
                        return RGB(0xb79849);
                    if(v>192 && (u<-95 && v<256 && Math.Abs(u+117+32*t-30*t*t)<3.1 ||
                        Math.Abs(u-151+22*t*t)<3.3 && v<285)) return RGB(0xc4a554);
                }
            }
            double warmth=.54+shade*.31-.16*Ease.Ramp(v,190,440)-.15*Ease.Ramp(v,155,82);
            int honey=Blend(0xf3d88c,0xffefbe,warmth);
            if(id==P.Hair && q.z>0) honey=Blend(honey,0xe7bd63,.065);
            return honey;
        }

        int PhoebeOutfit(V point,int id,double shade)
        {
            int ink=RGB(P.Ink);
            int white=Blend(0xdedfec,0xfffefd,.83+.57*shade);
            if(id==P.Glove || id==P.Glove+1)return Blend(0x321c1e,0x623d34,.47+shade);
            if(id==P.Boot || id==P.Boot+1)return Blend(0x20161c,0x493337,.45+shade);
            if(id==P.Trim)return ink;
            if(id==P.Sleeve || id==P.Sleeve+1)return white;
            if(id==P.Sock || id==P.Sock+1)
            {
                int k=id-P.Sock+2;
                double t=(point-mounts[k]).Dot(limbUV[k]);
                if(t<.33)return RGB(0xffefde);
                if(t<.426 || t>.58 && t<.66)return ink;
                return white;
            }
            V axis=hips-chest;
            double f=(point-chest).Dot(axis)/Math.Max(1,axis.Squared);
            double x=(point-chest).Dot(torso.side)/P.Unit;
            double y=326+98*f;
            double z=(point-chest).Dot(torso.nose)/P.Unit;
            if(id==P.Clasp)return RGB(0xffdf8d);
            if(id==P.Star)
            {
                V q=torso.Inverse(point-chest);
                double u=Math.Abs(q.x-1),v=Math.Abs(q.y+1.2);
                return Math.Pow(u/1.56,.59)+Math.Pow(v/2.14,.59)<1?RGB(0xffea9b):ink;
            }
            if(id==P.Mantle)
            {
                double curve=y-359+.028*(x-26)*(x-26);
                if(curve>1 && curve<12)return RGB(0x222157);
                return Blend(0x281820,0x493237,.45+shade);
            }
            if(id==P.Scarf || id==P.Ribbon)
            {
                if(id==P.Scarf && (Math.Pow(x+10,2)+Math.Pow(y-382,2)<13 ||
                    Math.Pow(x+22,2)+Math.Pow(y-370,2)<6 ||
                    Math.Abs(x+16+y-385)<2 && y>380 && y<388))return RGB(0xc6f1ff);
                return Blend(0x216ab6,0x83c7ff,.34+shade*.58+(y-335)*.004);
            }
            if(z>0)
            {
                if(y>427 && Math.Abs(x+8)<Math.Min(11,2.1+(y-427)*.29))return ink;
                if(x>37 && x<54 && y>401)
                {
                    if(Math.Abs(x-46)<2.5 && (y>420&&y<425||y>434&&y<440))return RGB(0xffefbe);
                    return x>41 && x<51 ? RGB(0x6b4745):ink;
                }
                if(x>17 && Math.Abs(y-380-.45*(x-12))<4.4)return ink;
            }
            return white;
        }

        int PhoebeFace(double u,double y,double z)
        {
            int skin=Blend(0xffebd8,0xfff6f0,Ease.Ramp(y,225,322));
            if(z<12)return skin;
            double turn=face.side.z, arc=turn*turn;
            double sign=u<0?-1:1;
            double profile=Ease.Ramp(turn*sign,.63,.96);
            double rear=Ease.Ramp(face.nose.z,.03,-.58);
            double dx=(u-58*sign-17*turn*arc-p.gazeX*3.3)/(1-.22*arc);
            dx=Ease.Mix(dx,sign*(75-z)*2.07,profile);
            dx+=sign*rear*56;
            double dy=y-260-p.gazeY*2.2;
            if(Math.Abs(dx)<52 && Math.Abs(dy)<70)
            {
                double r=dx*dx/1156+dy*dy/1332;
                if(p.dizzy>.26 && r<1)
                    return Math.Cos(Math.Atan2(dy,dx)+Math.Sqrt(r)*15+beat*9)>.28 ? RGB(0x512741):RGB(0xd4c4f4);
                if(p.open<.27||p.happy>.50)
                {
                    double curve=(p.happy>.50?1:-1)*(.019*dx*dx-7);
                    if(Math.Abs(dx)<29 && Math.Abs(dy-curve)<4.6)return RGB(0x35191f);
                }
                else
                {
                    double xx=dx/(1+.058*p.pupil), yy=dy/Math.Max(.21,p.open);
                    double d=xx*xx/1160+yy*yy/1310;
                    if(d<1.026)
                    {
                        if(d>.80)return Blend(0x260c16,0x675181,Ease.Ramp(yy,-5,29));
                        double glint=(xx+2*sign)*(xx+2*sign)/234+(yy+20)*(yy+20)/64;
                        if(glint<1)return RGB(0xfffef7);
                        double bright=(xx-4*sign)*(xx-4*sign)/102+(yy-26)*(yy-26)/42;
                        if(bright<1)return RGB(0xe2cef8);
                        if(yy<.006*xx*xx-1)return Blend(0x260912,0x571c46,Ease.Ramp(yy,-19,2));
                        return Blend(0xad8bcb,0xd4bef5,Ease.Ramp(yy,0,32));
                    }
                }
            }
            double cheek=Ease.Mix(u-69*sign-12*turn*arc,sign*(72-z),profile);
            double blush=cheek*cheek/1080+(y-303)*(y-303)/325;
            if(blush<1.25 && y>280)return Blend(skin,0xfaad9f,(.79+.16*p.blush)*Ease.Ramp(blush,1.25,.42));
            double lip=Ease.Mix(u-14*turn,Math.Sign(turn)*(102-z)*2.72,Ease.Ramp(Math.Abs(turn),.76,.98));
            double mouth=Ease.Limit(p.mouth);
            double mx=(lip+2)/(7.2+9*mouth),my=(y-294+2.6*mx*mx)/(4.2+10.2*mouth);
            if(mx*mx+my*my<1.0)return my>.12?RGB(0xe78687):RGB(0x952f40);
            if(Math.Abs(turn)>.94 && z>106 && Math.Abs(y-286)<1.5 && Math.Abs(u)<45)return RGB(0x85424c);
            return skin;
        }
    }
}
