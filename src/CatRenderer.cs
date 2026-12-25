using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace CatCursorWin
{
    internal sealed class CatRenderer : IDisposable
    {
        public const int CanvasSize = 220;
        private const float StickerStroke = 2.8f;

        // Refined minimalist palette
        private static readonly Color BlackInk = Color.FromArgb(255, 16, 16, 19);
        private static readonly Color BlackSwirl = Color.FromArgb(95, 58, 60, 72);
        private static readonly Color BlackEyeRing = Color.FromArgb(255, 246, 214, 118);
        private static readonly Color BlackEyeFill = Color.FromArgb(255, 16, 16, 20);

        private static readonly Color OrangeFur = Color.FromArgb(255, 242, 152, 54);
        private static readonly Color OrangeStripe = Color.FromArgb(255, 204, 96, 24);
        private static readonly Color OrangeCream = Color.FromArgb(255, 255, 241, 214);
        private static readonly Color OrangeEye = Color.FromArgb(255, 34, 28, 24);
        private static readonly Color SubtlePink = Color.FromArgb(255, 238, 138, 148);

        // Cached GDI+ resources (eliminates per-frame allocations & GC micro-stutters at 120fps)
        private readonly Pen _whiteStickerPen;
        private readonly SolidBrush _blackBrush;
        private readonly SolidBrush _orangeBrush;
        private readonly SolidBrush _orangeCreamBrush;
        private readonly Pen _orangeStripePen;
        private readonly Pen _orangeStripeThinPen;
        private readonly Pen _blackSwirlPen;
        private readonly Pen _shakeLinePen;
        private readonly Pen _bonePen;
        private readonly SolidBrush _jointBrush;
        private readonly Font _sleepFont;
        private readonly Font _meowFont;
        private readonly StringFormat _centerNoClip;

        public CatRenderer()
        {
            _whiteStickerPen = new Pen(Color.White, StickerStroke * 2f);
            _whiteStickerPen.LineJoin = LineJoin.Round;
            _whiteStickerPen.StartCap = LineCap.Round;
            _whiteStickerPen.EndCap = LineCap.Round;

            _blackBrush = new SolidBrush(BlackInk);
            _orangeBrush = new SolidBrush(OrangeFur);
            _orangeCreamBrush = new SolidBrush(OrangeCream);

            _orangeStripePen = new Pen(OrangeStripe, 2.2f);
            _orangeStripePen.StartCap = LineCap.Round;
            _orangeStripePen.EndCap = LineCap.Round;

            _orangeStripeThinPen = new Pen(OrangeStripe, 1.55f);
            _orangeStripeThinPen.StartCap = LineCap.Round;
            _orangeStripeThinPen.EndCap = LineCap.Round;

            _blackSwirlPen = new Pen(BlackSwirl, 1.7f);
            _blackSwirlPen.StartCap = LineCap.Round;
            _blackSwirlPen.EndCap = LineCap.Round;

            _shakeLinePen = new Pen(Color.FromArgb(170, 95, 98, 108), 1.45f);
            _shakeLinePen.StartCap = LineCap.Round;
            _shakeLinePen.EndCap = LineCap.Round;

            _bonePen = new Pen(Color.FromArgb(215, 0, 210, 255), 1.35f);
            _jointBrush = new SolidBrush(Color.FromArgb(230, 255, 92, 118));

            _sleepFont = new Font("Segoe UI", 7.8f, FontStyle.Bold);
            _meowFont = new Font("Segoe UI", 6.0f, FontStyle.Bold);
            _centerNoClip = new StringFormat(StringFormatFlags.NoClip | StringFormatFlags.NoWrap);
            _centerNoClip.Alignment = StringAlignment.Center;
            _centerNoClip.LineAlignment = StringAlignment.Center;
        }

        public void Render(Bitmap target, CatState state)
        {
            using (Graphics g = Graphics.FromImage(target))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                RenderAt(g, CanvasSize * 0.5f, CanvasSize * 0.70f, state);
            }
        }

        public void RenderAt(Graphics g, float cx, float groundY, CatState state)
        {
            GraphicsState saved = g.Save();
            try
            {
                g.TranslateTransform(cx, groundY);
                g.ScaleTransform(state.Scale, state.Scale);

                DrawSoftGroundShadow(g, state);

                switch (state.Action)
                {
                    case CatAction.Sleep:
                        DrawSleekSleepCat(g, state, false);
                        break;
                    case CatAction.LieDown:
                        DrawSleekSleepCat(g, state, true);
                        break;
                    case CatAction.Scroll:
                        DrawScrollFurball(g, state);
                        break;
                    case CatAction.ShakeHard:
                        DrawShakeHardFlop(g, state);
                        break;
                    case CatAction.ShakeGently:
                        DrawShakeGentlyCat(g, state);
                        break;
                    case CatAction.Sit:
                    case CatAction.Load:
                        DrawSleekSittingCat(g, state, state.Action == CatAction.Load);
                        break;
                    case CatAction.LeftClick:
                        DrawClickPawCat(g, state, true, false);
                        break;
                    case CatAction.RightClick:
                        DrawClickPawCat(g, state, false, true);
                        break;
                    case CatAction.MiddleClick:
                        DrawClickPawCat(g, state, true, true);
                        break;
                    case CatAction.Drag:
                        DrawDragPounceCat(g, state);
                        break;
                    case CatAction.WakeUp:
                        DrawWakeStretchCat(g, state);
                        break;
                    case CatAction.Meow:
                        DrawVolumeMeowCat(g, state);
                        break;
                    default:
                        DrawRiggedLocomotionCat(g, state);
                        break;
                }

                if (state.Action == CatAction.Sleep)
                {
                    DrawMinimalSleepZ(g, state.TotalTime);
                }

                if (state.MeowBubbleTimer > 0f || state.Action == CatAction.Meow)
                {
                    float alpha = state.Action == CatAction.Meow ? 1f : Math.Min(1f, state.MeowBubbleTimer * 2.5f);
                    DrawMinimalMeowBubble(g, alpha, state.TotalTime);
                }

                if (state.ShowBones)
                {
                    DrawDebugBones(g, state);
                }
            }
            finally
            {
                g.Restore(saved);
            }
        }

        private SolidBrush CoatBrush(CatCoat coat)
        {
            return coat == CatCoat.Orange ? _orangeBrush : _blackBrush;
        }

        private void DrawSoftGroundShadow(Graphics g, CatState state)
        {
            float w = 44f;
            float h = 10f;
            float yOff = 2.5f;

            if (state.Action == CatAction.Sleep || state.Action == CatAction.LieDown)
            {
                w = 48f;
                h = 11f;
            }
            else if (state.Action == CatAction.ShakeHard)
            {
                w = 56f;
                h = 10f;
            }
            else if (state.Action == CatAction.Scroll)
            {
                float curl = state.ScrollCurl;
                float rollHop = Math.Abs((float)Math.Sin(state.RollAngle * 0.5f)) * 2.5f * curl;
                w = 34f - curl * 6f - rollHop * 0.8f;
                h = 8.5f - rollHop * 0.25f;
            }
            else if (state.Action == CatAction.LeftClick || state.Action == CatAction.RightClick || state.Action == CatAction.MiddleClick)
            {
                float u = state.ClickProgress;
                float hop = (u > 0.12f && u < 0.72f) ? (float)Math.Sin(((u - 0.12f) / 0.60f) * Math.PI) : 0f;
                float scaleHop = state.Action == CatAction.MiddleClick ? 9f : 5f;
                w = 35f - hop * scaleHop * 0.6f;
                h = 9.2f - hop * 1.4f;
            }
            else if (state.Action == CatAction.Sit || state.Action == CatAction.Load ||
                     state.Action == CatAction.ShakeGently || state.Action == CatAction.Meow)
            {
                w = 34f;
                h = 9f;
            }
            else if (state.Action == CatAction.Run)
            {
                float hop = Math.Max(0f, (float)Math.Sin(state.WalkPhase - 0.35f));
                w = 46f - hop * 8f;
                h = 9.5f - hop * 2f;
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(-w * 0.5f, yOff - h * 0.5f, w, h);
                using (PathGradientBrush pgb = new PathGradientBrush(path))
                {
                    pgb.CenterColor = Color.FromArgb(44, 0, 0, 0);
                    pgb.SurroundColors = new Color[] { Color.FromArgb(0, 0, 0, 0) };
                    g.FillPath(pgb, path);
                }
            }
        }

        // ==================== GEOMETRY PRIMITIVES ====================
        private static PointF Lerp(PointF a, PointF b, float t)
        {
            return new PointF(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Math.Max(0f, Math.Min(1f, (x - edge0) / (edge1 - edge0)));
            return t * t * (3f - 2f * t);
        }

        private static GraphicsPath CreateTaperedRibbon(PointF[] pts, float[] radii)
        {
            List<PointF> samples = new List<PointF>(24);
            List<float> sampleR = new List<float>(24);

            if (pts.Length == 2)
            {
                const int steps = 5;
                for (int i = 0; i <= steps; i++)
                {
                    float t = (float)i / steps;
                    samples.Add(Lerp(pts[0], pts[1], t));
                    sampleR.Add(radii[0] + (radii[1] - radii[0]) * t);
                }
            }
            else
            {
                const int sub = 4;
                for (int i = 0; i < pts.Length - 1; i++)
                {
                    PointF p0 = i > 0 ? pts[i - 1] : pts[i];
                    PointF p1 = pts[i];
                    PointF p2 = pts[i + 1];
                    PointF p3 = i + 2 < pts.Length ? pts[i + 2] : pts[i + 1];
                    float r1 = radii[i];
                    float r2 = radii[i + 1];

                    for (int j = 0; j < sub; j++)
                    {
                        float t = (float)j / sub;
                        float t2 = t * t;
                        float t3 = t2 * t;
                        float x = 0.5f * ((2f * p1.X) + (-p0.X + p2.X) * t + (2f * p0.X - 5f * p1.X + 4f * p2.X - p3.X) * t2 + (-p0.X + 3f * p1.X - 3f * p2.X + p3.X) * t3);
                        float y = 0.5f * ((2f * p1.Y) + (-p0.Y + p2.Y) * t + (2f * p0.Y - 5f * p1.Y + 4f * p2.Y - p3.Y) * t2 + (-p0.Y + 3f * p1.Y - 3f * p2.Y + p3.Y) * t3);
                        samples.Add(new PointF(x, y));
                        sampleR.Add(r1 + (r2 - r1) * t);
                    }
                }
                samples.Add(pts[pts.Length - 1]);
                sampleR.Add(radii[radii.Length - 1]);
            }

            int n = samples.Count;
            List<PointF> leftSide = new List<PointF>(n);
            List<PointF> rightSide = new List<PointF>(n);

            for (int i = 0; i < n; i++)
            {
                PointF prev = i > 0 ? samples[i - 1] : samples[i];
                PointF next = i < n - 1 ? samples[i + 1] : samples[i];
                float dx = next.X - prev.X;
                float dy = next.Y - prev.Y;
                float len = (float)Math.Sqrt(dx * dx + dy * dy);
                if (len < 0.0001f)
                {
                    dx = 1f; dy = 0f; len = 1f;
                }
                float nx = -dy / len;
                float ny = dx / len;
                float r = sampleR[i];
                leftSide.Add(new PointF(samples[i].X + nx * r, samples[i].Y + ny * r));
                rightSide.Add(new PointF(samples[i].X - nx * r, samples[i].Y - ny * r));
            }

            List<PointF> poly = new List<PointF>(n * 2 + 14);
            for (int i = 0; i < n; i++) poly.Add(leftSide[i]);

            {
                PointF pn = samples[n - 1];
                PointF pn1 = samples[n - 2];
                float tangAng = (float)Math.Atan2(pn.Y - pn1.Y, pn.X - pn1.X);
                float rn = sampleR[n - 1];
                for (int k = 1; k <= 4; k++)
                {
                    float a = tangAng + (float)(Math.PI * 0.5) - (k / 5f) * (float)Math.PI;
                    poly.Add(new PointF(pn.X + (float)Math.Cos(a) * rn, pn.Y + (float)Math.Sin(a) * rn));
                }
            }

            for (int i = n - 1; i >= 0; i--) poly.Add(rightSide[i]);

            {
                PointF p0 = samples[0];
                PointF p1 = samples[1];
                float tangAng = (float)Math.Atan2(p1.Y - p0.Y, p1.X - p0.X);
                float r0 = sampleR[0];
                for (int k = 1; k <= 4; k++)
                {
                    float a = tangAng - (float)(Math.PI * 0.5) - (k / 5f) * (float)Math.PI;
                    poly.Add(new PointF(p0.X + (float)Math.Cos(a) * r0, p0.Y + (float)Math.Sin(a) * r0));
                }
            }

            GraphicsPath path = new GraphicsPath(FillMode.Winding);
            path.AddPolygon(poly.ToArray());
            return path;
        }

        private static GraphicsPath CreateSmoothEar(PointF a, PointF tip, PointF b)
        {
            GraphicsPath p = new GraphicsPath(FillMode.Winding);
            PointF c1 = new PointF((a.X + tip.X) * 0.5f, (a.Y + tip.Y) * 0.5f);
            PointF c2 = new PointF((b.X + tip.X) * 0.5f, (b.Y + tip.Y) * 0.5f);
            p.AddBezier(a, c1, tip, tip);
            p.AddBezier(tip, tip, c2, b);
            p.CloseFigure();
            return p;
        }

        private void PaintWhiteOutline(Graphics g, GraphicsPath path)
        {
            g.DrawPath(_whiteStickerPen, path);
            g.FillPath(Brushes.White, path);
        }

        // ==================== 1. 2.5D 360-DEGREE SKELETAL LOCOMOTION ====================
        private void DrawRiggedLocomotionCat(Graphics g, CatState state)
        {
            CatRig rig = state.Rig;
            PointF[] spinePts = new PointF[] { rig.Pelvis, rig.Waist, rig.Chest, rig.Neck };
            float frontBoost = Math.Abs((float)Math.Sin(state.HeadingRad)) * 2.1f;
            float[] spineRadii = new float[] { 8.4f + frontBoost, 7.6f + frontBoost * 0.8f, 8.2f + frontBoost, 5.6f };
            float[] tailRadii = new float[] { 3.6f, 3.1f, 2.7f, 2.4f, 2.1f, 1.7f };

            using (GraphicsPath torsoPath = CreateTaperedRibbon(spinePts, spineRadii))
            using (GraphicsPath tailPath = CreateTaperedRibbon(rig.Tail, tailRadii))
            using (GraphicsPath earL = CreateSmoothEar(rig.LeftEarBaseA, rig.LeftEarTip, rig.LeftEarBaseB))
            using (GraphicsPath earR = CreateSmoothEar(rig.RightEarBaseA, rig.RightEarTip, rig.RightEarBaseB))
            using (GraphicsPath headPath = new GraphicsPath())
            {
                headPath.AddEllipse(
                    rig.Head.X - rig.HeadRadiusX,
                    rig.Head.Y - rig.HeadRadiusY,
                    rig.HeadRadiusX * 2f,
                    rig.HeadRadiusY * 2f);

                GraphicsPath[] legPaths = new GraphicsPath[4];
                for (int i = 0; i < 4; i++)
                {
                    CatRig.Leg2D lg = rig.Legs[i];
                    legPaths[i] = CreateTaperedRibbon(
                        new PointF[] { lg.Hip, lg.Knee, lg.Paw },
                        new float[] { lg.BaseWidth * 0.5f, (lg.BaseWidth + lg.TipWidth) * 0.26f, lg.TipWidth * 0.5f });
                }

                try
                {
                    // PASS 1: Unified thin white sticker contour
                    PaintWhiteOutline(g, tailPath);
                    for (int i = 0; i < 4; i++) PaintWhiteOutline(g, legPaths[i]);
                    PaintWhiteOutline(g, torsoPath);
                    PaintWhiteOutline(g, earL);
                    PaintWhiteOutline(g, earR);
                    PaintWhiteOutline(g, headPath);

                    // PASS 2: Depth-sorted coat fill
                    SolidBrush bodyBrush = CoatBrush(state.Coat);
                    bool tailBehind = rig.TailDepth < rig.BodyDepth;
                    if (tailBehind) g.FillPath(bodyBrush, tailPath);

                    for (int i = 0; i < 4; i++)
                    {
                        if (rig.Legs[i].Depth < rig.BodyDepth) g.FillPath(bodyBrush, legPaths[i]);
                    }

                    g.FillPath(bodyBrush, torsoPath);

                    for (int i = 0; i < 4; i++)
                    {
                        if (rig.Legs[i].Depth >= rig.BodyDepth) g.FillPath(bodyBrush, legPaths[i]);
                    }

                    if (!tailBehind) g.FillPath(bodyBrush, tailPath);

                    if (state.Coat == CatCoat.Orange)
                    {
                        DrawRiggedOrangeMarkings(g, rig, torsoPath, tailPath);
                    }

                    g.FillPath(bodyBrush, earL);
                    g.FillPath(bodyBrush, earR);
                    g.FillPath(bodyBrush, headPath);

                    if (state.Coat == CatCoat.Orange)
                    {
                        DrawMinimalForeheadStripes(g, rig.Head.X, rig.Head.Y - rig.HeadRadiusY + 2.5f);
                    }

                    // PASS 3: Expressive eyes
                    if (rig.FaceVisibility > 0.08f)
                    {
                        float ex = rig.Head.X + (rig.FaceCenter.X - rig.Head.X) * 0.45f;
                        float ey = rig.Head.Y + (rig.FaceCenter.Y - rig.Head.Y) * 0.35f + 0.5f;
                        float eyeSpan = 4.6f * (0.62f + 0.38f * (1f - Math.Abs(rig.FaceSideShift) * 0.55f));
                        DrawSignatureEyes(g, state.Coat, ex, ey, eyeSpan, state.LookX, state.LookY, state.IsBlinking, false, false, false, rig.FaceVisibility);
                    }
                }
                finally
                {
                    for (int i = 0; i < 4; i++) legPaths[i].Dispose();
                }
            }
        }

        // ==================== 2. SLEEK SITTING & LOAD ====================
        private void DrawSleekSittingCat(Graphics g, CatState state, bool isLoading)
        {
            GraphicsState st = g.Save();
            float settle = SmoothStep(0f, 0.25f, state.ActionTime);
            float breath = (float)Math.Sin(state.TotalTime * 2.4f) * 0.7f;
            float crouchY = (1f - settle) * 2.5f;
            g.ScaleTransform(state.SquashX, state.SquashY);
            g.TranslateTransform(0f, crouchY);

            PointF[] bodyPts = new PointF[]
            {
                new PointF(0f, -6.5f),
                new PointF(0f, -14f + breath * 0.4f),
                new PointF(0f, -22f + breath * 0.7f),
                new PointF(0f, -28f + breath)
            };
            float[] bodyR = new float[] { 12.2f, 11.0f, 8.6f, 6.2f };

            float headY = -35.5f + breath * 0.8f;
            float tailWag = (float)Math.Sin(state.TailPhase) * 3.5f;
            PointF[] tailPts = new PointF[]
            {
                new PointF(9f, -5f),
                new PointF(18f, -6f + tailWag * 0.2f),
                new PointF(21.5f, -13.5f + tailWag * 0.5f),
                new PointF(18.5f + tailWag * 0.4f, -22f),
                new PointF(14f + tailWag * 0.5f, -26.5f)
            };
            float[] tailR = new float[] { 3.3f, 2.9f, 2.5f, 2.2f, 1.7f };

            using (GraphicsPath bodyPath = CreateTaperedRibbon(bodyPts, bodyR))
            using (GraphicsPath tailPath = CreateTaperedRibbon(tailPts, tailR))
            using (GraphicsPath pawL = CreateTaperedRibbon(new PointF[] { new PointF(-5.5f, -12f), new PointF(-6.2f, -2.2f) }, new float[] { 3.3f, 2.8f }))
            using (GraphicsPath pawR = CreateTaperedRibbon(new PointF[] { new PointF(5.5f, -12f), new PointF(6.2f, -2.2f) }, new float[] { 3.3f, 2.8f }))
            using (GraphicsPath earL = CreateSmoothEar(new PointF(-10.5f, headY - 2.5f), new PointF(-11.2f, headY - 17.5f), new PointF(-2.0f, headY - 9.0f)))
            using (GraphicsPath earR = CreateSmoothEar(new PointF(2.0f, headY - 9.0f), new PointF(11.2f, headY - 17.5f), new PointF(10.5f, headY - 2.5f)))
            using (GraphicsPath headPath = new GraphicsPath())
            {
                headPath.AddEllipse(-11.8f, headY - 9.8f, 23.6f, 19.6f);

                PaintWhiteOutline(g, tailPath);
                PaintWhiteOutline(g, bodyPath);
                PaintWhiteOutline(g, pawL);
                PaintWhiteOutline(g, pawR);
                PaintWhiteOutline(g, earL);
                PaintWhiteOutline(g, earR);
                PaintWhiteOutline(g, headPath);

                SolidBrush bb = CoatBrush(state.Coat);
                g.FillPath(bb, tailPath);
                g.FillPath(bb, bodyPath);
                if (state.Coat == CatCoat.Orange)
                {
                    g.FillEllipse(_orangeCreamBrush, -6.5f, -24f + breath * 0.5f, 13f, 18f);
                    DrawSittingOrangeStripes(g, breath);
                }
                g.FillPath(bb, pawL);
                g.FillPath(bb, pawR);
                g.FillPath(bb, earL);
                g.FillPath(bb, earR);
                g.FillPath(bb, headPath);
                if (state.Coat == CatCoat.Orange)
                {
                    DrawMinimalForeheadStripes(g, 0f, headY - 8.0f);
                }
            }

            if (isLoading)
            {
                DrawLoadingEyeSpinners(g, state.Coat, 0f, headY + 0.5f, 4.9f, state.TotalTime);
            }
            else
            {
                DrawSignatureEyes(g, state.Coat, 0f, headY + 0.5f, 4.9f, state.LookX, state.LookY, state.IsBlinking, false, false, false, 1f);
            }

            g.Restore(st);
        }

        // ==================== 3. FLUID MULTI-PHASE CLICK PAW ANIMATIONS ====================
        private void DrawClickPawCat(Graphics g, CatState state, bool leftPaw, bool rightPaw)
        {
            GraphicsState st = g.Save();
            float u = state.ClickProgress; // 0.0 -> 1.0

            // Stage 1 (0.00..0.16): clear anticipation crouch down
            // Stage 2 (0.16..0.64): spring hop + big expressive paw swat / wave arc + click ripple
            // Stage 3 (0.64..1.00): soft landing squash rebound & smooth settle
            float dip = u < 0.16f
                ? (float)Math.Sin((u / 0.16f) * Math.PI * 0.5f)
                : (1f - SmoothStep(0.16f, 0.26f, u));
            float hopArc = (u > 0.12f && u < 0.72f)
                ? (float)Math.Sin(((u - 0.12f) / 0.60f) * Math.PI)
                : 0f;
            float landRebound = (u > 0.68f && u < 0.92f)
                ? (float)Math.Sin(((u - 0.68f) / 0.24f) * Math.PI)
                : 0f;

            float hopPeak = (leftPaw && rightPaw) ? 14.5f : 9.0f;
            float hop = hopArc * hopPeak - dip * 4.2f - landRebound * 2.2f;

            // Extra expressive squash/stretch synchronized with the 3 stages
            float stageSX = 1f + dip * 0.14f - hopArc * 0.08f + landRebound * 0.10f;
            float stageSY = 1f - dip * 0.15f + hopArc * 0.10f - landRebound * 0.11f;

            // Smooth paw extension envelope & clear swat / wave arc
            float raiseEnv = SmoothStep(0.10f, 0.28f, u) * (1f - SmoothStep(0.68f, 0.96f, u));
            float swatWave = (u > 0.24f && u < 0.68f)
                ? (float)Math.Sin(((u - 0.24f) / 0.44f) * Math.PI * (rightPaw ? 2.0f : 1.15f))
                : 0f;

            float leanDir = leftPaw && !rightPaw ? -1f : (!leftPaw && rightPaw ? 1f : 0f);
            float bodyTilt = leanDir * (raiseEnv * 11.0f + swatWave * 5.0f);
            float headTilt = leanDir * (raiseEnv * 6.5f);

            g.ScaleTransform(state.SquashX * stageSX, state.SquashY * stageSY);
            g.TranslateTransform(leanDir * raiseEnv * 3.2f, -hop);
            g.RotateTransform(bodyTilt);

            PointF[] bodyPts = new PointF[]
            {
                new PointF(0f, -6.5f),
                new PointF(0f, -14f),
                new PointF(0f, -21.5f),
                new PointF(0f, -27.5f)
            };
            float[] bodyR = new float[] { 11.4f, 10.4f, 8.5f, 6.2f };
            float headY = -34.8f - raiseEnv * 1.8f + dip * 2.0f;

            // Articulated arm path: resting -> coiled anticipation -> high dramatic swat / double-wave!
            PointF lRestMid = new PointF(-6.8f, -14f);
            PointF lRestTip = new PointF(-5.4f, -2.8f);
            PointF lHighMid = new PointF(-16.5f, -26.5f - swatWave * 4.5f);
            PointF lHighTip = new PointF(-24.5f - swatWave * 3.0f, -38.5f + swatWave * 11.5f);

            PointF rRestMid = new PointF(6.8f, -14f);
            PointF rRestTip = new PointF(5.4f, -2.8f);
            PointF rHighMid = new PointF(17.0f, -27.0f - swatWave * 4.0f);
            PointF rHighTip = new PointF(25.5f + swatWave * 3.5f, -39.5f + swatWave * 9.5f);

            PointF[] lArmPts = leftPaw
                ? new PointF[] { new PointF(-7.8f, -20.5f), Lerp(lRestMid, lHighMid, raiseEnv), Lerp(lRestTip, lHighTip, raiseEnv) }
                : new PointF[] { new PointF(-6.2f, -15f), lRestTip };
            float[] lArmR = leftPaw ? new float[] { 3.3f, 2.7f, 2.3f } : new float[] { 3.0f, 2.5f };

            PointF[] rArmPts = rightPaw
                ? new PointF[] { new PointF(7.8f, -20.5f), Lerp(rRestMid, rHighMid, raiseEnv), Lerp(rRestTip, rHighTip, raiseEnv) }
                : new PointF[] { new PointF(6.2f, -15f), rRestTip };
            float[] rArmR = rightPaw ? new float[] { 3.3f, 2.7f, 2.3f } : new float[] { 3.0f, 2.5f };

            // Expressive follow-through tail flick
            float tailSide = rightPaw && !leftPaw ? -1f : 1f;
            float tailFlick = (float)Math.Sin(u * Math.PI * 1.5f) * 7.5f;
            PointF[] tailPts = new PointF[]
            {
                new PointF(9f * tailSide, -6f),
                new PointF(18.0f * tailSide, -8.5f - tailFlick * 0.25f),
                new PointF(23.0f * tailSide, -18.5f - tailFlick * 0.6f),
                new PointF((18.0f + tailFlick * 0.4f) * tailSide, -28.0f - tailFlick * 0.45f)
            };
            float[] tailR = new float[] { 3.2f, 2.7f, 2.3f, 1.8f };

            float footLift = Math.Max(0f, hop * 0.32f);
            float earPerk = raiseEnv * 2.4f - dip * 1.6f;

            using (GraphicsPath bodyPath = CreateTaperedRibbon(bodyPts, bodyR))
            using (GraphicsPath tailPath = CreateTaperedRibbon(tailPts, tailR))
            using (GraphicsPath armL = CreateTaperedRibbon(lArmPts, lArmR))
            using (GraphicsPath armR = CreateTaperedRibbon(rArmPts, rArmR))
            using (GraphicsPath footL = CreateTaperedRibbon(new PointF[] { new PointF(-6.2f, -7.5f), new PointF(-7.8f, -1.8f + footLift * 0.4f) }, new float[] { 3.3f, 2.6f }))
            using (GraphicsPath footR = CreateTaperedRibbon(new PointF[] { new PointF(6.2f, -7.5f), new PointF(7.8f, -1.8f + footLift * 0.4f) }, new float[] { 3.3f, 2.6f }))
            using (GraphicsPath earL = CreateSmoothEar(new PointF(-10.5f, headY - 2.5f), new PointF(-12.2f, headY - 17.8f - earPerk), new PointF(-2.0f, headY - 9.0f)))
            using (GraphicsPath earR = CreateSmoothEar(new PointF(2.0f, headY - 9.0f), new PointF(12.2f, headY - 17.8f - earPerk), new PointF(10.5f, headY - 2.5f)))
            using (GraphicsPath headPath = new GraphicsPath())
            {
                headPath.AddEllipse(-11.6f, headY - 9.6f, 23.2f, 19.2f);

                PaintWhiteOutline(g, tailPath);
                PaintWhiteOutline(g, footL);
                PaintWhiteOutline(g, footR);
                PaintWhiteOutline(g, bodyPath);
                PaintWhiteOutline(g, armL);
                PaintWhiteOutline(g, armR);
                PaintWhiteOutline(g, earL);
                PaintWhiteOutline(g, earR);
                PaintWhiteOutline(g, headPath);

                SolidBrush bb = CoatBrush(state.Coat);
                g.FillPath(bb, tailPath);
                g.FillPath(bb, footL);
                g.FillPath(bb, footR);
                g.FillPath(bb, bodyPath);
                if (state.Coat == CatCoat.Orange)
                {
                    g.FillEllipse(_orangeCreamBrush, -6.2f, -24f, 12.4f, 16f);
                }
                g.FillPath(bb, armL);
                g.FillPath(bb, armR);
                g.FillPath(bb, earL);
                g.FillPath(bb, earR);
                g.FillPath(bb, headPath);
                if (state.Coat == CatCoat.Orange)
                {
                    DrawMinimalForeheadStripes(g, 0f, headY - 7.8f);
                }
            }

            // Vivid animated paw-swat swoosh arc + expanding click ripple ring!
            if (u > 0.18f && u < 0.68f)
            {
                float p = (u - 0.18f) / 0.50f;
                float sparkAlpha = (float)Math.Sin(p * Math.PI);
                int sa = (int)(sparkAlpha * 235f);
                using (Pen swooshWhite = new Pen(Color.FromArgb(sa, 255, 255, 255), 3.6f))
                using (Pen swooshGold = new Pen(Color.FromArgb(sa, 248, 204, 82), 1.9f))
                {
                    swooshWhite.StartCap = LineCap.Round;
                    swooshWhite.EndCap = LineCap.Round;
                    swooshGold.StartCap = LineCap.Round;
                    swooshGold.EndCap = LineCap.Round;

                    if (leftPaw)
                    {
                        g.DrawArc(swooshWhite, -36f, -47f, 20f, 22f, 150, 88);
                        g.DrawArc(swooshGold, -36f, -47f, 20f, 22f, 150, 88);
                        // Expanding click ripple at paw strike point
                        float rr = 3.0f + p * 8.5f;
                        g.DrawEllipse(swooshWhite, -26f - rr, -31f - rr, rr * 2f, rr * 2f);
                        g.DrawEllipse(swooshGold, -26f - rr, -31f - rr, rr * 2f, rr * 2f);
                    }
                    if (rightPaw)
                    {
                        g.DrawArc(swooshWhite, 16f, -47f, 20f, 22f, -58, 88);
                        g.DrawArc(swooshGold, 16f, -47f, 20f, 22f, -58, 88);
                        float rr = 3.0f + p * 8.5f;
                        g.DrawEllipse(swooshWhite, 26f - rr, -32f - rr, rr * 2f, rr * 2f);
                        g.DrawEllipse(swooshGold, 26f - rr, -32f - rr, rr * 2f, rr * 2f);
                    }
                }
            }

            GraphicsState faceSt = g.Save();
            g.TranslateTransform(0f, headY + 0.5f);
            g.RotateTransform(headTilt);
            DrawSignatureEyes(g, state.Coat, 0f, 0f, 4.8f, state.LookX * 0.4f, -0.18f, false, (leftPaw && rightPaw) || (u > 0.22f && u < 0.54f), true, false, 1f);
            g.Restore(faceSt);

            g.Restore(st);
        }

        // ==================== 4. DRAG POUNCE ====================
        private void DrawDragPounceCat(Graphics g, CatState state)
        {
            GraphicsState st = g.Save();
            g.ScaleTransform(state.Facing, 1f);
            float tug = (float)Math.Sin(state.TotalTime * 15f) * 2.2f;

            PointF[] spinePts = new PointF[] { new PointF(-14f, -22f), new PointF(-3f, -18f), new PointF(9f, -10.5f) };
            float[] spineR = new float[] { 8.0f, 7.2f, 6.8f };
            PointF[] tailPts = new PointF[] { new PointF(-15f, -24f), new PointF(-16f + tug * 0.3f, -36f), new PointF(-14.5f + tug * 0.8f, -49f) };
            float[] tailR = new float[] { 3.2f, 2.5f, 1.7f };

            float headX = 14.5f;
            float headY = -15.5f;

            using (GraphicsPath bodyPath = CreateTaperedRibbon(spinePts, spineR))
            using (GraphicsPath tailPath = CreateTaperedRibbon(tailPts, tailR))
            using (GraphicsPath hLeg1 = CreateTaperedRibbon(new PointF[] { new PointF(-14f, -21f), new PointF(-16.5f, -11f), new PointF(-15f, -2f) }, new float[] { 3.5f, 2.7f, 2.1f }))
            using (GraphicsPath hLeg2 = CreateTaperedRibbon(new PointF[] { new PointF(-9f, -19f), new PointF(-11f, -10f), new PointF(-9.5f, -2f) }, new float[] { 3.3f, 2.6f, 2.1f }))
            using (GraphicsPath fLeg1 = CreateTaperedRibbon(new PointF[] { new PointF(9f, -9f), new PointF(18f + tug, -4f), new PointF(24f + tug, -2f) }, new float[] { 3.0f, 2.4f, 2.0f }))
            using (GraphicsPath fLeg2 = CreateTaperedRibbon(new PointF[] { new PointF(7f, -8f), new PointF(15f - tug * 0.5f, -3f), new PointF(20f - tug * 0.5f, -1.8f) }, new float[] { 2.9f, 2.3f, 2.0f }))
            using (GraphicsPath earL = CreateSmoothEar(new PointF(headX - 8f, headY - 4f), new PointF(headX - 8.5f, headY - 16.5f), new PointF(headX - 0.5f, headY - 8.5f)))
            using (GraphicsPath earR = CreateSmoothEar(new PointF(headX + 0.5f, headY - 8.5f), new PointF(headX + 8.5f, headY - 16.5f), new PointF(headX + 9f, headY - 4f)))
            using (GraphicsPath headPath = new GraphicsPath())
            {
                headPath.AddEllipse(headX - 10.5f, headY - 9.0f, 21f, 18f);

                PaintWhiteOutline(g, tailPath);
                PaintWhiteOutline(g, hLeg1);
                PaintWhiteOutline(g, hLeg2);
                PaintWhiteOutline(g, fLeg2);
                PaintWhiteOutline(g, bodyPath);
                PaintWhiteOutline(g, fLeg1);
                PaintWhiteOutline(g, earL);
                PaintWhiteOutline(g, earR);
                PaintWhiteOutline(g, headPath);

                SolidBrush bb = CoatBrush(state.Coat);
                g.FillPath(bb, tailPath);
                g.FillPath(bb, hLeg1);
                g.FillPath(bb, hLeg2);
                g.FillPath(bb, fLeg2);
                g.FillPath(bb, bodyPath);
                g.FillPath(bb, fLeg1);
                g.FillPath(bb, earL);
                g.FillPath(bb, earR);
                g.FillPath(bb, headPath);
                if (state.Coat == CatCoat.Orange)
                {
                    DrawMinimalForeheadStripes(g, headX, headY - 7.0f);
                }
            }

            DrawSignatureEyes(g, state.Coat, headX + 2.5f, headY + 0.5f, 4.1f, 0.7f, 0.2f, false, false, true, false, 1f);
            g.Restore(st);
        }

        // ==================== 5. KINETIC ROLLING SCROLL FURBALL ====================
        private void DrawScrollFurball(Graphics g, CatState state)
        {
            GraphicsState st = g.Save();
            float curl = Math.Max(0.15f, state.ScrollCurl);
            float rollSpeed = Math.Abs(state.RollVel);
            float speedNorm = Math.Min(1f, rollSpeed / 20f);

            // Smooth curl-in / uncurl-out shape + lively rolling micro-hop
            float rollHop = Math.Abs((float)Math.Sin(state.RollAngle * 0.5f)) * (1.8f + speedNorm * 2.2f) * curl;
            float rollSwayX = (float)Math.Sin(state.RollAngle) * 2.2f * curl;
            float centerY = -15.2f - (1f - curl) * 5.0f - rollHop;

            // Speed-reactive spin motion arcs around the rolling furball
            if (speedNorm > 0.14f)
            {
                int arcAlpha = (int)(Math.Min(1f, (speedNorm - 0.14f) / 0.5f) * 185f);
                float sweep = 52f + speedNorm * 48f;
                float baseDeg = (state.RollAngle * (180f / (float)Math.PI)) % 360f;
                float rArc = 19.5f;
                using (Pen arcWhite = new Pen(Color.FromArgb(arcAlpha, 255, 255, 255), 3.0f))
                using (Pen arcInk = new Pen(Color.FromArgb(arcAlpha, 110, 114, 126), 1.45f))
                {
                    arcWhite.StartCap = LineCap.Round;
                    arcWhite.EndCap = LineCap.Round;
                    arcInk.StartCap = LineCap.Round;
                    arcInk.EndCap = LineCap.Round;

                    g.DrawArc(arcWhite, rollSwayX - rArc, centerY - rArc, rArc * 2f, rArc * 2f, baseDeg, sweep);
                    g.DrawArc(arcInk, rollSwayX - rArc, centerY - rArc, rArc * 2f, rArc * 2f, baseDeg, sweep);

                    g.DrawArc(arcWhite, rollSwayX - rArc, centerY - rArc, rArc * 2f, rArc * 2f, baseDeg + 180f, sweep * 0.85f);
                    g.DrawArc(arcInk, rollSwayX - rArc, centerY - rArc, rArc * 2f, rArc * 2f, baseDeg + 180f, sweep * 0.85f);
                }
            }

            g.TranslateTransform(rollSwayX, centerY);
            // Squash slightly along velocity during fast spin, expand slightly while uncurling
            float sx = state.SquashX * (1f + speedNorm * 0.06f) * (0.94f + 0.06f * curl);
            float sy = state.SquashY * (1f - speedNorm * 0.05f) * (1.14f - 0.14f * curl);
            g.ScaleTransform(sx, sy);
            g.RotateTransform(state.RollAngle * (180f / (float)Math.PI));

            float earPop = 1f + (1f - curl) * 0.25f;
            using (GraphicsPath earL = CreateSmoothEar(new PointF(-10f, -7f), new PointF(-12f, -16.8f * earPop), new PointF(-3f, -12f)))
            using (GraphicsPath earR = CreateSmoothEar(new PointF(3f, -12f), new PointF(12f, -16.8f * earPop), new PointF(10f, -7f)))
            using (GraphicsPath ball = new GraphicsPath())
            {
                ball.AddEllipse(-13.8f, -13.8f, 27.6f, 27.6f);

                PaintWhiteOutline(g, earL);
                PaintWhiteOutline(g, earR);
                PaintWhiteOutline(g, ball);

                SolidBrush bb = CoatBrush(state.Coat);
                g.FillPath(bb, earL);
                g.FillPath(bb, earR);
                g.FillPath(bb, ball);

                // Curled wrapped-tail swirl hint so rotation is unmistakably readable on both coats!
                if (state.Coat == CatCoat.Orange)
                {
                    g.DrawArc(_orangeStripePen, -10.5f, -10.5f, 21f, 21f, 25, 130);
                    DrawMinimalForeheadStripes(g, 0f, -11.5f);
                }
                else
                {
                    g.DrawArc(_blackSwirlPen, -10.2f, -10.2f, 20.4f, 20.4f, 25, 135);
                }
            }

            // Eyes squint happily at super high scroll speeds, stay alert & cute at normal speeds!
            bool fastSquint = speedNorm > 0.78f;
            DrawSignatureEyes(g, state.Coat, 0f, -1.2f, 4.2f, state.ScrollDir * 0.45f, 0f, fastSquint, false, speedNorm > 0.3f, false, 1f);
            g.Restore(st);
        }

        // ==================== 6. SHAKE GENTLY ====================
        private void DrawShakeGentlyCat(Graphics g, CatState state)
        {
            GraphicsState st = g.Save();
            float wobble = (float)Math.Sin(state.TotalTime * 34f) * 3.5f;
            float tilt = (float)Math.Sin(state.TotalTime * 34f) * 7.5f;

            g.DrawArc(_shakeLinePen, -24f, -40f, 9f, 20f, 130, 100);
            g.DrawArc(_shakeLinePen, -28f, -37f, 8f, 14f, 135, 90);
            g.DrawArc(_shakeLinePen, 15f, -40f, 9f, 20f, -50, 100);
            g.DrawArc(_shakeLinePen, 20f, -37f, 8f, 14f, -45, 90);

            g.TranslateTransform(wobble, 0f);
            g.RotateTransform(tilt);

            PointF[] bodyPts = new PointF[] { new PointF(0f, -6.5f), new PointF(0f, -17.5f), new PointF(0f, -29f) };
            float[] bodyR = new float[] { 9.8f, 8.6f, 6.2f };
            float headY = -36.5f;

            using (GraphicsPath bodyPath = CreateTaperedRibbon(bodyPts, bodyR))
            using (GraphicsPath legL = CreateTaperedRibbon(new PointF[] { new PointF(-5f, -8.5f), new PointF(-6.2f, -1.8f) }, new float[] { 3.1f, 2.5f }))
            using (GraphicsPath legR = CreateTaperedRibbon(new PointF[] { new PointF(5f, -8.5f), new PointF(6.2f, -1.8f) }, new float[] { 3.1f, 2.5f }))
            using (GraphicsPath armL = CreateTaperedRibbon(new PointF[] { new PointF(-7.5f, -22f), new PointF(-12f, -15f) }, new float[] { 2.8f, 2.2f }))
            using (GraphicsPath armR = CreateTaperedRibbon(new PointF[] { new PointF(7.5f, -22f), new PointF(12f, -15f) }, new float[] { 2.8f, 2.2f }))
            using (GraphicsPath earL = CreateSmoothEar(new PointF(-10f, headY - 2f), new PointF(-11f, headY - 17f), new PointF(-2f, headY - 8.5f)))
            using (GraphicsPath earR = CreateSmoothEar(new PointF(2f, headY - 8.5f), new PointF(11f, headY - 17f), new PointF(10f, headY - 2f)))
            using (GraphicsPath headPath = new GraphicsPath())
            {
                headPath.AddEllipse(-11.0f, headY - 9.2f, 22f, 18.4f);

                PaintWhiteOutline(g, legL);
                PaintWhiteOutline(g, legR);
                PaintWhiteOutline(g, armL);
                PaintWhiteOutline(g, armR);
                PaintWhiteOutline(g, bodyPath);
                PaintWhiteOutline(g, earL);
                PaintWhiteOutline(g, earR);
                PaintWhiteOutline(g, headPath);

                SolidBrush bb = CoatBrush(state.Coat);
                g.FillPath(bb, legL);
                g.FillPath(bb, legR);
                g.FillPath(bb, armL);
                g.FillPath(bb, armR);
                g.FillPath(bb, bodyPath);
                g.FillPath(bb, earL);
                g.FillPath(bb, earR);
                g.FillPath(bb, headPath);
                if (state.Coat == CatCoat.Orange) DrawMinimalForeheadStripes(g, 0f, headY - 7.5f);
            }

            DrawSignatureEyes(g, state.Coat, 0f, headY + 0.5f, 4.6f, 0f, 0f, false, false, true, false, 1f);
            g.Restore(st);
        }

        // ==================== 7. SHAKE HARD FLOP ====================
        private void DrawShakeHardFlop(Graphics g, CatState state)
        {
            GraphicsState st = g.Save();
            g.ScaleTransform(state.SquashX, state.SquashY);
            float twitch = (float)Math.Sin(state.TotalTime * 14f) * 1.6f;

            PointF[] bodyPts = new PointF[] { new PointF(-12f, -6.5f), new PointF(2f, -7.2f), new PointF(16f, -6.0f) };
            float[] bodyR = new float[] { 6.2f, 6.8f, 6.2f };
            PointF[] tailPts = new PointF[] { new PointF(19f, -5.5f), new PointF(28f, -4.5f), new PointF(35f, -7.5f + twitch * 0.6f) };
            float[] tailR = new float[] { 2.8f, 2.3f, 1.6f };

            float headX = -19.5f;
            float headY = -8.5f;

            using (GraphicsPath bodyPath = CreateTaperedRibbon(bodyPts, bodyR))
            using (GraphicsPath tailPath = CreateTaperedRibbon(tailPts, tailR))
            using (GraphicsPath l1 = CreateTaperedRibbon(new PointF[] { new PointF(-7f, -9f), new PointF(-9f + twitch, -19f) }, new float[] { 2.8f, 2.0f }))
            using (GraphicsPath l2 = CreateTaperedRibbon(new PointF[] { new PointF(-1f, -9f), new PointF(0f - twitch, -20.5f) }, new float[] { 2.8f, 2.0f }))
            using (GraphicsPath l3 = CreateTaperedRibbon(new PointF[] { new PointF(8f, -9f), new PointF(9.5f + twitch, -20f) }, new float[] { 2.9f, 2.0f }))
            using (GraphicsPath l4 = CreateTaperedRibbon(new PointF[] { new PointF(14f, -9f), new PointF(16f - twitch, -18f) }, new float[] { 2.8f, 2.0f }))
            using (GraphicsPath earL = CreateSmoothEar(new PointF(headX - 8f, headY - 2f), new PointF(headX - 15f, headY - 10f), new PointF(headX - 3f, headY - 7f)))
            using (GraphicsPath earR = CreateSmoothEar(new PointF(headX - 2f, headY - 7f), new PointF(headX + 3f, headY - 14.5f), new PointF(headX + 7f, headY - 5f)))
            using (GraphicsPath headPath = new GraphicsPath())
            {
                headPath.AddEllipse(headX - 10.2f, headY - 8.2f, 20.4f, 16.4f);

                PaintWhiteOutline(g, tailPath);
                PaintWhiteOutline(g, l1);
                PaintWhiteOutline(g, l2);
                PaintWhiteOutline(g, l3);
                PaintWhiteOutline(g, l4);
                PaintWhiteOutline(g, bodyPath);
                PaintWhiteOutline(g, earL);
                PaintWhiteOutline(g, earR);
                PaintWhiteOutline(g, headPath);

                SolidBrush bb = CoatBrush(state.Coat);
                g.FillPath(bb, tailPath);
                g.FillPath(bb, l1);
                g.FillPath(bb, l2);
                g.FillPath(bb, l3);
                g.FillPath(bb, l4);
                g.FillPath(bb, bodyPath);
                if (state.Coat == CatCoat.Orange)
                {
                    g.FillEllipse(_orangeCreamBrush, -8f, -12.5f, 20f, 8f);
                }
                g.FillPath(bb, earL);
                g.FillPath(bb, earR);
                g.FillPath(bb, headPath);
            }

            DrawSignatureEyes(g, state.Coat, headX - 0.5f, headY + 0.5f, 4.0f, 0f, 0f, false, false, false, true, 1f);
            g.Restore(st);
        }

        // ==================== 8. REST / SLEEP / LIE DOWN ====================
        private void DrawSleekSleepCat(Graphics g, CatState state, bool awakeResting)
        {
            GraphicsState st = g.Save();
            float breath = (float)Math.Sin(state.TotalTime * 1.9f);
            g.ScaleTransform(1f - breath * 0.02f, 1f + breath * 0.035f);

            PointF[] loafPts = new PointF[] { new PointF(-12f, -8.5f), new PointF(4f, -10f), new PointF(16f, -7.5f) };
            float[] loafR = new float[] { 8.2f, 9.6f, 8.0f };
            PointF[] tailPts = new PointF[] { new PointF(18f, -4.5f), new PointF(21f, -1.5f), new PointF(8f, -0.8f), new PointF(-3f, -1.5f) };
            float[] tailR = new float[] { 2.9f, 2.5f, 2.2f, 1.8f };

            float headX = -10.5f;
            float headY = awakeResting ? -16.5f : -12.0f;

            using (GraphicsPath loafPath = CreateTaperedRibbon(loafPts, loafR))
            using (GraphicsPath tailPath = CreateTaperedRibbon(tailPts, tailR))
            using (GraphicsPath earL = CreateSmoothEar(new PointF(headX - 8.5f, headY - 3f), new PointF(headX - 9.2f, headY - 14.5f), new PointF(headX - 1f, headY - 7.5f)))
            using (GraphicsPath earR = CreateSmoothEar(new PointF(headX + 1f, headY - 7.5f), new PointF(headX + 9.2f, headY - 14.5f), new PointF(headX + 8.5f, headY - 3f)))
            using (GraphicsPath headPath = new GraphicsPath())
            {
                headPath.AddEllipse(headX - 10.6f, headY - 8.5f, 21.2f, 17f);

                PaintWhiteOutline(g, loafPath);
                PaintWhiteOutline(g, tailPath);
                PaintWhiteOutline(g, earL);
                PaintWhiteOutline(g, earR);
                PaintWhiteOutline(g, headPath);

                SolidBrush bb = CoatBrush(state.Coat);
                g.FillPath(bb, loafPath);
                if (state.Coat == CatCoat.Orange)
                {
                    g.DrawArc(_orangeStripePen, 2f, -18f, 8f, 13f, -110, 120);
                    g.DrawArc(_orangeStripePen, 9f, -17f, 8f, 12f, -110, 120);
                }
                g.FillPath(bb, tailPath);
                g.FillPath(bb, earL);
                g.FillPath(bb, earR);
                g.FillPath(bb, headPath);
                if (state.Coat == CatCoat.Orange)
                {
                    DrawMinimalForeheadStripes(g, headX, headY - 6.8f);
                }
            }

            if (awakeResting)
            {
                DrawSignatureEyes(g, state.Coat, headX, headY + 0.5f, 4.4f, state.LookX * 0.5f, state.LookY * 0.5f, state.IsBlinking, false, false, false, 1f);
            }
            else
            {
                Color ec = state.Coat == CatCoat.Black ? BlackEyeRing : OrangeEye;
                using (Pen ep = new Pen(ec, 1.5f))
                {
                    ep.StartCap = LineCap.Round;
                    ep.EndCap = LineCap.Round;
                    g.DrawArc(ep, headX - 7.2f, headY - 1.5f, 5.2f, 3.8f, 15, 150);
                    g.DrawArc(ep, headX + 2.0f, headY - 1.5f, 5.2f, 3.8f, 15, 150);
                }
            }

            g.Restore(st);
        }

        // ==================== 9. WAKE UP STRETCH ====================
        private void DrawWakeStretchCat(Graphics g, CatState state)
        {
            GraphicsState st = g.Save();
            g.ScaleTransform(state.Facing, 1f);

            PointF[] spinePts = new PointF[] { new PointF(-15f, -21f), new PointF(-2f, -16f), new PointF(11f, -9f) };
            float[] spineR = new float[] { 7.6f, 6.8f, 6.5f };
            PointF[] tailPts = new PointF[] { new PointF(-16f, -22f), new PointF(-22f, -33f), new PointF(-18f, -43f) };
            float[] tailR = new float[] { 3.0f, 2.4f, 1.7f };

            float headX = 16f;
            float headY = -14.5f;

            using (GraphicsPath bodyPath = CreateTaperedRibbon(spinePts, spineR))
            using (GraphicsPath tailPath = CreateTaperedRibbon(tailPts, tailR))
            using (GraphicsPath hLeg = CreateTaperedRibbon(new PointF[] { new PointF(-14f, -20f), new PointF(-15f, -2f) }, new float[] { 3.4f, 2.2f }))
            using (GraphicsPath fLeg = CreateTaperedRibbon(new PointF[] { new PointF(11f, -8f), new PointF(26f, -2f) }, new float[] { 3.0f, 2.0f }))
            using (GraphicsPath earL = CreateSmoothEar(new PointF(headX - 7f, headY - 3f), new PointF(headX - 8f, headY - 15f), new PointF(headX, headY - 7f)))
            using (GraphicsPath earR = CreateSmoothEar(new PointF(headX + 1f, headY - 7f), new PointF(headX + 8f, headY - 15f), new PointF(headX + 8f, headY - 3f)))
            using (GraphicsPath headPath = new GraphicsPath())
            {
                headPath.AddEllipse(headX - 10f, headY - 8.5f, 20f, 17f);

                PaintWhiteOutline(g, tailPath);
                PaintWhiteOutline(g, hLeg);
                PaintWhiteOutline(g, bodyPath);
                PaintWhiteOutline(g, fLeg);
                PaintWhiteOutline(g, earL);
                PaintWhiteOutline(g, earR);
                PaintWhiteOutline(g, headPath);

                SolidBrush bb = CoatBrush(state.Coat);
                g.FillPath(bb, tailPath);
                g.FillPath(bb, hLeg);
                g.FillPath(bb, bodyPath);
                g.FillPath(bb, fLeg);
                g.FillPath(bb, earL);
                g.FillPath(bb, earR);
                g.FillPath(bb, headPath);
            }

            DrawSignatureEyes(g, state.Coat, headX + 2f, headY, 4.0f, 0.4f, 0f, true, false, false, false, 1f);
            g.Restore(st);
        }

        // ==================== 10. VOLUME / MEOW POSE ====================
        private void DrawVolumeMeowCat(Graphics g, CatState state)
        {
            GraphicsState st = g.Save();
            float hop = Math.Abs((float)Math.Sin(state.ActionTime * 8f)) * 1.8f;
            g.ScaleTransform(state.SquashX, state.SquashY);
            g.TranslateTransform(0f, -hop);

            PointF[] bodyPts = new PointF[] { new PointF(10f, -12f), new PointF(0f, -15f), new PointF(-10f, -14f) };
            float[] bodyR = new float[] { 7.6f, 7.2f, 6.8f };
            float tailWag = (float)Math.Sin(state.TotalTime * 9f) * 3.5f;
            PointF[] tailPts = new PointF[] { new PointF(13f, -14f), new PointF(17f, -24f), new PointF(14f + tailWag * 0.5f, -36f) };
            float[] tailR = new float[] { 3.1f, 2.4f, 1.7f };

            float headX = -11f;
            float headY = -26f;

            using (GraphicsPath bodyPath = CreateTaperedRibbon(bodyPts, bodyR))
            using (GraphicsPath tailPath = CreateTaperedRibbon(tailPts, tailR))
            using (GraphicsPath l1 = CreateTaperedRibbon(new PointF[] { new PointF(-9f, -13f), new PointF(-10f, -2f) }, new float[] { 3.0f, 2.1f }))
            using (GraphicsPath l2 = CreateTaperedRibbon(new PointF[] { new PointF(-4f, -13f), new PointF(-4f, -2f) }, new float[] { 2.9f, 2.1f }))
            using (GraphicsPath l3 = CreateTaperedRibbon(new PointF[] { new PointF(7f, -12f), new PointF(7f, -2f) }, new float[] { 3.1f, 2.1f }))
            using (GraphicsPath l4 = CreateTaperedRibbon(new PointF[] { new PointF(12f, -12f), new PointF(13f, -2f) }, new float[] { 3.1f, 2.1f }))
            using (GraphicsPath earL = CreateSmoothEar(new PointF(headX - 8f, headY - 3f), new PointF(headX - 9f, headY - 16f), new PointF(headX - 1f, headY - 8f)))
            using (GraphicsPath earR = CreateSmoothEar(new PointF(headX + 1f, headY - 8f), new PointF(headX + 9f, headY - 16f), new PointF(headX + 9f, headY - 3f)))
            using (GraphicsPath headPath = new GraphicsPath())
            {
                headPath.AddEllipse(headX - 10.6f, headY - 9.0f, 21.2f, 18f);

                PaintWhiteOutline(g, tailPath);
                PaintWhiteOutline(g, l1);
                PaintWhiteOutline(g, l2);
                PaintWhiteOutline(g, l3);
                PaintWhiteOutline(g, l4);
                PaintWhiteOutline(g, bodyPath);
                PaintWhiteOutline(g, earL);
                PaintWhiteOutline(g, earR);
                PaintWhiteOutline(g, headPath);

                SolidBrush bb = CoatBrush(state.Coat);
                g.FillPath(bb, tailPath);
                g.FillPath(bb, l1);
                g.FillPath(bb, l2);
                g.FillPath(bb, l3);
                g.FillPath(bb, l4);
                g.FillPath(bb, bodyPath);
                g.FillPath(bb, earL);
                g.FillPath(bb, earR);
                g.FillPath(bb, headPath);
                if (state.Coat == CatCoat.Orange) DrawMinimalForeheadStripes(g, headX, headY - 7.0f);
            }

            DrawSignatureEyes(g, state.Coat, headX - 1.5f, headY - 0.5f, 4.2f, -0.3f, -0.5f, false, true, true, false, 1f);
            g.Restore(st);
        }

        // ==================== SIGNATURE DELICATE EYES & DETAILS ====================
        private void DrawSignatureEyes(
            Graphics g,
            CatCoat coat,
            float cx,
            float cy,
            float eyeGap,
            float lookX,
            float lookY,
            bool blinking,
            bool openMouth,
            bool wideEyes,
            bool dizzy,
            float visibility)
        {
            int alpha = (int)Math.Max(0, Math.Min(255, visibility * 255f));
            if (alpha < 10) return;

            if (dizzy)
            {
                Color xc = coat == CatCoat.Black ? Color.FromArgb(alpha, BlackEyeRing) : Color.FromArgb(alpha, OrangeEye);
                using (Pen xp = new Pen(xc, 1.45f))
                {
                    xp.StartCap = LineCap.Round;
                    xp.EndCap = LineCap.Round;
                    DrawTinyX(g, xp, cx - eyeGap, cy, 2.2f);
                    DrawTinyX(g, xp, cx + eyeGap, cy, 2.2f);
                }
            }
            else if (blinking)
            {
                Color bc = coat == CatCoat.Black ? Color.FromArgb(alpha, BlackEyeRing) : Color.FromArgb(alpha, OrangeEye);
                using (Pen bp = new Pen(bc, 1.45f))
                {
                    bp.StartCap = LineCap.Round;
                    bp.EndCap = LineCap.Round;
                    g.DrawArc(bp, cx - eyeGap - 2.6f, cy - 1.0f, 5.2f, 3.2f, 195, 150);
                    g.DrawArc(bp, cx + eyeGap - 2.6f, cy - 1.0f, 5.2f, 3.2f, 195, 150);
                }
            }
            else
            {
                float r = wideEyes ? 2.85f : 2.55f;
                float px = lookX * 0.85f;
                float py = lookY * 0.75f;

                if (coat == CatCoat.Black)
                {
                    using (SolidBrush fill = new SolidBrush(Color.FromArgb(alpha, BlackEyeFill)))
                    using (Pen ring = new Pen(Color.FromArgb(alpha, BlackEyeRing), 1.35f))
                    using (SolidBrush glint = new SolidBrush(Color.FromArgb((int)(alpha * 0.85f), 255, 252, 232)))
                    {
                        g.FillEllipse(fill, cx - eyeGap - r + px * 0.35f, cy - r + py * 0.35f, r * 2f, r * 2f);
                        g.DrawEllipse(ring, cx - eyeGap - r + px * 0.35f, cy - r + py * 0.35f, r * 2f, r * 2f);

                        g.FillEllipse(fill, cx + eyeGap - r + px * 0.35f, cy - r + py * 0.35f, r * 2f, r * 2f);
                        g.DrawEllipse(ring, cx + eyeGap - r + px * 0.35f, cy - r + py * 0.35f, r * 2f, r * 2f);

                        g.FillEllipse(glint, cx - eyeGap - 0.9f + px, cy - 1.0f + py, 1.15f, 1.15f);
                        g.FillEllipse(glint, cx + eyeGap - 0.9f + px, cy - 1.0f + py, 1.15f, 1.15f);
                    }
                }
                else
                {
                    using (SolidBrush dark = new SolidBrush(Color.FromArgb(alpha, OrangeEye)))
                    using (SolidBrush glint = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
                    {
                        float or = wideEyes ? 2.4f : 2.15f;
                        g.FillEllipse(dark, cx - eyeGap - or + px, cy - or + py, or * 2f, or * 2f);
                        g.FillEllipse(dark, cx + eyeGap - or + px, cy - or + py, or * 2f, or * 2f);
                        g.FillEllipse(glint, cx - eyeGap - 1.0f + px, cy - 1.2f + py, 1.2f, 1.2f);
                        g.FillEllipse(glint, cx + eyeGap - 1.0f + px, cy - 1.2f + py, 1.2f, 1.2f);
                    }
                    using (SolidBrush nose = new SolidBrush(Color.FromArgb(alpha, SubtlePink)))
                    {
                        g.FillEllipse(nose, cx - 1.3f, cy + 2.4f, 2.6f, 1.9f);
                    }
                }
            }

            if (openMouth)
            {
                using (SolidBrush m = new SolidBrush(Color.FromArgb(alpha, SubtlePink)))
                {
                    g.FillEllipse(m, cx - 1.7f, cy + 3.4f, 3.4f, 2.9f);
                }
            }
        }

        private void DrawLoadingEyeSpinners(Graphics g, CatCoat coat, float cx, float cy, float eyeGap, float time)
        {
            float r = 2.9f;
            float start = (time * 380f) % 360f;
            Color track = coat == CatCoat.Black ? Color.FromArgb(65, 246, 214, 118) : Color.FromArgb(60, 40, 30, 24);
            Color arcCol = coat == CatCoat.Black ? BlackEyeRing : OrangeEye;

            using (Pen tp = new Pen(track, 1.2f))
            using (Pen ap = new Pen(arcCol, 1.55f))
            {
                ap.StartCap = LineCap.Round;
                ap.EndCap = LineCap.Round;

                g.DrawEllipse(tp, cx - eyeGap - r, cy - r, r * 2f, r * 2f);
                g.DrawArc(ap, cx - eyeGap - r, cy - r, r * 2f, r * 2f, start, 195f);

                g.DrawEllipse(tp, cx + eyeGap - r, cy - r, r * 2f, r * 2f);
                g.DrawArc(ap, cx + eyeGap - r, cy - r, r * 2f, r * 2f, start + 180f, 195f);
            }
        }

        private void DrawTinyX(Graphics g, Pen p, float x, float y, float r)
        {
            g.DrawLine(p, x - r, y - r, x + r, y + r);
            g.DrawLine(p, x + r, y - r, x - r, y + r);
        }

        private void DrawMinimalForeheadStripes(Graphics g, float hx, float topY)
        {
            g.DrawLine(_orangeStripeThinPen, hx, topY, hx, topY + 3.8f);
            g.DrawLine(_orangeStripeThinPen, hx - 3.2f, topY + 0.6f, hx - 2.3f, topY + 3.6f);
            g.DrawLine(_orangeStripeThinPen, hx + 3.2f, topY + 0.6f, hx + 2.3f, topY + 3.6f);
        }

        private void DrawRiggedOrangeMarkings(Graphics g, CatRig rig, GraphicsPath torsoPath, GraphicsPath tailPath)
        {
            GraphicsState st = g.Save();
            g.SetClip(torsoPath, CombineMode.Intersect);
            PointF m1 = Lerp(rig.Pelvis, rig.Waist, 0.5f);
            PointF m2 = rig.Waist;
            PointF m3 = Lerp(rig.Waist, rig.Chest, 0.55f);
            g.DrawLine(_orangeStripePen, m1.X, m1.Y - 8f, m1.X, m1.Y + 2f);
            g.DrawLine(_orangeStripePen, m2.X, m2.Y - 8f, m2.X, m2.Y + 3f);
            g.DrawLine(_orangeStripePen, m3.X, m3.Y - 8f, m3.X, m3.Y + 2f);
            g.Restore(st);

            GraphicsState st2 = g.Save();
            g.SetClip(tailPath, CombineMode.Intersect);
            for (int i = 1; i < rig.Tail.Length - 1; i++)
            {
                PointF pt = rig.Tail[i];
                g.DrawEllipse(_orangeStripePen, pt.X - 2.5f, pt.Y - 2.5f, 5f, 5f);
            }
            g.Restore(st2);
        }

        private void DrawSittingOrangeStripes(Graphics g, float breath)
        {
            g.DrawLine(_orangeStripePen, -10.5f, -18f + breath * 0.5f, -6.5f, -16.5f + breath * 0.5f);
            g.DrawLine(_orangeStripePen, -11.0f, -12f + breath * 0.3f, -7.0f, -11.0f + breath * 0.3f);
            g.DrawLine(_orangeStripePen, 10.5f, -18f + breath * 0.5f, 6.5f, -16.5f + breath * 0.5f);
            g.DrawLine(_orangeStripePen, 11.0f, -12f + breath * 0.3f, 7.0f, -11.0f + breath * 0.3f);
        }

        private void DrawMinimalSleepZ(Graphics g, float time)
        {
            float cycle = (time * 0.55f) % 1.0f;
            float zx = 8f + cycle * 8f;
            float zy = -25f - cycle * 16f;
            int alpha = (int)(Math.Sin(cycle * Math.PI) * 220f);
            if (alpha < 12) return;

            using (SolidBrush halo = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
            using (SolidBrush ink = new SolidBrush(Color.FromArgb(alpha, 28, 30, 38)))
            {
                g.DrawString("z", _sleepFont, halo, zx - 0.9f, zy);
                g.DrawString("z", _sleepFont, halo, zx + 0.9f, zy);
                g.DrawString("z", _sleepFont, halo, zx, zy - 0.9f);
                g.DrawString("z", _sleepFont, halo, zx, zy + 0.9f);
                g.DrawString("z", _sleepFont, ink, zx, zy);
            }
        }

        private void DrawMinimalMeowBubble(Graphics g, float alpha, float time)
        {
            int a = (int)Math.Max(0, Math.Min(255, alpha * 255f));
            float bob = (float)Math.Sin(time * 8f) * 1.2f;
            float bx = -9f;
            RectangleF rect = new RectangleF(bx - 27f, -66f + bob, 54f, 17f);

            using (GraphicsPath path = CreateRoundedRect(rect, 8.5f))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(a, 255, 255, 255)))
            using (Pen border = new Pen(Color.FromArgb(a, 24, 24, 30), 1.35f))
            using (SolidBrush ink = new SolidBrush(Color.FromArgb(a, 20, 20, 26)))
            {
                g.FillPath(bg, path);
                g.DrawPath(border, path);

                PointF[] tri = new PointF[]
                {
                    new PointF(bx - 2.8f, rect.Bottom - 1.2f),
                    new PointF(bx + 2.8f, rect.Bottom - 1.2f),
                    new PointF(bx, rect.Bottom + 4.2f)
                };
                g.FillPolygon(bg, tri);
                g.DrawLine(border, bx - 2.6f, rect.Bottom - 0.2f, bx, rect.Bottom + 4.2f);
                g.DrawLine(border, bx + 2.6f, rect.Bottom - 0.2f, bx, rect.Bottom + 4.2f);

                g.DrawString("MEOW!", _meowFont, ink, rect, _centerNoClip);
            }
        }

        private GraphicsPath CreateRoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2f;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private void DrawDebugBones(Graphics g, CatState state)
        {
            CatRig rig = state.Rig;
            g.DrawLines(_bonePen, new PointF[] { rig.Pelvis, rig.Waist, rig.Chest, rig.Neck, rig.Head });
            g.DrawLines(_bonePen, rig.Tail);
            for (int i = 0; i < 4; i++)
            {
                g.DrawLines(_bonePen, new PointF[] { rig.Legs[i].Hip, rig.Legs[i].Knee, rig.Legs[i].Paw });
                DrawJointDot(g, _jointBrush, rig.Legs[i].Knee);
                DrawJointDot(g, _jointBrush, rig.Legs[i].Paw);
            }
            DrawJointDot(g, _jointBrush, rig.Pelvis);
            DrawJointDot(g, _jointBrush, rig.Waist);
            DrawJointDot(g, _jointBrush, rig.Chest);
            DrawJointDot(g, _jointBrush, rig.Head);
        }

        private static void DrawJointDot(Graphics g, Brush b, PointF p)
        {
            g.FillEllipse(b, p.X - 2.0f, p.Y - 2.0f, 4.0f, 4.0f);
        }

        public static Icon CreateTrayIcon(CatCoat coat)
        {
            using (Bitmap bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;

                Color body = coat == CatCoat.Orange ? OrangeFur : BlackInk;

                using (Pen wp = new Pen(Color.White, 2.4f))
                using (SolidBrush bb = new SolidBrush(body))
                {
                    wp.LineJoin = LineJoin.Round;
                    PointF[] e1 = new PointF[] { new PointF(4f, 15f), new PointF(5f, 3f), new PointF(14f, 10f) };
                    PointF[] e2 = new PointF[] { new PointF(18f, 10f), new PointF(27f, 3f), new PointF(28f, 15f) };
                    RectangleF head = new RectangleF(4.5f, 8.5f, 23f, 19.5f);

                    g.FillPolygon(Brushes.White, e1);
                    g.DrawPolygon(wp, e1);
                    g.FillPolygon(Brushes.White, e2);
                    g.DrawPolygon(wp, e2);
                    g.FillEllipse(Brushes.White, head);
                    g.DrawEllipse(wp, head);

                    g.FillPolygon(bb, e1);
                    g.FillPolygon(bb, e2);
                    g.FillEllipse(bb, head);

                    if (coat == CatCoat.Black)
                    {
                        using (Pen ring = new Pen(BlackEyeRing, 1.8f))
                        {
                            g.DrawEllipse(ring, 9.2f, 15.2f, 4.8f, 4.8f);
                            g.DrawEllipse(ring, 18.0f, 15.2f, 4.8f, 4.8f);
                        }
                    }
                    else
                    {
                        using (SolidBrush eb = new SolidBrush(OrangeEye))
                        {
                            g.FillEllipse(eb, 9.8f, 15.6f, 4.2f, 4.2f);
                            g.FillEllipse(eb, 18.0f, 15.6f, 4.2f, 4.2f);
                        }
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                Icon cloned = (Icon)Icon.FromHandle(hIcon).Clone();
                NativeMethods.DestroyIcon(hIcon);
                return cloned;
            }
        }

        public void Dispose()
        {
            _whiteStickerPen.Dispose();
            _blackBrush.Dispose();
            _orangeBrush.Dispose();
            _orangeCreamBrush.Dispose();
            _orangeStripePen.Dispose();
            _orangeStripeThinPen.Dispose();
            _blackSwirlPen.Dispose();
            _shakeLinePen.Dispose();
            _bonePen.Dispose();
            _jointBrush.Dispose();
            _sleepFont.Dispose();
            _meowFont.Dispose();
            _centerNoClip.Dispose();
        }
    }
}
