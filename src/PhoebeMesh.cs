using System;
using System.Collections.Generic;

namespace CatCursorWin.Paw
{
    // Measurements in pixels on the supplied 1256 x 560 turnaround. The frontal
    // centre line is x=626, the left profile centre x=186 and the floor y=535.
    // The mesh uses the same Y-up rings and depth rasterizer as Doro.
    internal static class PhoebeMesh
    {
        internal const double Unit=.157;
        internal const int Ink=0x28151c;
        internal const byte Face=64, Hair=65, Bangs=66, Lock=67, Tuft=68, Tie=69,
            Brim=70, Crown=71, Clip=72, Enamel=73, Coat=74, Scarf=75, Mantle=76,
            Sleeve=77, Glove=79, Sock=81, Boot=83, Star=85, Clasp=86, Ribbon=87, Trim=88;
        internal const int Rigid=0, Flow=1, Torso=2;
        const int Ring=DoroMesh.Ring;
        internal static readonly DoroMesh.Solid[] Parts=Create();

        static double Pow(double n,double exponent)
        {
            return Math.Sign(n)*Math.Pow(Math.Abs(n),exponent);
        }

        // [y, left, right, near, far] cross sections, interpolated once on load.
        static DoroMesh.Solid Shape(byte id,int bone,double roundness,params double[] keys)
        {
            var points=new List<V>();
            for(int i=0;i<keys.Length-5;i+=5)
            {
                int steps=Math.Max(2,(int)Math.Ceiling((keys[i+5]-keys[i])/17));
                for(int k=0;k<(i==keys.Length-10?steps+1:steps);k++)
                {
                    double t=k/(double)steps;
                    double[] row=new double[5];
                    for(int c=0;c<5;c++)
                    {
                        double a=keys[Math.Max(0,i-5)+c],b=keys[i+c];
                        double f=keys[i+c+5],d=keys[Math.Min(keys.Length-5,i+10)+c];
                        row[c]=b+.5*t*(f-a+t*(2*a-5*b+4*f-d+t*(3*b-3*f+d-a)));
                    }
                    double rx=Math.Max(0,(row[2]-row[1])*.5),rz=Math.Max(0,(row[4]-row[3])*.5);
                    for(int j=0;j<Ring;j++)
                    {
                        double angle=Ease.Tau*j/Ring;
                        double sn=Pow(Math.Sin(angle),roundness),cs=Pow(Math.Cos(angle),roundness);
                        double x=.5*(row[1]+row[2])-626+rx*sn;
                        double z=186-.5*(row[3]+row[4])+rz*cs;
                        double y=row[0];
                        if(id==Hair)
                        {
                            // Hair sweeps from the cheeks into a continuous flared cape.
                            double f=x/168.0;
                            z+=Ease.Ramp(y,253,370)*(33*f*f-16);
                            y+=Ease.Ramp(y,340,425)*(20*Math.Pow(f,6)-3*f-3*f*f-2);
                        }
                        if(id==Brim || id==Crown)
                        {
                            // Keep the crown centred on the hair, not on the face.
                            if(id==Crown) y+=8*Ease.Ramp(y,81,21);
                            y-=z*.375;
                            z-=23;
                            if(id==Brim) y+=13*Ease.Ramp(z,0,-184);
                        }
                        if(id==Hair || id==Lock || id==Tie || id==Tuft)
                            y=Math.Max(y,117-.375*(z+23)+13*Ease.Ramp(z,0,-184));
                        if(id==Coat)
                        {
                            y-=Ease.Ramp(y,414,449)*7*x*x/5041;
                        }
                        if(id==Scarf) y-=Ease.Ramp(y,386,408)*18*Ease.Limit(1-Math.Abs(x+10)*.05);
                        points.Add(new V(x,184-y,z)*Unit);
                    }
                }
            }
            return new DoroMesh.Solid { part=id,bone=bone,rows=points.Count/Ring,points=points.ToArray() };
        }

        static DoroMesh.Solid Fringe()
        {
            // A shallow, curved shell with a scalloped cut, separate from the face.
            // Run the rings across the forehead to keep the tiny centre notch.
            var points=new List<V>();
            for(int i=0;i<=40;i++)
            {
                double u=i/20.0-1, x=137*u;
                double low=220-5*u*u-10*Ease.Pulse(x,-6,11)+6*Ease.Pulse(x,-76,13)
                         +26*Ease.Ramp(Math.Abs(u),.6,1);
                double high=52+74*Math.Pow(u,4);
                double side=Math.Sqrt(Math.Max(.001,1-.94*u*u));
                for(int j=0;j<Ring;j++)
                {
                    double a=Ease.Tau*j/Ring, f=Pow(Math.Cos(a),.52);
                    double y=Ease.Mix(high,low,.5+.5*f);
                    double z=side*(105+Pow(Math.Sin(a),.65)*24+3*Ease.Ramp(y,123,207)
                                        -58*Ease.Ramp(y,164,54));
                    y=Math.Max(y,117-.375*(z+23)+13*Ease.Ramp(z,0,-184));
                    points.Add(new V(x,184-y,z)*Unit);
                }
            }
            return new DoroMesh.Solid{part=Bangs, bone=Rigid, rows=points.Count/Ring,points=points.ToArray()};
        }

        static DoroMesh.Solid[] Create()
        {
            return new[] {
                Shape(Face,Rigid,.76,
                    109,626,626,156,156, 134,550,700,100,226, 176,525,727,79,252,
                    219,519,735,75,266, 258,517,735,78,264, 278,516,734,69,254,
                    300,530,720,81,229, 316,565,687,110,212, 321,600,654,136,190,322,626,626,161,161),
                Shape(Hair,Flow,.85,
                    47,626,626,180,180, 62,550,700,109,254, 105,495,760,77,307,
                    154,470,785,83,338, 195,464,791,110,347, 240,468,789,146,342,
                    302,475,785,178,335, 342,470,791,197,339, 378,457,802,210,350,
                    403,456,803,212,355, 423,469,796,218,349, 432,490,775,229,337,
                    432,532,720,263,309, 435,626,626,285,285),
                Fringe(),
                Shape(Lock,Rigid,.84,
                    83,536,536,125,125, 112,501,561,100,161, 158,477,543,83,176,
                    198,468,533,89,178, 223,470,527,120,176, 246,492,524,134,168,
                    263,518,526,139,149, 266,525,525,146,146),
                Shape(Lock,Rigid,.86,
                    85,716,716,124,124, 105,684,745,103,163, 146,689,775,91,202,
                    191,700,788,103,217, 232,718,777,132,217, 265,724,762,143,208,
                    292,722,744,151,180, 316,719,719,151,151),
                Shape(Tuft,Rigid,.88,
                    115,481,481,153,153, 119,470,496,111,140, 135,461,497,104,138,
                    161,457,477,112,143, 186,447,447,126,126),
                Shape(Tie,Rigid,1,122,495,495,104,104, 130,484,501,92,114,
                    148,479,492,94,125, 160,480,480,110,110),
                // Both the top and underside of the tilted, turned-up brim are closed.
                Shape(Brim,Rigid,1,
                    92,626,626,186,186, 94,492,761,68,304, 99,448,811,40,332,
                    106,426,835,27,351, 113,425,836,25,352, 122,433,824,32,348,
                    129,497,751,74,299, 131,626,626,186,186),
                Shape(Crown,Rigid,1,
                    20,626,626,186,186, 23,590,662,148,225, 32,556,696,120,255,
                    51,530,722,92,282, 73,516,736,78,295, 96,509,743,71,303,
                    106,511,741,73,301, 109,626,626,186,186),
                // Torso pieces are skinned between the shoulder and hip anchors.
                Shape(Coat,Torso,.81,
                    302,626,626,187,187, 312,594,658,148,215, 331,570,684,134,231,
                    367,568,686,129,234, 406,563,689,126,239, 446,553,699,122,244,
                    455,555,697,126,241, 458,568,684,135,232, 459,626,626,181,181),
                Shape(Mantle,Torso,.9,
                    308,632,632,168,168, 316,569,689,123,210, 327,566,688,119,211,
                    342,581,678,117,172, 360,623,665,113,137, 373,641,662,111,126,
                    379,651,651,116,116),
                Shape(Scarf,Torso,.62,
                    307,617,617,130,130, 318,600,632,114,138, 352,593,637,103,123,
                    390,594,637,103,121, 409,597,636,105,118, 412,616,616,112,112),
                Shape(Ribbon,Torso,.73,
                    317,579,579,153,153, 332,563,580,128,158, 356,542,562,111,139,
                    383,529,547,103,127,405,530,530,107,107)
            };
        }
    }
}
