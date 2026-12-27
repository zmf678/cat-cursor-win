using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using CatCursorWin.Paw;

namespace CatCursorWin
{
    // Standalone replay of two wheel detents, using the settings-panel camera.
    internal static class RollPreview
    {
        [STAThread]
        static void Main(string[] args)
        {
            Directory.CreateDirectory(args[0]);
            using(var host=new PawCompanion(608))
            using(var model=new Cat(8))
            using(var bmp=new Bitmap(864,864,PixelFormat.Format24bppRgb))
            using(var g=Graphics.FromImage(bmp))
            using(var wall=new LinearGradientBrush(new Rectangle(0,0,864,864),
                Color.FromArgb(255,250,237),Color.FromArgb(247,226,197),90f))
            using(var carpet=new SolidBrush(Color.FromArgb(244,212,178)))
            using(var seam=new Pen(Color.FromArgb(255,242,206),2))
            {
                seam.DashPattern=new float[]{3,4};
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                var s=new CatState {Coat=CatCoat.Songbao3D, SoundEnabled=false};
                var input=new MouseSnapshot {CursorX=144, CursorY=220};
                for(int i=-40;i<210;i++)
                {
                    input.ScrollDelta=i==21?120:i==116?-120:0;
                    host.Step(s,input,PawCompanion.StageArea,1,(i+41)/60.0,1.0/60,true,false);
                    if(i<0)continue;
                    g.ResetTransform();
                    g.FillRectangle(wall,0,0,864,864);
                    g.FillEllipse(carpet,87,674,690,116);
                    g.DrawEllipse(seam,103,681,658,102);
                    g.TranslateTransform(432,725);
                    g.ScaleTransform(7.03f,7.03f);
                    model.Draw(g,s.FurIndex,host.RenderPose,(i+41)/60.0);
                    bmp.Save(Path.Combine(args[0],i.ToString("D4")+".png"),ImageFormat.Png);
                }
            }
        }
    }
}
