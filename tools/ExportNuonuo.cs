using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using N=CatCursorWin.Paw.NuonuoMesh;
namespace CatCursorWin.Paw
{
    internal sealed partial class Cat
    {
        static void Vertex(BinaryWriter output,V v)
        {
            output.Write((float)v.x);output.Write((float)-v.y);output.Write((float)v.z);
        }

        // Bake each closed solid into a separate atlas island. The texture is
        // attached to the mesh; no background image or camera-facing quad.
        internal void ExportNuo()
        {
            NuoRest();
            const int size=4096, ring=DoroMesh.Ring, inset=5;
            int[] map=new int[size*size];
            using(var output=new BinaryWriter(File.Create("nuonuo.bin")))
            {
                output.Write(N.Parts.Length);
                foreach(V v in new[]{neckJoint,neckJoint,hips,mounts[0],mounts[1],mounts[2],mounts[3],paws[2],paws[3]})Vertex(output,v);
                for(int k=0;k<N.Parts.Length;k++)
                {
                    var part=N.Parts[k];
                    int span=k<3?1024:512;
                    int x=k<3?k*1024:((k+3)%8)*512;
                    int y=k<3?0:((k+3)/8)*1024;
                    if(k>=5){x=(k-5)%8*512;y=1024+(k-5)/8*512;}
                    int high=k<5?1024:512;
                    output.Write((int)part.part);output.Write(part.bone);
                    output.Write(part.rows);output.Write(ring);
                    output.Write(x+inset);output.Write(y+inset);
                    output.Write(span-2*inset);output.Write(high-2*inset);
                    V[] points=new V[part.points.Length];
                    V[] normals=NuonuoArt.Normals[part];
                    Axes frame=NuoNormalFrame(part.bone);
                    for(int n=0;n<points.Length;n++)
                    {
                        points[n]=NuoPoint(part,part.points[n]);
                        Vertex(output,points[n]);
                    }
                    for(int j=0;j<high;j++)
                    {
                        double r=Ease.Limit((j-inset+.5)/(high-2*inset))*(part.rows-1);
                        int row=Math.Min(part.rows-2,(int)r);
                        double v=r-row;
                        for(int i=0;i<span;i++)
                        {
                            double f=Ease.Limit((i-inset+.5)/(span-2*inset))*ring;
                            int col=Math.Min(ring-1,(int)f);
                            double u=f-col;
                            int a=row*ring+col,b=row*ring+(col+1)%ring;
                            V at=u+v<=1 ? points[a]*(1-u-v)+points[b]*u+points[a+ring]*v :
                                points[b+ring]*(u+v-1)+points[a+ring]*(1-u)+points[b]*(1-v);
                            V n=V.Mix(V.Mix(normals[a],normals[b],u),
                                V.Mix(normals[a+ring],normals[b+ring],u),v).Unit(V.Z);
                            double light=NuoLighting(frame.Transform(n));
                            // Bake the same face and bow as in the desktop render.
                            // Hidden or glancing surfaces retain their own material.
                            var refPoint=NuonuoArt.Reference(at);
                            var id=part.part;
                            int color=NuoColor(at,id,light);
                            if(id==N.Skin || id==N.Fringe || id==N.Crown || id==N.Side)
                            {
                                int index=NuonuoArt.Texel(refPoint,id);
                                double weight=Ease.Ramp(refPoint.z,25,55);
                                if(id==N.Side)weight*=Ease.Ramp(refPoint.z,39,63)*Ease.Window(refPoint.y,80,98,144,166);
                                if(id==N.Skin)weight*=Ease.Window(refPoint.x,77,87,209,225)*Ease.Ramp(refPoint.y,197,182);
                                if(id==N.Crown)weight*=Ease.Ramp(refPoint.z,39,60);
                                weight*=Ease.Ramp(Math.Abs(frame.Transform(n).z),.11,.43);
                                color=Blend(color,NuoMaterial(at,id,light,index),weight);
                            }
                            if(id==N.Bow || id==N.Knot || id==N.Collar)
                            {
                                int sampleIndex=NuonuoArt.Texel(refPoint,id);
                                if(sampleIndex<-1)
                                {
                                    int tex=NuonuoArt.Pigment(-sampleIndex-2,p);
                                    if(((tex>>8)&255)<115)
                                        color=Blend(color,tex,Ease.Ramp(refPoint.z,39,58)*Ease.Ramp(Math.Abs(frame.Transform(n).z),.16,.61)*.70);
                                }
                            }
                            map[(j+y)*size+x+i]=color;
                        }
                    }
                }
            }
            using(var bitmap=new Bitmap(size,size,PixelFormat.Format32bppArgb))
            {
                var d=bitmap.LockBits(new Rectangle(0,0,size,size),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
                Marshal.Copy(map,0,d.Scan0,map.Length);
                bitmap.UnlockBits(d);
                bitmap.Save("nuonuo-atlas.png",ImageFormat.Png);
            }
        }
    }
}
namespace CatCursorWin
{
    internal static class ExportNuonuo
    {
        [STAThread]public static void Main(){using(var model=new Paw.Cat(1))model.ExportNuo();}
    }
}
