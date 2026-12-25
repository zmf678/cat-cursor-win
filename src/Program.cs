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

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\CatCursorWin_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new OverlayForm());
            }
        }

        private static void RenderPreviewSheet(string outputPath)
        {
            const int cols = 6;
            const int rows = 3;
            const int cellW = 152;
            const int cellH = 148;
            int width = cols * cellW + 40;
            int height = rows * cellH + 86;

            CatAction[] actions = new CatAction[]
            {
                CatAction.Walk, CatAction.LeftClick, CatAction.RightClick, CatAction.MiddleClick, CatAction.Drag, CatAction.Load,
                CatAction.Scroll, CatAction.Meow, CatAction.ShakeGently, CatAction.ShakeHard, CatAction.Sleep, CatAction.Walk
            };
            string[] labels = new string[]
            {
                "Move", "Left click", "Right click", "Middle click", "Drag", "Load",
                "Scroll", "Volume / Meow", "Shake gently", "Shake hard", "Rest", "Orange cat"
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
                    g.DrawString("Cat Cursor Win v2 - 2.5D Skeletal & Minimalist Sticker Preview", titleFont, ink, 22f, 18f);

                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;

                    // Rows 1 & 2: 12 signature poses
                    for (int i = 0; i < actions.Length; i++)
                    {
                        int r = i / cols;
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
                        s.Coat = (i == 11) ? CatCoat.Orange : CatCoat.Black;
                        s.Scale = 1.0f;
                        s.Facing = (i == 11) ? -1.0f : 1.0f;
                        s.HeadingRad = (i == 0) ? 0.55f : (i == 11 ? 2.55f : 0.25f);
                        s.SpeedBlend = (i == 0 || i == 11) ? 0.85f : 0f;
                        s.RunBlend = 0f;
                        s.Action = actions[i];
                        s.ActionTime = 0.22f;
                        s.ClickProgress = 0.36f;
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
