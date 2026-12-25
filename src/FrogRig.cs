using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace CatCursorWin
{
    // Orthographic, depth-buffered model. Tapered swept spheres keep the joints round
    // through deep bends and let the fingers move in front of the belly independently.
    internal sealed class FrogRig : IDisposable
    {
        private struct V
        {
            internal float X, Y, Z;
            internal V(float x, float y, float z) { X=x; Y=y; Z=z; }
            public static V operator +(V a, V b) { return new V(a.X+b.X,a.Y+b.Y,a.Z+b.Z); }
            public static V operator -(V a, V b) { return new V(a.X-b.X,a.Y-b.Y,a.Z-b.Z); }
            public static V operator *(V a, float k) { return new V(a.X*k,a.Y*k,a.Z*k); }
        }

        private const byte Skin=1, Trunk=2, Hand=3, Foot=4, Leg=5;
        private const int Width=440, Height=560, Base=505;
        private float _ss;
        private int _stride, _rows;
        private float[] _depth;
        private byte[] _part;
        private int[] _pixels;
        private Bitmap _image;
        private float _sin, _cos;
        private readonly V[] _joints = new V[12];
        private readonly int[] _front;
        private readonly int _atlasWidth;
        private float _lean, _pitch, _sway, _bob, _stridePhase, _move, _run, _think;
        private float _time, _turn, _armBlend, _hipTurn;

        // Silhouette measurements in pixels on the supplied front/side/back sheet.
        private static readonly int[] Shape = {
            95,9,417,437, 99,22,404,448, 105,32,394,458, 115,41,384,466,
            125,45,378,469, 135,47,372,474, 145,49,367,478, 155,52,362,477,
            165,54,357,474, 175,58,353,468, 185,64,350,465, 195,71,346,464,
            205,79,342,465, 215,84,340,468, 225,88,337,473, 235,90,336,476,
            245,91,334,476, 255,92,333,484, 265,94,332,489, 275,96,331,492,
            285,99,330,499, 295,101,329,505, 305,102,329,508, 315,103,329,510,
            325,103,329,512, 335,103,329,512, 345,103,330,511, 355,102,331,510,
            365,99,333,508, 375,96,337,504, 385,93,341,500, 395,88,346,493,
            405,81,354,484, 415,71,365,473, 425,54,384,457, 431,34,398,438, 434,4,416,419
        };

        public FrogRig()
        {
            using (var input=typeof(FrogRig).Assembly.GetManifestResourceStream("CatCursorWin.FrogViews.png"))
            using (Bitmap sheet=new Bitmap(input))
            {
                _atlasWidth=sheet.Width;
                _front=new int[sheet.Width*sheet.Height];
                var data=sheet.LockBits(new Rectangle(0,0,sheet.Width,sheet.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                try { Marshal.Copy(data.Scan0,_front,0,_front.Length); }
                finally { sheet.UnlockBits(data); }
            }
        }

        private static float Sin(float x) { return (float)Math.Sin(x); }
        private static float Cos(float x) { return (float)Math.Cos(x); }
        private static float Sat(float x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
        private static float Ease(float a, float b, float t)
        {
            float u = Sat((t-a)/(b-a));
            return u*u*(3-2*u);
        }
        private static V Mix(V a,V b,float t) { return a+(b-a)*t; }
        private V Turn(float x, float y, float z)
        {
            return new V(x*_cos + z*_sin,y,z*_cos - x*_sin);
        }

        private void Begin(float density)
        {
            if (_ss != density)
            {
                if (_image != null) _image.Dispose();
                _ss = density;
                _stride = (int)(Width*_ss);
                _rows = (int)(Height*_ss);
                int len = _stride*_rows;
                _depth = new float[len];
                _part = new byte[len];
                _pixels = new int[len];
                _image = new Bitmap(_stride,_rows,PixelFormat.Format32bppPArgb);
            }
            Array.Clear(_depth,0,_depth.Length);
            Array.Clear(_pixels,0,_pixels.Length);
        }

        private void Ball(V a, float r, byte material, float blend)
        {
            Tube(a,a,r,r,material,blend);
        }

        private void Tube(V a,V b,float radiusA,float radiusB,byte material,float blend)
        {
            // Solve the nearest surface along the view ray analytically for each covered pixel.
            float x0=(Width*0.5f+a.X)*_ss, y0=(Base-a.Y)*_ss, z0=(256+a.Z)*_ss;
            float dx=(b.X-a.X)*_ss, dy=(a.Y-b.Y)*_ss, dz=(b.Z-a.Z)*_ss;
            float r=radiusA*_ss, q=radiusB*_ss, dr=q-r;
            int left=Math.Max(1,(int)(x0+Math.Min(-r,dx-q)));
            int right=Math.Min(_stride-2,(int)(x0+Math.Max(r,dx+q)+1));
            int top=Math.Max(1,(int)(y0+Math.Min(-r,dy-q)));
            int bottom=Math.Min(_rows-2,(int)(y0+Math.Max(r,dy+q)+1));
            float aa=dx*dx+dy*dy-dr*dr, denom=aa+dz*dz;
            float width=blend*_ss;
            for(int y=top;y<=bottom;y++)
            {
                float v=y+0.5f-y0, c0=r*r-v*v, b0=v*dy+r*dr;
                int i=y*_stride+left;
                for(int x=left;x<=right;x++,i++)
                {
                    float u=x+0.5f-x0, c=c0-u*u, dot=b0+u*dx;
                    float z;
                    if (aa > 0.0001f)
                    {
                        float h=c*aa+dot*dot;
                        if (h < 0) continue;
                        float t=(dot + dz*(float)Math.Sqrt(h/denom))/aa;
                        t = t<0 ? 0 : t>1 ? 1 : t;
                        float rr = c+t*(2*dot-aa*t);
                        if (rr < 0) continue;
                        z=z0+dz*t+(float)Math.Sqrt(rr);
                    }
                    else
                    {
                        float c1=c+2*dot-aa;
                        z=c>0 ? z0+(float)Math.Sqrt(c) : 0;
                        if(c1>0) z=Math.Max(z,z0+dz+(float)Math.Sqrt(c1));
                        if(z<=0) continue;
                    }
                    float old=_depth[i];
                    if(z>old) _part[i]=material;
                    float distance=Math.Abs(z-old);
                    if(distance < width)
                    {
                        float k=width-distance;
                        _depth[i]=Math.Max(z,old)+k*k/(4*width);
                    }
                    else if (z>old) _depth[i]=z;
                }
            }
        }

        private static int Byte(float v) { return v>255 ? 255 : v<0 ? 0 : (int)v; }
        private static int RGB(float r,float g,float b)
        {
            return unchecked((int)0xff000000) | (Byte(r)<<16) | (Byte(g)<<8) | Byte(b);
        }

        // The side plate gives the fore/aft extent of each horizontal ellipse.
        // Rotate and intersect each ellipse, then map the visible meridian into the
        // front or rear texture. A turn never swaps a complete body image.
        private void Body()
        {
            int k=0;
            for(int y=0;y<_rows;y++)
            {
                float measured = 565 - (Base-(y+.5f)/_ss-_bob);
                if(measured<95 || measured>=434) continue;
                while(k+8<Shape.Length && Shape[k+4]<measured) k+=4;
                float f=(measured-Shape[k])/(Shape[k+4]-Shape[k]);
                float a=Shape[k+1]+(Shape[k+5]-Shape[k+1])*f;
                float rear=Shape[k+2]+(Shape[k+6]-Shape[k+2])*f;
                float front=Shape[k+3]+(Shape[k+7]-Shape[k+3])*f;
                float b=(front-rear)*.5f;
                float center=(front+rear)*.5f-411;
                float upper=1-Ease(135,376,measured);
                float turn=_turn+_pitch*upper;
                float sn=Sin(turn), cs=Cos(turn);
                float radius=(float)Math.Sqrt(a*a*cs*cs + b*b*sn*sn);
                float ux=a*cs/radius, uz=b*sn/radius;
                float shift=_sway+_lean*upper+center*sn;
                int xmin=Math.Max(1,(int)((Width*.5f+shift-radius)*_ss));
                int xmax=Math.Min(_stride-2,(int)((Width*.5f+shift+radius)*_ss));
                int row=(int)measured*_atlasWidth;
                int i=y*_stride+xmin;
                for(int x=xmin;x<=xmax;x++,i++)
                {
                    float screen=((x+.5f)/_ss-Width*.5f-shift)/radius;
                    if (Math.Abs(screen)>=1) continue;
                    float nz=(float)Math.Sqrt(1-screen*screen);
                    float tx=ux*screen-uz*nz, tz=uz*screen+ux*nz;
                    float depth=(_ss*(256+center*cs-a*tx*sn+b*tz*cs));
                    if(depth<_depth[i])continue;
                    _depth[i]=depth;
                    _part[i]=Trunk;
                    float u=Math.Max(-.94f,Math.Min(.94f,tx));
                    if(measured>=190 && measured<410)
                        u=Math.Max(-.81f,Math.Min(.81f,u));
                    int col=(int)((tz>=0?171:665)+a*u);
                    int texel=_front[row+col];
                    float r=(texel>>16)&255, g=(texel>>8)&255, blue=texel&255;

                    float blend=Ease(.04f,.52f,Math.Abs(tz))*(1-Ease(153,218,measured));
                    float light=.79f+.21f*nz-.095f*screen;
                    float high=1-Ease(166,434,measured);
                    float baseR=(238+28*high)*light;
                    float baseG=(154+66*high)*light;
                    float baseB=(42+34*high)*light;
                    if(tz>0 && measured>193 && measured<396)
                    {
                        float v=measured-306;
                        float cream=Ease(-.05f,.055f,1-tx*tx/.955f-v*v/(v>0?3650f:5600f));
                        float warm=.86f+.14f*nz-.035f*screen;
                        baseR+=(244*warm-baseR)*cream;
                        baseG+=(211*warm-baseG)*cream;
                        baseB+=(154*warm-baseB)*cream;
                    }
                    if (r>211 && blue>212 && g>215) blend=0;
                    if(tz<0)blend*=.4f;
                    if(r>156 && r>=g)
                    {
                        float l=Sat((g-90)/135);
                        r=206+54*l;
                        g=130+89*l;
                        blue=22+47*l;
                    }
                    _pixels[i]=RGB(baseR+(r-baseR)*blend,baseG+(g-baseG)*blend,baseB+(blue-baseB)*blend);
                }
            }
        }

        private void Legs()
        {
            float sn=Sin(_hipTurn), cs=Cos(_hipTurn);
            for(int j=0;j<2;j++)
            {
                float side=j==0?-1:1;
                float phase=_stridePhase+(j==0?0:3.14159265f);
                float swing=Cos(phase)*_move;
                float raise=Math.Max(0,Sin(phase))*_move;
                float stride=swing*(39+25*_run);
                float lift=raise*(22+18*_run);
                float spread=side*57;
                V hip=new V(_sway+side*49*cs,175+_bob,-side*49*sn);
                V ankle=new V(spread*cs+stride*sn,13+lift, -spread*sn+stride*cs);
                ankle.X+=side*14*sn*sn;
                V thigh=Mix(hip,ankle,.32f);
                thigh.X+=sn*(5+raise*15);
                thigh.Z+=cs*(5+raise*15);
                V knee=Mix(hip,ankle,.58f);
                knee.X+=sn*(5+raise*23);
                knee.Z+=cs*(5+raise*23);
                // Wide thigh, taper through the calf, a narrow ankle and a splayed forefoot.
                Tube(hip,thigh,38,32.8f,Leg,4);
                Tube(thigh,knee,32.8f,23,Leg,4);
                Tube(knee,ankle,23,9.7f,Leg,3);
                float forward=sn*.94f+side*cs*.68f;
                float toward=cs*.85f-side*sn*.55f;
                V ball=ankle+new V(forward*36,-5+raise*4,toward*36);
                Tube(ankle,ball,12.4f,9.1f,Foot,3);
                for(int n=-1;n<=1;n++)
                {
                    V toe=ball+new V(8*n*toward,-2,-8*n*forward);
                    Tube(toe,toe+new V(11*forward,-.5f,11*toward),6.6f,5.8f,Foot,1.5f);
                }
                _joints[3*j]=hip; _joints[3*j+1]=knee; _joints[3*j+2]=ankle;
            }
        }

        private void Arms()
        {
            for(int j=0;j<2;j++)
            {
                float side=j==0?-1:1;
                float swing=Cos(_stridePhase)*_move*(-side);
                V shoulder=Turn(80*side,332,1);
                shoulder.X+=_sway+_lean*.66f; shoulder.Y+=_bob;
                V elbow=Turn(119*side,253,-swing*45+18);
                V wrist=Turn(116*side,181+Math.Abs(swing)*24,34-swing*70);
                V fingers=Turn(-side*.16f,-1,.14f);
                elbow.X+=_sway; elbow.Y+=_bob;
                wrist.X+=_sway; wrist.Y+=_bob;
                float hold=1-_armBlend;
                V middle=Turn(121*side,261,54);
                V palm=Turn(side*36,226,120);
                V dir=Turn(-side,-.14f,.08f);
                if (_think>0)
                {
                    // One forearm supports the other. The index finger rests at the lip.
                    middle=Mix(middle,j==0?new V(-83,264,114):new V(96,232,99),_think);
                    palm=Mix(palm,j==0?new V(-22+_lean,381+_bob+4*Sin(5*_time),98):new V(-46,242,139),_think);
                    dir=Mix(dir,j==0?new V(.22f,1,0):new V(-1,.12f,.15f),_think);
                }
                elbow=Mix(elbow,middle,hold);
                wrist=Mix(wrist,palm,hold);
                fingers=Mix(fingers,dir,hold);
                V upper=Mix(shoulder,elbow,.52f)+Turn(7*side,3,2);
                V fore=Mix(elbow,wrist,.48f)+new V(3*side,-6,hold*18);
                Tube(shoulder,upper,28,25,Skin,22);
                Tube(upper,elbow,25,21.8f,Skin,4);
                Tube(elbow,fore,22,22.8f,Skin,6);
                Tube(fore,wrist,22.8f,15.6f,Skin,5);
                V hand=wrist+new V(0,0,7);
                Ball(hand,19.6f,Hand,7);
                V across=new V(-fingers.Y,fingers.X,0);
                for (int n=0;n<4;n++)
                {
                    float slot=n-1.5f;
                    float length=24-Math.Abs(slot)*2;
                    float spread=7.7f;
                    if (j==0) length+=_think*(n==1?7:-9);
                    V start=hand+across*(slot*7.3f)+new V(0,0,7);
                    V tip=hand+fingers*length+across*(slot*spread)+new V(0,0,10);
                    Tube(start,tip,6.1f,4.55f,Hand,2.5f);
                }
                V thumb=hand+new V(-side*18,15,14);
                Tube(hand,thumb,10,6.6f,Hand,2);
                _joints[6+3*j]=shoulder; _joints[7+3*j]=elbow; _joints[8+3*j]=wrist;
            }
        }

        private void Light()
        {
            float unit=1/_ss;
            int offset=(int)(6*_ss);
            for(int y=1;y<_rows-1;y++)
            {
                float wy=Base-(y+.5f)*unit;
                for(int i=y*_stride+1,end=i+_stride-2;i<end;i++)
                {
                    float z=_depth[i];
                    if(z<=0)continue;
                    float ao=0;
                    if(y>offset)
                        ao=Sat((_depth[i-offset*_stride]-z)*unit*.035f)*.155f;
                    if (_part[i]==Trunk)
                    {
                        if (ao>.005f)
                        {
                            int tex=_pixels[i];
                            _pixels[i]=RGB(((tex>>16)&255)*(1-ao),((tex>>8)&255)*(1-ao), (tex&255)*(1-ao));
                        }
                        continue;
                    }
                    float nx=(_depth[i-1]-_depth[i+1])*.5f;
                    float ny=(_depth[i+_stride]-_depth[i-_stride])*.5f;
                    float inv=1f/(float)Math.Sqrt(nx*nx+ny*ny+1);
                    float light=Sat(.45f+(.26f*nx+.72f*ny+.58f)*inv*.53f);
                    float level=Sat((wy-88)/222);
                    float dark=_part[i]==Hand ? .97f : _part[i]==Foot ? .81f : 0;
                    float r=198+64*light+10*level;
                    float g=111+77*light+29*level;
                    float b=20+34*light+17*level;
                    if(_part[i]==Leg)
                    {
                        float inner=Sat((wy-74)/90);
                        r-=inner*4;g-=inner*7;
                    }
                    float k=(.92f+.08f*Sat((z*unit-170)/170))*(1-ao);
                    _pixels[i]=RGB((r+(40+65*light-r)*dark)*k,(g+(25+54*light-g)*dark)*k,(b+(12+25*light-b)*dark)*k);
                }
            }
            BitmapData data=_image.LockBits(new Rectangle(0,0,_stride,_rows),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
            try { Marshal.Copy(_pixels,0,data.Scan0,_pixels.Length); }
            finally { _image.UnlockBits(data); }
        }

        public void Draw(Graphics g, CatState s)
        {
            Begin(s.Scale>1.5f ? 1f : .40f);
            float t=s.ActionTime;
            _time=t;
            bool think=s.Action==CatAction.Sit || s.Action==CatAction.Load || s.Action==CatAction.Sleep || s.Action==CatAction.LieDown;
            _think=think ? Ease(0,.33f,t) : 0;
            if(s.Action==CatAction.LieDown || s.Action==CatAction.Sleep) _think=1;
            _move=s.SpeedBlend*(1-_think);
            _run=s.RunBlend;
            _stridePhase=s.WalkPhase*.80f;
            _armBlend=Ease(.04f,.85f,_move);
            _turn=s.FrogYaw*(1-_think) - _think*.36f;
            _hipTurn=_turn-.32f*Sin(2*_turn);
            _sin=Sin(_turn); _cos=Cos(_turn);
            _pitch=_think*(-.36f+.12f*Sin(5*t));
            float step=Sin(_stridePhase)*_move;
            _sway=step*9;
            _lean=_move*_run*_sin*22+_think*(-19+5*Sin(4*t));
            _bob=Math.Abs(step)*(7+_run*12)+Sin(3*s.TotalTime)*2-8*_think;
            Legs();
            Body();
            Arms();
            Light();
            g.DrawImage(_image,new RectangleF(-Width*.085f,-Base*.17f,Width*.17f,Height*.17f));
            if (s.ShowBones)
            {
                using(Pen p=new Pen(Color.DeepPink,1))
                    for(int i=0;i<12;i++)
                        if(i%3!=0)g.DrawLine(p,_joints[i-1].X*.17f,-_joints[i-1].Y*.17f,_joints[i].X*.17f,-_joints[i].Y*.17f);
            }
        }

        public void Dispose() { if (_image!=null) _image.Dispose(); }
    }
}
