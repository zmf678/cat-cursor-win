using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using CatCursorWin.Paw;
namespace CatCursorWin.Paw {
internal sealed partial class Cat
{
    internal void ExportModel()
    {
        p=Posture.Stand();p.biped=DoroPose.Rest();
        coat=Doro; SolveDoro(); Palette();
        using (var writer = new BinaryWriter(File.Create("mesh261.bin")))
        {
            writer.Write(DoroMesh.Parts.Length);
            foreach(var group in DoroMesh.Parts)
            {
                writer.Write((int)group.part);writer.Write(group.rows);writer.Write(DoroMesh.Ring);
                foreach(V point in group.points) Write(writer,point+new V(0,59.3,0));
            }
            for(int j=0;j<4;j++) {Write(writer,mounts[j]);Write(writer,knees[j]);Write(writer,paws[j]);}
        }
        const int Width=2048,Height=2048,Tile=384,Inset=6;
        var argb=new int[Width*Height];int index=0;
        foreach(var group in DoroMesh.Parts)
        {
            int y0=index/5*Tile,x0=index%5*Tile;
            for(int row=0;row<Tile;row++) {
                double v=Ease.Limit((row-Inset+.5)/(Tile-2*Inset))*(group.rows-1);
                int r0=Math.Min(group.rows-2,(int)v);
                for(int col=0;col<Tile;col++) {
                    double u=Ease.Limit((col-Inset+.5)/(Tile-2*Inset))*DoroMesh.Ring;
                    int c=Math.Min(DoroMesh.Ring-1,(int)u);
                    int a=r0*DoroMesh.Ring+c;
                    int b=r0*DoroMesh.Ring+(c+1)%DoroMesh.Ring;
                    V pt=V.Mix(V.Mix(group.points[a],group.points[b],u-c),
                        V.Mix(group.points[a+DoroMesh.Ring],group.points[b+DoroMesh.Ring],u-c),v-r0);
                    V pos=head+face.Transform(pt);
                    int color=DoroPigment(w*40+60,pos.x,pos.y,pos.z,group.part,0);
                    if(group.part==DoroMesh.Flower)
                    {
                        double angle=Math.Atan2(pt.x/DoroMesh.Unit-116,pt.z/DoroMesh.Unit+50);
                        double tex=Math.Sin(angle-.86);
                        double vy=(83-pt.y/DoroMesh.Unit)/52;
                        color=Math.Cos(angle-.86)>-.26?Sample(755+tex*41,115+vy*40):RGB(0xf4a6bc);
                    }
                    argb[(y0+row)*Width+x0+col]=color;
                }
            }
            index++;
        }
        using(var bitmap=new Bitmap(Width,Height,PixelFormat.Format32bppArgb)){
            var data=bitmap.LockBits(new Rectangle(0,0,Width,Height),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
            Marshal.Copy(argb,0,data.Scan0,argb.Length);bitmap.UnlockBits(data);
            bitmap.Save("map261.png",ImageFormat.Png);
        }
    }
    static void Write(BinaryWriter writer,V pt){writer.Write(pt.x);writer.Write(pt.y);writer.Write(pt.z);}
}}
namespace CatCursorWin{
internal class ExportDoro{
    public static void Main(){
        using(var model=new Cat(2))model.ExportModel();
    }
}}
