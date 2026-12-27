using System;
using System.Collections.Generic;

namespace CatCursorWin.Paw
{
    // Measured in the 480 x 640 reference. The floor is at y=596, the face
    // pivot at (242,206). Positive z is toward the viewer. The straight and
    // crossed sleeves are different pieces; they must never swap on a turn.
    internal static class NuonuoMesh
    {
        internal const double Unit=.15;
        internal const int Ink=0x596263;
        internal const int Head=0, Hair=1, Torso=2, Arm=3, Leg=5, Foot=7, Remote=9;
        internal const byte Skin=90, Crown=91, Fringe=92, Side=93, Flick=94,
            Wave=95, CurlA=96, CurlB=97, Shirt=98, Skirt=99, Collar=100,
            Bow=101, Knot=102, Red=103, Wrap=104, Hand=105, Tight=106, Shoe=107, Control=108;
        const int Ring=DoroMesh.Ring;
        internal static readonly DoroMesh.Solid[] Parts=Create();
        internal static readonly DoroMesh.Solid Toy=Loft(Control,Remote,.38,
            -81,0,0,0,0,-79,-18,18,-6,6,-74,-24,24,-10,10,72,-24,24,-10,10,78,-20,20,-7,7,80,0,0,0,0);

        static double Round(double n,double e)
        {
            return Math.Sign(n)*Math.Pow(Math.Abs(n),e);
        }

        // Each row defines a rounded transverse section (y, left, right, rear, front).
        // Neighbouring key sections interpolate with a common tangent.
        static DoroMesh.Solid Loft(byte id,int bone,double power,params double[] keys)
        {
            var points=new List<V>();
            double[] v=new double[5];
            for(int row=0;row<keys.Length-5;row+=5)
            {
                int pieces=Math.Max(2,(int)Math.Ceiling((keys[row+5]-keys[row])/18));
                for(int k=0;k<(row==keys.Length-10?pieces+1:pieces);k++)
                {
                    double t=k/(double)pieces;
                    for(int c=0;c<5;c++)
                    {
                        double a=keys[Math.Max(0,row-5)+c],b=keys[row+c],d=keys[row+5+c],
                            f=keys[Math.Min(row+10,keys.Length-5)+c];
                        v[c]=b+.5*t*(d-a+t*(2*a-5*b+4*d-f+t*(3*b-3*d+f-a)));
                    }
                    double rx=Math.Max(0,(v[2]-v[1])*.5), rz=Math.Max(0,(v[4]-v[3])*.5);
                    for(int j=0;j<Ring;j++)
                    {
                        double angle=Ease.Tau*j/Ring;
                        double x=.5*(v[1]+v[2])+rx*Round(Math.Sin(angle),power);
                        double z=.5*(v[3]+v[4])+rz*Round(Math.Cos(angle),power);
                        double y=v[0];
                        if(id==Skirt)y-=28*Ease.Ramp(y,460,531)*Math.Pow(Math.Abs(x)/116,2.4);
                        if(id==Hand)y+=Ease.Ramp(y,108,124)*2.1*Math.Cos(x*.45);
                        if(id==Crown)y+=1.1*Ease.Pulse(x,0,18)*Ease.Ramp(y,75,50);
                        double origin=bone<=Hair?206:bone==Torso?596:0;
                        points.Add(new V(x,origin-y,z)*Unit);
                    }
                }
            }
            return new DoroMesh.Solid{part=id,bone=bone,points=points.ToArray(),rows=points.Count/Ring};
        }

        // Frontal curtain follows the skull. The centre lock, notch and pointed
        // temples have their own lower edge, including in three-quarter profile.
        static DoroMesh.Solid Bangs()
        {
            const int n=72;
            var pts=new V[(n+1)*Ring];
            for(int i=0;i<=n;i++)
            {
                double u=i/36.0-1, x=151+89*u;
                double high=30+96*(1-Math.Sqrt(Math.Max(0,1-u*u)));
                double bottom=141-17*Ease.Ramp(x,125,118)-17*Ease.Ramp(x,165,177)
                    -7*Ease.Pulse(x,158,3)+22*Ease.Ramp(x,114,66)+15*Ease.Ramp(x,207,236);
                double f=Ease.Ramp(Math.Abs(u),1,.953);
                for(int j=0;j<Ring;j++)
                {
                    double a=Ease.Tau*j/Ring;
                    double y=.5*(high+bottom)+.5*(bottom-high)*Round(Math.Cos(a),.44)*f;
                    double z=95-37*u*u-15*Math.Pow(u,6)-53*Math.Pow(Ease.Limit((118-y)/86),2);
                    z+=f*(Round(Math.Sin(a),.56)*9-4);
                    pts[i*Ring+j]=new V(x-161,110-y,z)*NuonuoArt.Unit;
                }
            }
            return new DoroMesh.Solid{part=Fringe,bone=Head,rows=n+1,points=pts};
        }

        // Reference-pixel stations for the visible contours. The GIF ends at
        // y=305; the continuing skirt and shoes use the full-body video views.
        static DoroMesh.Solid Ref(byte id,int bone,double e,params double[] v)
        {
            double scale=NuonuoArt.Unit/Unit;
            for(int i=0;i<v.Length;i+=5)
            {
                v[i]=bone==Torso ? 596+(v[i]-NuonuoArt.Floor)*scale : 206+(v[i]-NuonuoArt.EyeBase)*scale;
                v[i+1]=(v[i+1]-NuonuoArt.Centre)*scale;
                v[i+2]=(v[i+2]-NuonuoArt.Centre)*scale;
                v[i+3]*=scale;v[i+4]*=scale;
            }
            return Loft(id,bone,e,v);
        }

        static DoroMesh.Solid[] Create()
        {
            var parts=new List<DoroMesh.Solid>();
            parts.Add(Ref(Skin,Head,.58,
                75,153,153,30,30, 91,95,210,-16,69,112,83,222,-32,83,
                142,79,229,-49,89,163,74,229,-51,90,178,73,230,-49,89,
                189,77,229,-41,83,195,85,225,-33,69,197.6,102,207,-22,51,198,153,153,22,22));
            parts.Add(Ref(Crown,Head,.94,
                16.7,146,146,8,8,17.9,130,193,-14,19,21,118,210,-29,31,
                28,103,225,-47,47,40,86,241,-66,61,52,75,251,-82,71,
                70,63.5,262,-98,78,88,55.5,272,-105,82,110,47,282,-108,65,
                136,40,288,-108,-1,160,37,289,-104,-19,178,37.8,287,-99,-24,
                197,51,278,-90,-28,214,103,235,-79,-42,223,157,157,-64,-64));
            parts.Add(Bangs());
            parts.Add(Ref(Side,Head,.82,
                56,83,83,41,41,80,58.5,89,-16,63,107,48.3,82,-25,67,132,40,80,-37,63,
                152,38,78,-39,58,171,37.5,73.3,-36,60,186,40,75,-33,51,
                197,47,81,-24,43,204,59,85,-12,34,207,77,88,3,24,209,88,88,18,18));
            parts.Add(Ref(Side,Head,.87,53,228,228,37,37,78,224,267,-15,66,
                110,224,282,-38,70,140,227,288,-35,65,155,227,289,-34,58,
                173,229,287,-30,57,189,230,279,-24,56,202,228,268,-13,46,
                210,226,247,7,40,214,224,224,33,33));
            parts.Add(Ref(Flick,Head,.9,151,48,48,31,31,167,38,54,0,32,185,38,42,8,27,193,39,39,16,16));
            parts.Add(Ref(Flick,Head,.9,146,236,236,45,45,159,227,249,29,55,173,224,231,45,60,183,220,220,49,49));
            parts.Add(Ref(Flick,Head,.9,153,271,271,4,4,166,268,288,-17,25,193,276,283,-9,20,205,276,276,4,4));
            parts.Add(Ref(Wave,Hair,.77,
                107,100,100,-65,-65,141,63,120,-86,-20,170,47,128,-79,-16,
                195,43,124,-79,-15,218,40,114,-78,-11,234,39,106,-80,-11,
                243,45,97,-77,-21,253,66,122,-75,-30,275,58,120,-66,-28,
                286,69,107,-62,-28,300,64,92,-59,-30,314,73,96,-56,-31,318,79,79,-45,-45));
            parts.Add(Ref(Wave,Hair,.82,116,212,212,-50,-50,143,201,276,-79,-24,
                168,202,282,-92,-10,190,195,286,-87,-16,216,202,295,-82,-12,
                231,198,288,-85,-16,252,199,261,-80,-21,273,210,269,-78,-21,
                289,203,253,-68,-23,302,199,255,-64,-22,312,223,250,-59,-30,319,237,237,-42,-42));
            parts.Add(Ref(CurlA,Hair,.91,89,122,122,-86,-86,137,78,152,-106,-34,
                178,76,173,-113,-41,213,69,178,-112,-48,236,65,182,-118,-42,255,86,179,-111,-31,
                276,76,181,-103,-33,303,81,177,-98,-44,324,102,172,-88,-48,336,151,151,-65,-65));
            parts.Add(Ref(CurlB,Hair,.91,101,203,203,-89,-89,137,175,244,-104,-43,
                176,170,253,-112,-48,211,153,262,-118,-40,237,146,261,-122,-41,264,165,244,-111,-39,
                284,155,250,-106,-38,310,151,232,-92,-47,330,149,211,-77,-49,337,167,167,-59,-59));
            parts.Add(Ref(CurlA,Hair,.89,254,98,98,-73,-73,287,83,125,-96,-49,
                309,84,119,-78,-48,328,89,89,-58,-58));
            parts.Add(Ref(CurlB,Hair,.89,258,214,214,-78,-78,292,196,238,-95,-45,
                311,207,234,-81,-47,327,231,231,-59,-59));
            parts.Add(Ref(Shirt,Torso,.77,
                189,161,161,0,0,197,123,191,-34,40,215,109,201,-42,47,242,101,202,-50,51,
                260,102,206,-48,52,270,105,207,-48,48,279,147,147,0,0));
            parts.Add(Ref(Skirt,Torso,.86,
                259,151,151,5,5,264,113,190,-40,44,270,104,204,-51,56,
                304,97,212,-58,64,321,92,217,-64,72,330,95,214,-63,71,333,112,200,-51,64,333,154,154,6,6));
            parts.Add(Ref(Collar,Torso,.75,192,140,140,38,38,197,132,154,35,49,
                203,129,146,38,52,218,124,124,45,45));
            parts.Add(Ref(Collar,Torso,.75,192,167,167,42,42,197,148,175,37,52,
                204,158,178,43,53,216,180,180,42,42));
            parts.Add(Ref(Bow,Torso,.76,219,139,139,54,54,225,126,139,45,62,234,123,140,45,61,
                240,132,146,49,61,244,149,149,53,53));
            parts.Add(Ref(Bow,Torso,.83,224,167,167,56,56,228,159,180,51,64,232,155,183,46,62,
                241,151,166,50,63,244,148,148,54,54));
            parts.Add(Ref(Bow,Torso,.82,241,139,139,56,56,244,118,148,48,60,
                250,116,133,47,65,257,120,120,52,52));
            parts.Add(Ref(Bow,Torso,.82,243,153,153,53,53,246,149,185,45,63,253,154,180,50,65,
                258,167,167,54,54));
            parts.Add(Ref(Bow,Torso,.79,244,148,148,57,57,252,131,142,52,65,264,123,137,48,63,273,136,136,56,56));
            parts.Add(Ref(Bow,Torso,.79,244,149,149,53,53,251,151,159,51,59,263,156,178,51,62,269,180,180,52,52));
            parts.Add(Ref(Knot,Torso,1,240,149,149,61,61,243,146,152,52,65,247,148,148,58,58));

            for(int i=0;i<2;i++)
            {
                parts.Add(Loft(i==0?Wrap:Red,Arm+i,.93,
                    -13,0,0,0,0,-6,-20,20,-21,21,11,-28,28,-29,29,
                    35,-30,30,-30,30,69,-34,34,-36,36,91,-32,32,-34,34,
                    101,-29,29,-30,30,105,0,0,0,0));
                parts.Add(Loft(Hand,Arm+i,.86,89,0,0,0,0,99,-21,21,-19,19,
                    112,-23,23,-20,21,121,-16,16,-14,17,125,0,0,2,2));
                parts.Add(Loft(Tight,Leg+i,.86,
                    -13,0,0,0,0,-2,-26,26,-26,26,20,-28,28,-27,27,
                    60,-24,24,-22,22,73,-19,19,-18,18,75,0,0,0,0));
                parts.Add(Loft(Shoe,Foot+i,.78,-9,0,0,2,2,-5,-21,21,-20,24,
                    3,-24,24,-22,28,17,-22,22,-21,37,24,-19,19,-17,32,25,0,0,8,8));
            }
            return parts.ToArray();
        }
    }
}
