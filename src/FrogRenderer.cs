using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace CatCursorWin
{
    internal sealed class FrogRenderer : IDisposable
    {
        private readonly FrogRig _rig = new FrogRig();
        private const int W = 288, H = 320;
        private const float Pivot = 314f;
        private readonly Bitmap _poses = Load("FrogPoses.png");
        private Bitmap _laugh;


        private static Bitmap Load(string asset)
        {
            using (Stream stream = typeof(FrogRenderer).Assembly.GetManifestResourceStream("CatCursorWin." + asset))
            using (Bitmap source = new Bitmap(stream))
                return source.Clone(new Rectangle(0, 0, source.Width, source.Height), PixelFormat.Format32bppPArgb);
        }

        private static float Ease(float a, float b, float u)
        {
            float k = Math.Max(0, Math.Min(1, (u-a)/(b-a)));
            return k*k*(3-2*k);
        }

        internal static int FrameAt(float time)
        {
            // The reference plays its first sweep forward, then backward, then forward again.
            int frame = (int)(time*30 + .0001f);
            int index = frame <= 179 ? frame : frame < 353 ? 359-frame : frame-346;
            return Math.Max(0, Math.Min(179, index));
        }

        private void DrawLaugh(Graphics g, float seconds)
        {
            int index = FrameAt(seconds);
            if (_laugh == null) _laugh = Load("FrogLaugh.png");
            RectangleF rect = new RectangleF(index % 15 * 160, index / 15 * 208, 160, 208);
            float scale = .41f + .012f*Ease(0,.3f,seconds);
            g.DrawImage(_laugh, new RectangleF(-84*scale,-200*scale,160*scale,208*scale), rect, GraphicsUnit.Pixel);
        }

        private void Tile(Graphics g, int tile, float x, float y, float w, float h, float end)
        {
            g.DrawImage(_poses, new RectangleF(x, y, w, h),
                new RectangleF(tile%3*W, tile/3*H, W, end), GraphicsUnit.Pixel);
        }

        internal void Draw(Graphics g, CatState s)
        {
            GraphicsState saved = g.Save();
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float t=s.ActionTime, u=s.ClickProgress;
            int tile=0;
            float height=1, width=1, rise=0, lean=0, x=0;
            float dir = -s.Facing;
            if (s.Action == CatAction.Laugh)
            {
                DrawLaugh(g,t);
            }
            else if (s.Action == CatAction.Run || s.Action == CatAction.Walk || s.Action == CatAction.Idle ||
                     s.Action == CatAction.Sit || s.Action == CatAction.Load ||
                     s.Action == CatAction.Sleep || s.Action == CatAction.LieDown)
            {
                _rig.Draw(g,s);
            }
            else
            {
                float beat=(float)Math.Sin(t*11);
                float amt=Ease(0,.28f,u)*(1-Ease(.65f,1,u));
                float prep=(float)Math.Sin(Math.PI*Ease(0,.24f,u));
                switch(s.Action)
                {
                    case CatAction.LeftClick:
                        dir=-s.ClickSide;
                        if(u>.10f && u<.82f) tile=1;
                        height=1-.11f*prep-.07f*amt;
                        x=-8*amt; lean=-6*amt;
                        break;
                    case CatAction.RightClick:
                        // Hold the same double-V silhouette used by the upside-down gag.
                        tile=6;
                        dir=1;
                        break;
                    case CatAction.MiddleClick:
                        tile=u>.11f && u<.86f ? 5 : 2;
                        rise=15*(float)Math.Sin(Math.PI*Ease(.14f,.78f,u));
                        height=1-.14f*prep+.025f*amt;
                        lean=amt*7*(float)Math.Cos(u*12);
                        break;
                    case CatAction.Drag:
                        tile=1; width=1.06f; height=.88f+.04f*beat; lean=-4;
                        break;
                    case CatAction.Meow:
                        tile=5; rise=5*Math.Abs(beat); lean=6*beat;
                        break;
                    case CatAction.Scroll:
                        tile=2; height=1-.20f*s.ScrollCurl;
                        lean=(s.RollAngle*57.29578f%360)*Ease(0,.6f,s.ScrollCurl);
                        break;
                    case CatAction.ShakeHard:
                        tile=6; lean=180*Ease(0,.36f,t)*(1-Ease(1.46f,1.97f,t))+beat*6;
                        break;
                    case CatAction.ShakeGently:
                        tile=6; lean=13*(float)Math.Sin(t*24);
                        break;
                    case CatAction.WakeUp:
                        tile=2; rise=5*(float)Math.Sin(Ease(0,.34f,t)*Math.PI);
                        break;
                    default:
                        height=1+.012f*(float)Math.Sin(s.TotalTime*3.1f);
                        break;
                }
                g.ScaleTransform(dir,1);
                g.TranslateTransform(x,-rise);
                float pivot = s.Action==CatAction.Scroll || s.Action==CatAction.ShakeHard ? 39 : 8;
                g.TranslateTransform(0,-pivot);
                g.RotateTransform(lean);
                g.TranslateTransform(0,pivot);
                g.ScaleTransform(.34f*width,.34f*height);
                Tile(g,tile,-144,-Pivot,W,H,H);
            }
            g.Restore(saved);
            if (s.Action == CatAction.Load || s.Action == CatAction.Sleep)
            {
                using (Font f = new Font("Segoe UI", 10.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Brush ink = new SolidBrush(Color.FromArgb(77, 46, 24)))
                {
                    string glyph = s.Action == CatAction.Load ? "?" : "z";
                    float dx=14*dir, dy=-75+2*(float)Math.Sin(t*3);
                    g.DrawString(glyph, f, Brushes.White, dx+1, dy+1);
                    g.DrawString(glyph, f, ink, dx, dy);
                }
            }
            if (s.ShowBones)
            {
                using (Pen p=new Pen(Color.DeepPink,1))
                {
                    g.DrawLine(p,-4,0,4,0);
                    g.DrawLine(p,0,-4,0,4);
                }
            }
        }

        internal static void DrawIcon(Graphics g)
        {
            using (Bitmap atlas=Load("FrogPoses.png"))
            {
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.DrawImage(atlas,new Rectangle(0,0,32,32),new Rectangle(687,73,66,66),GraphicsUnit.Pixel);
            }
        }

        public void Dispose()
        {
            _rig.Dispose();
            _poses.Dispose();
            if(_laugh!=null) _laugh.Dispose();
        }
    }
}
