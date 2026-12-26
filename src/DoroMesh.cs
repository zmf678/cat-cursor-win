using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace CatCursorWin.Paw
{
    // Orthographic measurements on the supplied 1344 x 612 turnaround.
    // Each station is [height on sheet, front left/right, profile front/back].
    // Interpolating sections, rather than pictures, gives a closed solid that can
    // be viewed through a full turn. Coordinates in the rig are Y up and Z forward.
    internal static class DoroMesh
    {
        internal const double Unit = .17;
        internal const byte Skin=48, Cap=49, Fringe=50, Bang=51, Left=52, Right=53, Flick=54,
            Flower=55, Loop=56, Streamer=57, Violet=58, Knot=59, Forelock=60, Side=61, Brooch=62;
        internal const int Ring = 28;
        internal sealed class Solid
        {
            internal byte part;
            internal V[] points;
            internal int rows;
            internal int bone;
        }

        internal static readonly Solid[] Parts = Create();
        internal static readonly int[] Colors = LoadArt();

        static int[] LoadArt()
        {
            using (var file = typeof(DoroMesh).Assembly.GetManifestResourceStream("CatCursorWin.DoroViews.png"))
            using (var art = new Bitmap(file))
            {
                if(art.Width!=1344 || art.Height!=612) throw new InvalidDataException("DoroViews.png");
                var result=new int[art.Width*art.Height];
                var data=art.LockBits(new Rectangle(0,0,art.Width,art.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                try { Marshal.Copy(data.Scan0,result,0,result.Length); }
                finally { art.UnlockBits(data); }
                return result;
            }
        }

        static double Curve(double[] v,int k,int channel,double t)
        {
            int i = k*5 + channel;
            double a=v[Math.Max(0,k-1)*5+channel],b=v[i],c=v[i+5],d=v[Math.Min(v.Length-5+channel,i+10)];
            return b+.5*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
        }

        static Solid Loft(byte material,int bone,params double[] coordinates)
        {
            int count=coordinates.Length/5;
            var vertices = new List<V>();
            for (int k=0;k<count-1;k++)
            {
                int div=Math.Max(2,(int)Math.Ceiling((coordinates[k*5+5]-coordinates[k*5])/12));
                for (int row=0;row<(k==count-2?div+1:div);row++)
                {
                    double t=row/(double)div;
                    double y=Curve(coordinates,k,0,t);
                    double l=Curve(coordinates,k,1,t),r=Curve(coordinates,k,2,t);
                    double a=Curve(coordinates,k,3,t),b=Curve(coordinates,k,4,t);
                    double halfW = Math.Max(0,(r-l)*.5),halfD=Math.Max(0,(b-a)*.5);
                    for(int j=0;j<Ring;j++)
                    {
                        double phi=Ease.Tau*j/Ring, sn=Math.Sin(phi),cs=Math.Cos(phi);
                        double x=(l+r)*.5+halfW*sn;
                        double z=704-(a+b)*.5+halfD*cs;
                        double drop = 0;
                        if(material==Cap && y>270)
                        {
                            // Four soft points along the lower bob, visible from the back.
                            drop=Ease.Ramp(y,270,315)*Math.Max(0,-cs)*
                                (5*Math.Cos(phi*13)+4*Math.Cos(phi*21)-2);
                        }
                        vertices.Add(new V((x-255)*Unit,(195-y-drop)*Unit,z*Unit));
                    }
                }
            }
            return new Solid {part=material,bone=bone,rows=vertices.Count/Ring,points=vertices.ToArray()};
        }

        static Solid[] Create()
        {
            return new[] {
                Loft(Skin,0,
                    114,252,252,686,686, 130,196,307,642,726, 167,161,349,609,760,
                    207,146,362,588,773, 242,143,363,579,775, 266,148,359,580,766,
                    286,173,331,603,746, 298,220,292,639,720, 300,254,254,687,687),
                Loft(Cap,0,
                    59,262,262,702,702, 63,219,296,661,741, 82,171,332,614,786,
                    120,133,372,579,823, 164,112,386,587,840, 197,108,389,652,843,
                    240,113,382,681,835, 283,135,363,693,812, 308,168,333,708,782,
                    319,208,310,727,766, 322,250,250,749,749),
                // Forehead bangs and flaring locks follow their own curved spines.
                Loft(Fringe,1,
                    60,246,246,682,682, 70,205,282,623,681, 104,181,298,572,644,
                    148,196,302,554,611, 181,210,294,550,587, 209,224,281,555,577,
                    226,250,270,562,570, 228,260,260,565,565),
                Loft(Bang,1,
                    69,264,264,654,654, 87,251,315,612,663, 116,277,329,588,647,
                    161,294,344,599,644, 194,321,346,617,655, 205,344,344,638,638),
                Loft(Forelock,1,
                    70,225,225,659,659, 89,178,221,602,671, 128,151,209,565,633,
                    170,146,193,574,616, 201,150,175,593,612, 224,153,156,607,611, 227,153,153,608,608),
                Loft(Left,2,
                    99,175,175,632,632, 137,124,177,621,700, 191,109,158,654,735,
                    240,111,154,673,748, 278,124,166,671,733, 308,141,179,660,702,
                    326,160,186,652,668, 329,181,181,650,650),
                Loft(Left,2,
                    251,126,126,712,712,277,121,148,692,753,312,137,153,690,734,330,158,158,691,691),
                Loft(Right,3,
                    75,289,289,646,646, 93,277,346,610,691, 132,300,371,624,729,
                    171,336,388,662,748, 215,346,391,675,751, 259,334,378,671,742,
                    289,341,363,670,716, 314,335,351,661,688, 330,329,329,650,650),
                Loft(Side,3,
                    209,369,369,687,687, 240,347,382,670,732, 272,321,372,654,698, 286,315,353,644,678, 295,323,323,642,642),
                Loft(Flick,2,
                    133,135,135,686,686, 161,106,144,663,715, 185,88,126,654,702,
                    196,80,111,644,688, 201,94,94,651,651),
                // Headband rose is on the character's left temple, behind the fringe.
                Loft(Flower,4,
                    61,364,364,753,753, 67,342,389,728,775, 89,318,414,710,795,
                    116,314,425,701,809, 140,327,413,708,804, 158,351,395,730,781,
                    164,374,374,751,751),
                // A large white fabric bow with a smaller purple knot in front.
                BowPiece(-1,false,false),BowPiece(1,false,false),
                BowPiece(-1,false,true),BowPiece(1,false,true),
                BowPiece(-1,true,false),BowPiece(1,true,false),
                BowPiece(-1,true,true),BowPiece(1,true,true),
                Loft(Brooch,6, 158,401,401,728,728,161,393,409,713,743,
                    172,393,409,713,743,177,401,401,728,728),
                Loft(Brooch,5, 155,393,393,789,789,159,385,402,769,803,
                    176,385,402,769,803,180,393,393,789,789)
            };
        }

        static Solid BowPiece(int sign,bool small,bool hanging)
        {
            const int rows=12;
            V[] vertices = new V[rows*Ring];
            // Tangent points backward along the right profile. Normal points
            // diagonally out of the hair, keeping both halves visible in profile.
            V tangent=new V(.63,0,-.777), normal=new V(.777,0,.63);
            V pin=small ? new V(26.5,4.3,-6.4) : new V(23.75,4.3,-13.4);
            for(int i=0;i<rows;i++)
            {
                double t=i/(double)(rows-1);
                double cap=Math.Pow(Math.Max(0,1-Math.Pow(t,7)),.35);
                double f=small?.52:1;
                V center=pin+tangent*(sign*(hanging?5.9:10.25)*t*f);
                center+=V.Y*((hanging?-15.2:3.3)*f*t) + normal*(Math.Sin(t*Math.PI)*(hanging?.4:1.6));
                if(!small && sign<0)
                {
                    center.z-=t*(hanging?10.75:14.0);
                    center.x-=t*2.35;
                }
                for(int j=0;j<Ring;j++)
                {
                    double a=Ease.Tau*j/Ring;
                    double w=(hanging?2.7+t*1.55:1.75+t*4.1)*f*cap;
                    V axis=hanging?tangent:V.Y;
                    vertices[i*Ring+j]=center+axis*(Math.Cos(a)*w)+
                        normal*(Math.Sin(a)*(hanging?.83:1.55)*f*cap);
                }
            }
            return new Solid {part=small?(hanging?Violet:Knot):(hanging?Streamer:Loop),
                bone=small?6:5,rows=rows,points=vertices};
        }
    }
}
