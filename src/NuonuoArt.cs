using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using N=CatCursorWin.Paw.NuonuoMesh;

namespace CatCursorWin.Paw
{
    // Project the artist's front view into the bind pose once. Per-vertex
    // coordinates stay on the solid during motion. Surfaces hidden behind the
    // first layer use their own materials instead of repeating the face.
    internal static class NuonuoArt
    {
        internal const int Width=320, Height=306;
        internal const double Unit=.23, Centre=161, EyeBase=110, Floor=EyeBase+58.5/Unit;
        internal static readonly Dictionary<DoroMesh.Solid,V[]> Bind=new Dictionary<DoroMesh.Solid,V[]>();
        internal static readonly Dictionary<DoroMesh.Solid,V[]> Normals=new Dictionary<DoroMesh.Solid,V[]>();
        static readonly float[] near=new float[Width*Height];
        static readonly int[] open, closed, glance;
        static readonly int[] left=new int[Height],right=new int[Height];

        static NuonuoArt()
        {
            using(var stream=typeof(NuonuoArt).Assembly.GetManifestResourceStream("Nuonuo.gif"))
            using(var source=Image.FromStream(stream))
            {
                if(source.Width!=Width || source.Height!=Height || source.GetFrameCount(FrameDimension.Time)<42)
                    throw new InvalidDataException("Nuonuo.gif");
                open=Frame(source,0);
                glance=Frame(source,28);
                closed=Frame(source,41);
            }
            // Locate the outermost ink stroke on each scanline. The native
            // renderer draws its own silhouette, so don't wrap this stroke
            // onto the side or the rear of the solid.
            for(int row=17;row<Height;row++)
            {
                for(int col=28;col<=298;col++)
                {
                    int color=open[row*Width+col];
                    if(((color>>16)&255)+(color>>8&255)+(color&255)>315)continue;
                    if(left[row]==0)left[row]=col;
                    right[row]=col;
                }
            }
            for(int i=0;i<near.Length;i++)near[i]=-1000;
            Normals.Add(N.Toy, MakeNormals(N.Toy));
            using(var m=new Cat(1))
            {
                m.NuoRest();
                foreach(var part in N.Parts)
                {
                    var uv=new V[part.points.Length];
                    Bind.Add(part,uv);
                    Normals.Add(part,MakeNormals(part));
                    for(int i=0;i<uv.Length;i++)
                    {
                        V q=m.NuoPoint(part,part.points[i]);
                        uv[i]=Reference(q);
                    }
                    const int n=DoroMesh.Ring;
                    for(int row=0;row<part.rows-1;row++)
                        for(int i=0,j=n-1;i<n;j=i++)
                        {
                            int a=row*n+j,b=row*n+i;
                            Cover(uv[a],uv[b],uv[a+n]);
                            Cover(uv[a+n],uv[b],uv[b+n]);
                        }
                }
            }
        }

        // Average neighbouring sections on the closed rings. Using an analytic
        // tangent at the poles keeps the highlight continuous across the seam.
        static V[] MakeNormals(DoroMesh.Solid mesh)
        {
            int n=DoroMesh.Ring,last=mesh.rows-1;
            V[] pts=mesh.points, normals=new V[pts.Length];
            bool fringe=mesh.part==NuonuoMesh.Fringe;
            V vertical=fringe?V.X:V.Y*-1;
            for(int k=0;k<=last;k++)
            for(int j=0;j<n;j++)
            {
                int i=k*n+j;
                if(k==0 || k==last) {normals[i]=vertical*(k==0?-1:1);continue;}
                V along=(pts[i+n]-pts[i]).Unit(vertical)+(pts[i]-pts[i-n]).Unit(vertical);
                V tangent=pts[k*n+(j+1)%n]-pts[k*n+(j+n-1)%n];
                V normal=along.Cross(tangent).Unit(vertical);
                V outward=pts[i]-pts[k*n+(j+n/2)%n];
                if(normal.Dot(outward)<0)normal=normal*-1;
                normals[i]=normal;
            }
            // Use softer transitions for the broad cap and the long curls.
            bool hair=mesh.part>=NuonuoMesh.Crown && mesh.part<=NuonuoMesh.CurlB;
            for(int pass=0;pass<(hair?3:1);pass++)
            {
                V[] copy=(V[])normals.Clone();
                for(int k=1;k<last;k++)
                for(int j=0;j<n;j++)
                {
                    int i=k*n+j;
                    V neighbours=copy[i-n]+copy[i+n]+copy[k*n+(j+1)%n]+copy[k*n+(j+n-1)%n];
                    normals[i]=(copy[i]*4+neighbours).Unit(copy[i]);
                }
            }
            return normals;
        }

        internal static V Reference(V q)
        {
            return new V(Centre+q.x/Unit,Floor+q.y/Unit,q.z/Unit);
        }

        static int[] Frame(Image source,int frame)
        {
            source.SelectActiveFrame(FrameDimension.Time,frame);
            using(var image=new Bitmap(Width,Height,PixelFormat.Format32bppArgb))
            {
                using(Graphics g=Graphics.FromImage(image))g.DrawImageUnscaled(source,0,0);
                var data=image.LockBits(new Rectangle(0,0,Width,Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                int[] color=new int[Width*Height];
                Marshal.Copy(data.Scan0,color,0,color.Length);
                image.UnlockBits(data);
                return color;
            }
        }

        static void Cover(V a,V b,V c)
        {
            V ab=b-a,ac=c-a;
            double area=ab.x*ac.y-ab.y*ac.x;
            if(Math.Abs(area)<1e-8)return;
            int l=Math.Max(0,(int)Math.Ceiling(Math.Min(a.x,Math.Min(b.x,c.x))));
            int r=Math.Min(Width-1,(int)Math.Floor(Math.Max(a.x,Math.Max(b.x,c.x))));
            int top=Math.Max(0,(int)Math.Ceiling(Math.Min(a.y,Math.Min(b.y,c.y))));
            int bottom=Math.Min(Height-1,(int)Math.Floor(Math.Max(a.y,Math.Max(b.y,c.y))));
            for(int y=top;y<=bottom;y++)for(int x=l;x<=r;x++)
            {
                double s=((x-a.x)*ac.y-(y-a.y)*ac.x)/area;
                double t=((y-a.y)*ab.x-(x-a.x)*ab.y)/area;
                if(s<-.0001||t<-.0001||s+t>1.0001)continue;
                int k=y*Width+x;
                near[k]=Math.Max(near[k],(float)(a.z+ab.z*s+ac.z*t));
            }
        }

        internal static bool InsideContour(int x,int y)
        {
            return y>=22 && y<Height && x>left[y]+5 && x<right[y]-5;
        }

        internal static int Texel(V q,int id)
        {
            int x=(int)(q.x+.5),y=(int)(q.y+.5);
            if(x<0||x>=Width||y<0||y>=Height)return -1;
            int i=y*Width+x;
            // Keep the captured artwork on the front of the appropriate
            // material. The curls, underside and hidden sides have no decal.
            if(id>=N.Crown && id<=N.CurlB && !InsideContour(x,y))return -1;
            if(id==N.Skin && q.z>49 && x>81 && x<213 && y<191)return i;
            if(id==N.Fringe && q.z>52 && x>76 && x<225)return i;
            if(id==N.Crown && q.z>54 && y>=23 && y<131 && x>78 && x<223)return i;
            if(id>=N.Tight || near[i]<-500 || q.z<near[i]-13)return -1;
            if(x<=left[y]+3 || x>=right[y]-3 || y<22)return -1;
            int c=open[i],r=c>>16&255,g=c>>8&255,b=c&255;
            // Ignore background colours beyond the hand-drawn outer ink.
            if((r>151 && r>g+15 && b<202 && g>106) || y<65 && (r>208 || b>213))
                return -1;
            return -i-2;
        }

        internal static int Pigment(int i,Posture pose)
        {
            int x=i%Width,y=i/Width;
            if(y>=86 && y<190 && x>=76 && x<=230)
            {
                double sad=pose.tears;
                if(y>=161 && y<189 && x>128 && x<170 && (pose.mouth>.12 || sad>.1))
                {
                    double dx=x-149,dy=y-174;
                    if(sad>.1 && Math.Abs(dx)<15*sad && Math.Abs(dy-1.3*Math.Cos(dx*.46))<1.15)
                        return RGB(0x351923);
                    double r=dx*dx/(29+39*pose.mouth+49*sad)+dy*dy/(3+46*pose.mouth);
                    if(pose.mouth>.1 && r<1)return r>.60?RGB(0x41232d):RGB(0xea939e);
                    return RGB(0xfcf2ed);
                }
                if(sad>.02 || pose.dizzy>.23)
                {
                    bool left=x<146;
                    double dx=(x-(left?100:188))*(left?-1:1),dy=y-146;
                    if(pose.dizzy>.23 && dx*dx+dy*dy<220)
                        return Math.Cos(Math.Atan2(dy,dx)+.87*Math.Sqrt(dx*dx+dy*dy)+pose.phase*12)>.1?
                            RGB(0x472536):RGB(0xe5b5cc);
                    if(sad>.02)
                    {
                        double tx=(dx-12)/(9.5*sad),ty=(dy-13)/(7.8*sad);
                        double z=tx*tx+ty*ty;
                        if(z<1)
                        {
                            if((tx-.28)*(tx-.28)+(ty+.4)*(ty+.4)<.12)return RGB(0xffffff);
                            if(z>.74)return RGB(0x789aab);
                            return ty<-.1?RGB(0xc5e6ed):RGB(0x9bc7d6);
                        }
                        if((dx-2)*(dx-2)/34+(dy+4)*(dy+4)/11<sad ||
                            (dx+6)*(dx+6)+(dy-1)*(dy-1)<5*sad)return RGB(0xffffff);
                        if(y>=86 && y<109 && ((x>85&&x<129)||(x>168&&x<222)))
                        {
                            double brow=95+.003*dx*dx-sad*.24*dx;
                            if(Math.Abs(y-brow)<1.15)return RGB(0x35242b);
                            if(x>119&&x<127||x>165&&x<170)return open[i];
                            return RGB(0xb3cac9);
                        }
                    }
                }
                if(y>=112 && y<166 && sad<.03)
                {
                    if(pose.open<.36 || pose.happy>.48)return closed[i];
                    if(pose.gazeX<-.62)return glance[i];
                }
            }
            return open[i];
        }
        static int RGB(int x){return x|unchecked((int)0xff000000);}
    }
}
