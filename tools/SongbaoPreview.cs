using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using CatCursorWin.Paw;

namespace CatCursorWin
{
    // Optional deterministic preview produced from the same embedded meshes, timer and sound choices.
    // No desktop hook or speaker output is involved.
    internal sealed partial class PawCompanion
    {
        internal static void ExportSongbaoFilm(string path)
        {
            Directory.CreateDirectory(path);
            var state=new CatState {Coat=CatCoat.Songbao3D, SoundEnabled=false};
            var snap=new MouseSnapshot{CursorX=144,CursorY=221};
            double now=0,last=-10;
            const int fps=30;
            using(var host=new PawCompanion(57))
            using(var model=new Cat(9))
            using(var cues=new StreamWriter(Path.Combine(path,"voices.tsv")))
            using(var bmp=new Bitmap(960,960,PixelFormat.Format24bppRgb))
            using(var g=Graphics.FromImage(bmp))
            using(var bg=new LinearGradientBrush(new Rectangle(0,0,960,960),Color.FromArgb(255,249,236),Color.FromArgb(249,228,201),90f))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                for(int n=-18;n<330;n++)
                {
                    if(n==5)host.Preview(CatAction.SongFollow);
                    if(n==56)host.Preview(CatAction.Turn);
                    if(n==149)host.Preview(CatAction.Drag);
                    if(n==207)host.Preview(CatAction.Idle);
                    if(n==234)host.Preview(CatAction.SongSticker);
                    if(n==306)host.Preview(CatAction.Idle);
                    for(int j=0;j<2;j++)host.Step(state,snap,StageArea,1,now+=.5/fps,.5/fps,true,false);
                    if(n<0)continue;
                    var p=host.RenderPose;
                    model.FruitRoll=host._fruitRoll;
                    if(host._line!=null && host._lineStart>last)
                    {
                        cues.WriteLine(n.ToString(CultureInfo.InvariantCulture)+"\t"+host._line.sound);
                        last=host._lineStart;
                    }
                    double t=n/(double)fps;
                    // Keep the three-quarter angle consistent before and after the walk.
                    p.yaw=-.75+(host._turn>=0 ? Ease.Tau*Ease.Smooth(host._turn/2.90) : 0);
                    double reward=Ease.Window(n,216,237,298,324);
                    double turn=Ease.Window(n,40,67,141,165);
                    float zoom=(float)(8.15-1.66*reward-.66*turn);
                    g.ResetTransform();
                    g.FillRectangle(bg,0,0,960,960);
                    using(var fill=new SolidBrush(Color.FromArgb(133,255,255,250)))
                    {
                        for(int i=0;i<7;i++)
                        {
                            float x=i%2==0?75+i*12:903-i*11;
                            float y=(float)(125+i*115+14*Math.Sin(i+t*2));
                            float r=(float)(8+5*Math.Cos(t*3+i));
                            var pts=new PointF[8];
                            for(int j=0;j<8;j++)
                            {
                                float a=j%2==0?r:r*.32f;
                                pts[j]=new PointF(x+a*(float)Math.Cos(j*Math.PI/4),y+a*1.24f*(float)Math.Sin(j*Math.PI/4));
                            }
                            g.FillPolygon(fill,pts);
                        }
                    }
                    using(var floor=new SolidBrush(Color.FromArgb(39,183,114,67)))
                        g.FillEllipse(floor,89,735,782,135);
                    g.TranslateTransform((float)(455+22*turn-67*reward),798);
                    g.ScaleTransform(zoom,zoom);
                    model.Draw(g,Cat.Songbao,p,now);
                    bmp.Save(Path.Combine(path,n.ToString("D4")+".png"),ImageFormat.Png);
                }
            }
        }
    }
}
