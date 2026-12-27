using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Threading;
using System.Windows.Forms;

namespace CatCursorWin
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            NativeMethods.EnablePerMonitorDpiAwareness();

            if (args != null && args.Length >= 2 && string.Equals(args[0], "--render-preview", StringComparison.OrdinalIgnoreCase))
            {
                RenderPreviewSheet(args[1]);
                return;
            }

            if (args != null && args.Length == 2 && String.Equals(args[0], "--render-doro", StringComparison.OrdinalIgnoreCase))
            {
                RenderDoroSheet(args[1]);
                return;
            }

            if (args != null && args.Length == 2 && String.Equals(args[0], "--render-doro-3d", StringComparison.OrdinalIgnoreCase))
            {
                RenderDoroModel(args[1]);
                return;
            }

            if (args != null && args.Length == 2 && String.Equals(args[0], "--render-phoebe-3d", StringComparison.OrdinalIgnoreCase))
            {
                RenderPhoebeModel(args[1]);
                return;
            }

            if (args != null && args.Length == 2 && String.Equals(args[0], "--render-nuonuo", StringComparison.OrdinalIgnoreCase))
            {
                RenderNuonuo(args[1]);
                return;
            }

            if(args!=null && args.Length==2 && args[0]=="--render-songbao-pose")
            {
                using(var model=new Paw.Cat(14))
                using(var image=new Bitmap(1300,1400))
                using(var g=Graphics.FromImage(image))
                {
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                    var pose=Paw.Posture.Stand();pose.yaw=-.75;
                    g.TranslateTransform(650,1320);g.ScaleTransform(16.65f,16.65f);
                    model.Draw(g,Paw.Cat.Songbao,pose,0);
                    image.Save(args[1],ImageFormat.Png);
                }
                return;
            }
            if(args!=null && args.Length==2 && args[0]=="--render-songbao")
            {
                SongbaoViews(args[1]);
                return;
            }

            if (NativeMethods.IsLowIntegrity())
            {
                MessageBox.Show("Windows 正在以低完整性运行此程序，可能无法接收鼠标点击或显示托盘图标。\n\n" +
                    "如果信任此程序，请将便携包重新解压到普通用户文件夹，再双击运行。无需管理员权限。",
                    "Cat Cursor Win · 启动受限", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool createdNew;
            using (EventWaitHandle showSettings = new EventWaitHandle(false, EventResetMode.AutoReset,
                "Local\\CatCursorWin_ShowSettings"))
            using (Mutex mutex = new Mutex(true, "Local\\CatCursorWin_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    showSettings.Set();
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new OverlayForm(showSettings));
            }
        }

        // Reproducible classic-view sample times from the original 1280 x 1120 pose sheet.
        private static Bitmap NewPoseCanvas()
        {
            var image = new Bitmap(1280, 1120);
            image.SetResolution(96, 96);
            return image;
        }

        private static void RenderDoroSheet(string path)
        {
            using (var renderer = new CatRenderer())
            using (var sheet = NewPoseCanvas())
            using (var g = Graphics.FromImage(sheet))
            {
                g.Clear(Color.FromArgb(246,239,247));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < DoroReference.Actions.Length; i++)
                {
                    var pose = DoroReference.Reference(DoroReference.Actions[i], i == 6 ? .19f : .55f, 1.78f);
                    pose.Scale = 2.75f;
                    if (pose.IsClicking) pose.ClickProgress = .426f;
                    renderer.RenderAt(g, 160 + i%4 * 320, 245 + i/4 * 280, pose);
                }
                sheet.Save(path, ImageFormat.Png);
            }
        }

        private static void RenderDoroModel(string path)
        {
            using (var model = new Paw.Cat(6))
            using (var image = new Bitmap(1344,612))
            using (var g = Graphics.FromImage(image))
            using (var font = new Font("Arial", 37, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.Clear(Color.White);
                int[] anchors = { 255, 704, 1127 };
                string[] captions = { "FRONT", "SIDE", "BACK" };
                for (int i=0; i<3; i++)
                {
                    var pose = Paw.Posture.Stand();
                    pose.biped = Paw.DoroPose.Rest();
                    pose.yaw = -i*Math.PI/2;
                    var save = g.Save();
                    g.TranslateTransform(anchors[i],544);
                    g.ScaleTransform(1/(float)Paw.DoroMesh.Unit,1/(float)Paw.DoroMesh.Unit);
                    model.Draw(g,Paw.Cat.Doro,pose,.1);
                    g.Restore(save);
                    float width=g.MeasureString(captions[i],font).Width;
                    g.DrawString(captions[i],font,Brushes.Black,anchors[i]-width*.5f,557);
                }
                image.Save(path,ImageFormat.Png);
            }
        }

        // Match the order of the supplied sheet: side, front, back.
        private static void RenderPhoebeModel(string path)
        {
            using (var model = new Paw.Cat(8))
            using (var sheet = new Bitmap(1332, 560))
            using (var g = Graphics.FromImage(sheet))
            {
                g.Clear(Color.White);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                double[] angles = { -Math.PI*.5, 0, Math.PI };
                for(int i=0;i<angles.Length;i++)
                {
                    var pose=Paw.Posture.Stand();
                    pose.biped=Paw.DoroPose.Rest();
                    pose.yaw=angles[i];
                    var save=g.Save();
                    g.TranslateTransform(222+444*i,540);
                    float zoom=1/(float)Paw.PhoebeMesh.Unit;
                    g.ScaleTransform(zoom,zoom);
                    model.Draw(g,Paw.Cat.Phoebe,pose,0);
                    g.Restore(save);
                }
                sheet.Save(path,ImageFormat.Png);
            }
        }

        private static void SongbaoViews(string path)
        {
            using(var model=new Paw.Cat(9))
            using(var sheet=new Bitmap(2048,552))
            using(var g=Graphics.FromImage(sheet))
            {
                g.Clear(Color.FromArgb(255,250,239));
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                double[] views={-.75,0,-Math.PI/2,Math.PI-.35};
                for(int i=0;i<4;i++)
                {
                    var pose=Paw.Posture.Stand();
                    pose.yaw=views[i];
                    var state=g.Save();
                    g.TranslateTransform(232+i*506-(i==2?42:0),501);
                    g.ScaleTransform(5.8f,5.8f);
                    model.Draw(g,Paw.Cat.Songbao,pose,.22);
                    g.Restore(state);
                }
                sheet.Save(path,ImageFormat.Png);
            }
        }

        private static void RenderNuonuo(string path)
        {
            using(var model=new Paw.Cat(7))
            using(var sheet=new Bitmap(1440,584))
            using(var g=Graphics.FromImage(sheet))
            {
                g.Clear(Color.FromArgb(253,249,246));
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                for(int i=0;i<3;i++)
                {
                    var pose=Paw.Posture.Stand();
                    pose.biped=Paw.DoroPose.Rest();
                    pose.yaw=i==0?0:i==1?-Math.PI*.5:Math.PI;
                    var state=g.Save();
                    g.TranslateTransform(240+i*480,542);
                    g.ScaleTransform(6.25f,6.25f);
                    model.Draw(g,Paw.Cat.Nuonuo,pose,0);
                    g.Restore(state);
                }
                sheet.Save(path,ImageFormat.Png);
            }
        }

        private static void RenderPreviewSheet(string outputPath)
        {
            const int cols = 6;
            const int rows = 5;
            const int cellW = 152;
            const int cellH = 148;
            int width = cols * cellW + 40;
            int height = rows * cellH + 86;

            CatAction[] actions = new CatAction[]
            {
                CatAction.Walk, CatAction.LeftClick, CatAction.RightClick, CatAction.MiddleClick, CatAction.Drag, CatAction.Load,
                CatAction.Scroll, CatAction.Meow, CatAction.ShakeGently, CatAction.ShakeHard, CatAction.Sleep, CatAction.Walk,
                CatAction.Idle, CatAction.LeftClick, CatAction.RightClick, CatAction.MiddleClick, CatAction.Sit, CatAction.Sleep,
                CatAction.Idle, CatAction.LeftClick, CatAction.RightClick, CatAction.MiddleClick, CatAction.Sit, CatAction.Laugh
            };
            string[] labels = new string[]
            {
                "Move", "Left click", "Right click", "Middle click", "Drag", "Load",
                "Scroll", "Volume / Meow", "Shake gently", "Shake hard", "Rest", "Orange cat",
                "Doro", "Doro paw", "Doro heart", "Doro jump", "Mandarin", "Doro nap",
                "Milk frog", "Kung fu", "Double V", "Bunny ears", "Thinking", "Belly laugh"
            };

            // Row 3: 360-degree tricky angles (including S, SSW, SSE, SW, SE, N) + Show bones
            float[] dirAngles = new float[] { 3.14f, 2.35f, 1.95f, 1.57f, 0.95f, -1.57f };
            string[] dirLabels = new string[] { "Walk W", "Walk SW", "Walk SSW", "Walk S (front)", "Run SSE (bones)", "Walk N (back)" };

            using (CatRenderer renderer = new CatRenderer())
            using (Bitmap bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(255, 244, 244, 246));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                using (Font titleFont = new Font("Segoe UI", 13.5f, FontStyle.Bold))
                using (Font labelFont = new Font("Segoe UI", 9.0f, FontStyle.Regular))
                using (SolidBrush ink = new SolidBrush(Color.FromArgb(255, 42, 44, 52)))
                {
                    g.DrawString("Cat Cursor Win  /  Classic companions", titleFont, ink, 22f, 18f);

                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;

                    // Signature poses, leaving row 3 for the locomotion samples.
                    for (int i = 0; i < actions.Length; i++)
                    {
                        int r = i / cols;
                        if (r >= 2) r++;
                        int c = i % cols;
                        float cx = 20f + c * cellW + cellW * 0.5f;
                        float gy = 62f + r * cellH + 102f;

                        if (i == 5 || i == 10)
                        {
                            using (SolidBrush darkCard = new SolidBrush(Color.FromArgb(255, 30, 32, 40)))
                            {
                                g.FillRectangle(darkCard, cx - 58f, gy - 84f, 116f, 96f);
                            }
                        }

                        CatState s = new CatState();
                        s.Coat = i >= 18 ? CatCoat.Frog : i >= 12 ? CatCoat.Doro : (i == 11) ? CatCoat.Orange : CatCoat.Black;
                        s.Scale = 1.0f;
                        s.Facing = i >= 11 ? -1.0f : 1.0f;
                        s.ClickSide = s.Facing;
                        s.HeadingRad = (i == 0) ? 0.55f : (i == 11 ? 2.55f : 0.25f);
                        s.SpeedBlend = (i == 0 || i == 11) ? 0.85f : 0f;
                        s.RunBlend = 0f;
                        s.Action = actions[i];
                        s.ActionTime = i == 23 ? 0.24f : i >= 12 ? 0.65f : 0.22f;
                        s.ClickProgress = 0.41f;
                        s.ScrollCurl = 1.0f;
                        s.RollVel = 16.0f;
                        s.TotalTime = 1.4f;
                        s.WalkPhase = 1.1f;
                        s.TailPhase = 0.9f;
                        s.RollAngle = 0.65f;
                        s.LookX = 0.25f;
                        s.LookY = -0.1f;
                        if (actions[i] == CatAction.Meow) s.MeowBubbleTimer = 1.0f;
                        s.Rig.BuildLocomotionPose(s.HeadingRad, s.WalkPhase, s.RunBlend, s.SpeedBlend, s.TotalTime, 1f, 1f);

                        renderer.RenderAt(g, cx, gy, s);
                        g.DrawString(labels[i], labelFont, ink, new RectangleF(cx - 68f, gy + 16f, 136f, 20f), sf);
                    }

                    // Row 3: 2.5D multi-direction locomotion & Show bones
                    for (int i = 0; i < dirAngles.Length; i++)
                    {
                        float cx = 20f + i * cellW + cellW * 0.5f;
                        float gy = 62f + 2 * cellH + 102f;

                        CatState s = new CatState();
                        s.Coat = CatCoat.Black;
                        s.Scale = 1.0f;
                        s.HeadingRad = dirAngles[i];
                        s.SpeedBlend = 1.0f;
                        s.RunBlend = (i == 3 || i == 4) ? 1.0f : 0.0f;
                        s.Action = (i == 3 || i == 4) ? CatAction.Run : CatAction.Walk;
                        s.WalkPhase = 1.4f;
                        s.TotalTime = 1.4f;
                        s.ShowBones = (i == 4);
                        s.Rig.BuildLocomotionPose(s.HeadingRad, s.WalkPhase, s.RunBlend, s.SpeedBlend, s.TotalTime, 1f, 1f);

                        renderer.RenderAt(g, cx, gy, s);
                        g.DrawString(dirLabels[i], labelFont, ink, new RectangleF(cx - 68f, gy + 16f, 136f, 20f), sf);
                    }
                }

                bmp.Save(outputPath, ImageFormat.Png);
            }
        }
    }
}
