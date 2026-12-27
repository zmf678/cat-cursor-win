using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CatCursorWin
{
    internal sealed partial class CatRenderer
    {
        private static readonly Color DoroInk = Color.FromArgb(53, 36, 61);
        private static readonly Color DoroPink = Color.FromArgb(245, 152, 189);

        // Each contour starts at (x, y), followed by cubic control/control/end triples.
        private static void DoroShape(Graphics g, Brush fill, Pen edge, params float[] coords)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                for (int i = 2; i < coords.Length; i += 6)
                    path.AddBezier(coords[i-2], coords[i-1], coords[i], coords[i+1],
                        coords[i+2], coords[i+3], coords[i+4], coords[i+5]);
                if (fill != null)
                {
                    path.CloseFigure();
                    g.FillPath(fill, path);
                }
                if (edge != null) g.DrawPath(edge, path);
            }
        }

        internal static void DrawDoroHead(Graphics g, CatState state, float swing, float joy, float stars)
        {
            CatAction action = state == null ? CatAction.Idle : state.Action;
            float time = state == null ? 0 : state.TotalTime;
            float gaze = state == null ? 0 : state.LookX * state.Facing;
            using (Pen ink = new Pen(DoroInk, 1.32f))
            using (Pen detail = new Pen(DoroInk, 1.02f))
            using (Brush locks = new LinearGradientBrush(new PointF(0, -24), new PointF(0, 24),
                Color.FromArgb(255, 194, 215), Color.FromArgb(244, 131, 176)))
            using (Brush shine = new SolidBrush(Color.FromArgb(176, 255, 242, 250)))
            using (Brush blush = new SolidBrush(Color.FromArgb(255, 217, 220)))
            using (Brush ribbon = new SolidBrush(Color.FromArgb(132, 99, 173)))
            {
                ink.LineJoin = detail.LineJoin = LineJoin.Round;
                ink.StartCap = ink.EndCap = detail.StartCap = detail.EndCap = LineCap.Round;
                // Bob, flyaway lock and broad white cheeks.
                DoroShape(g, locks, ink, -27, 1, -20, -2, -22, -23, -3, -21,
                    11, -25, 24, -16, 23, -1, 23, 13, 16, 19, 8, 19,
                    -2, 16, -16, 17, -21, 6, -21, 2, -20, 1, -20, 0, -22, 1, -25, 2, -27, 1);
                DoroShape(g, Brushes.White, ink, -20, 3, -19, -10, -10, -15, 2, -14,
                    17, -13, 20, -1, 16, 9, 13, 20, -17, 19, -21, 11, -23, 8, -22, 6, -20, 3);
                g.FillEllipse(blush, -20, 7, 7.8f, 4.9f);
                g.FillEllipse(blush, 5.8f, 7, 8.5f, 4.9f);
                for (int i = -1; i <= 1; i += 2)
                {
                    float x = -3.8f + i*7.9f;
                    bool asleep = action == CatAction.Sleep || (state != null && state.IsBlinking && stars < 0.1f);
                    bool wink = action == CatAction.RightClick && joy > 0.45f && i == 1;
                    if (action == CatAction.ShakeHard)
                    {
                        DrawTinyDoroSpiral(g, ribbon, ink, x, 5, time);
                    }
                    else if (asleep || wink || (joy > 0.64f && action != CatAction.RightClick && stars < 0.15f))
                    {
                        g.DrawArc(ink, x-3.3f, 3.5f, 6.6f, 4.5f, asleep ? 15 : 195, 150);
                    }
                    else
                    {
                        x -= gaze*0.9f;
                        using (Brush iris = new SolidBrush(Color.FromArgb(201, 176, 244)))
                        {
                            g.FillEllipse(ribbon, x-3.95f, 0.5f, 7.9f, 9.2f);
                            g.FillPie(iris, x-3.95f, 0.5f, 7.9f, 9.2f, 0, 180);
                            g.DrawEllipse(ink, x-3.95f, 0.5f, 7.9f, 9.2f);
                            g.FillEllipse(Brushes.White, x-2.4f, 1.5f, 2.6f, 2.5f);
                        }
                        if (stars > 0.1f) Spark(g, x, 5.2f, 3.65f*stars, Color.FromArgb(255, 207, 56));
                        if (action == CatAction.Load)
                            g.DrawArc(Pens.White, x-2.9f, 1.8f, 5.8f, 6.7f, time*400%360, 220);
                    }
                }
                if (state!=null && state.DoroWords!=null)
                {
                    float bottom=11+state.DoroMouth*5.7f;
                    if(state.DoroMouth>.10f)
                        DoroShape(g,blush,detail,-6,10.8f,-5,bottom,-1,bottom,-1,10.8f);
                }
                else if ((stars > 0.4f && (action != CatAction.Meow || state.MeowBubbleTimer>0)) || action == CatAction.Run)
                    DoroShape(g, blush, detail, -6, 10.8f, -5, 16.7f, -1, 16.7f, -1, 10.8f);
                DoroShape(g, null, ink, -7.7f, 10.1f, -7.9f, 12.6f, -4.8f, 12.6f, -3.7f, 10.1f,
                    -2.7f, 12.6f, 0.3f, 12.4f, 0.6f, 10.1f);

                // Two long side locks, centre fringe and soft reflected light.
                float tip = swing*0.6f;
                DoroShape(g, locks, ink, -8, -18, -17, -19, -24, -6, -23, 7,
                    -23, 15, -19, 19, -14+tip, 20, -17+tip, 17, -18, 14, -18, 13,
                    -22, 10, -21, 6, -17, 2, -13, -2, -12, -12, -8, -18);
                DoroShape(g, locks, ink, -9, -17, -5, -22, 7, -21, 12, -11,
                    17, -5, 18, 0, 15, 5, 11, 4, 5, 1, 3, -6,
                    3, -1, 0, 2, -3+tip, 5, -7, 3, -11, 0, -12, -6, -13, -11, -11, -14, -9, -17);
                DoroShape(g, locks, ink, 0, -19, 14, -21, 22, -12, 20, 1,
                    19, 12, 15, 19, 8+tip, 21, 10+tip, 18, 11, 16, 11, 14,
                    10, 16, 7, 17, 6+tip, 17, 13, 10, 15, -11, 0, -19);
                // Hide interior roots so that the fringe reads as a single crown.
                g.FillEllipse(locks, -14, -19.6f, 22, 9.5f);
                DoroShape(g, null, detail, -13, -13, -12, -16, -10, -18, -8, -18.5f);
                DoroShape(g, null, detail, -2, -19, 1, -19, 4, -17, 6, -14);
                g.FillEllipse(shine, -18, -10, 3.8f, 6.4f);
                g.FillEllipse(shine, -8.7f, -12.5f, 5.6f, 7.6f);
                g.FillEllipse(shine, -2, -12.5f, 2.4f, 3.3f);
                g.FillEllipse(shine, 7, -12, 3.5f, 5.8f);
                g.FillEllipse(shine, 13, -11, 3.8f, 7.6f);

                GraphicsState bow = g.Save();
                g.TranslateTransform(20, -6);
                g.RotateTransform(7 + swing*3);
                DoroShape(g, Brushes.White, detail, 0, -4, 5, -6, 10, -5, 11, -4,
                    11, 0, 8, 2, 7, 3, 11, 6, 9, 11, 8, 13, 5, 10, 1, 5, 0, -4);
                DoroShape(g, ribbon, detail, 0, 0, 1, 4, 0, 8, -2, 10,
                    -1, 10, 1, 11, 2, 11, 3, 7, 3, 4, 2, 2,
                    4, 4, 5, 8, 5, 9, 6, 9, 8, 8, 8, 8, 7, 4, 5, 1, 0, 0);
                DoroShape(g, ribbon, detail, 1, 0, -6, -5, -7, 5, 1, 2,
                    9, 5, 8, -5, 1, 0);
                g.FillEllipse(ribbon, -0.5f, -0.7f, 3.3f, 3.4f);
                g.DrawEllipse(detail, -0.5f, -0.7f, 3.3f, 3.4f);
                g.Restore(bow);

                using (Brush rose = new SolidBrush(DoroPink))
                {
                    g.FillEllipse(rose, 12.4f, -21.8f, 14.7f, 15.7f);
                    g.DrawEllipse(ink, 12.4f, -21.8f, 14.7f, 15.7f);
                    DoroShape(g, null, detail, 13, -16, 17, -22, 27, -16, 24, -10,
                        21, -5, 14, -10, 16, -15, 17, -19, 23, -15, 21, -12,
                        20, -10, 17, -13, 19, -14);
                    g.DrawArc(detail, 14.3f, -21, 10, 12, 165, 113);
                }
            }
        }

        private static void DrawTinyDoroSpiral(Graphics g, Brush iris, Pen pen, float x, float y, float time)
        {
            g.FillEllipse(iris, x-4, y-4, 8, 8);
            g.DrawEllipse(pen, x-4, y-4, 8, 8);
            g.DrawArc(Pens.White, x-3, y-3, 6, 6, time*400%360, 285);
            g.DrawArc(Pens.White, x-1.5f, y-1.5f, 3, 3, time*400%360+180, 280);
        }

        private static void DrawDoroTuft(Graphics g, Pen ink, PointF center)
        {
            const float radius = 3.6f;
            RectangleF circle = new RectangleF(center.X - radius, center.Y - radius, radius * 2, radius * 2);
            g.FillEllipse(Brushes.White, circle);
            g.DrawEllipse(ink, circle);
        }

        private static void Mandarin(Graphics g, Pen ink, float x, float y, float scale)
        {
            if (scale < 0.02f) return;
            GraphicsState st = g.Save();
            g.TranslateTransform(x, y);
            g.ScaleTransform(scale, scale);
            using (Brush orange = new LinearGradientBrush(new PointF(0, -9), new PointF(0, 9), Color.FromArgb(255, 200, 63), Color.FromArgb(255, 122, 43)))
            {
                g.FillEllipse(orange, -10, -8.5f, 20, 17);
                g.DrawEllipse(ink, -10, -8.5f, 20, 17);
                g.FillEllipse(Brushes.LemonChiffon, -7, -5, 4, 2.5f);
                DoroShape(g, Brushes.YellowGreen, ink, 0, -8, -2, -13, -7, -12, -8, -12, -6, -8, -4, -7, 0, -8);
                g.DrawLine(ink, 0, -7, 1, -11);
            }
            g.Restore(st);
        }

        // Project the same spine and footfalls as the two cat coats.
        // Coordinates below face left. The world transform handles the opposite side.
        private static PointF CatPoint(PointF pt, float mirror)
        {
            return new PointF(pt.X * mirror, pt.Y);
        }

        private void DrawDoro(Graphics g, CatState s)
        {
            CatRig rig = s.Rig;
            CatAction act = s.Action;
            float u = s.ClickProgress, t = s.ActionTime;
            float dir = s.IsClicking ? -s.ClickSide : -s.Facing;
            float side = -s.Facing;
            float wave = act == CatAction.RightClick ? SmoothStep(0.05f, 0.30f, u)*(1-SmoothStep(0.65f, 0.97f, u)) : 0;
            float leap = act == CatAction.MiddleClick ? JumpArc(u) : 0;
            float strike = act == CatAction.LeftClick ? SmoothStep(0.1f, 0.34f, u)*(1-SmoothStep(0.48f, 0.88f, u)) : 0;
            float dip = s.IsClicking ? Pulse(u, 0, 0.13f, 0.28f) : 0;
            if (act == CatAction.MiddleClick) dip += Pulse(u, 0.66f, 0.77f, 0.97f);
            float sit = act == CatAction.Sit ? SmoothStep(0, 0.34f, t) : 0;
            float nap = act == CatAction.LieDown ? SmoothStep(0, 0.42f, t) : act == CatAction.Sleep ? 1 : 0;
            float curl = act == CatAction.Scroll ? s.ScrollCurl : 0;
            float drag = act == CatAction.Drag ? SmoothStep(0, 0.18f, t) : 0;
            float wiggle = act == CatAction.ShakeGently ? (float)Math.Sin(t*24)*7 : 0;
            float flip = act == CatAction.ShakeHard ? SmoothStep(0, 0.35f, t)*(1-SmoothStep(1.50f, 1.98f, t)) : 0;
            float stretch = act == CatAction.WakeUp ? Pulse(t, 0, 0.16f, 0.36f) : 0;
            float happy = act == CatAction.Meow ? (float)Math.Abs(Math.Sin(t*8)) : 0;
            float profile = Math.Abs((float)Math.Cos(s.HeadingRad));
            float pose = Math.Max(Math.Max(sit, nap), Math.Max(curl, drag));
            if (s.IsClicking) pose = SmoothStep(0, 0.18f, u)*(1-SmoothStep(0.78f, 1, u));
            float air = leap*17 + happy*3;
            float lower = 4*dip + 6*nap;
            float bow = strike + drag;
            float erect = Math.Max(sit, wave);
            float swish = s.HairSwing + 1.6f*s.SpeedBlend*(float)Math.Sin(s.WalkPhase) + wiggle*0.35f + 3*leap - 2*dip;
            float tilt = -8*strike + 12*wave + wiggle + 5*happy - 6*nap + 0.72f*swish;
            float joy = Math.Max(Math.Max(wave, strike), happy);
            float stars = Math.Max(leap, act == CatAction.Meow ? 1 : 0);

            PointF hip = Lerp(CatPoint(rig.Pelvis, side), new PointF(13-5*erect-5*curl, -14), pose);
            PointF chest = Lerp(CatPoint(rig.Chest, side), new PointF(-10+5*erect+5*curl, -15), pose);
            hip.Y += lower + 5*erect - 3*bow - air - 2;
            chest.Y += lower + 4*bow - 6*erect - air - 2;
            chest.X -= 3*bow;
            PointF waist = Lerp(CatPoint(rig.Waist, side), Lerp(hip, chest, 0.48f), pose);
            waist.Y -= 2.4f + 1.5f*leap + happy;
            PointF head = Lerp(CatPoint(rig.Head, side), new PointF(-15+9*erect+7*curl, -27), pose);
            head.X += wiggle*0.48f - 3*bow;
            head.Y += lower + 4*bow + 8*nap - 6*erect - 5*stretch - air - 4.5f;
            PointF neck = Lerp(chest, head, 0.65f);
            // A single round tuft sits on the rump, with no trailing tail segments.
            float rearView = -(float)Math.Sin(s.HeadingRad) * (1f - pose);
            bool tailInFront = rearView > 0.5f;
            PointF tuft = new PointF(hip.X + 10.3f * (profile + (1f - profile) * pose),
                hip.Y - 4.9f + 2.2f * rearView);
            PointF[][] legs = new PointF[4][];
            int nearFront = rig.Legs[2].Depth > rig.Legs[3].Depth ? 2 : 3;
            int nearRear = rig.Legs[0].Depth > rig.Legs[1].Depth ? 0 : 1;
            for (int i=0;i<4;i++)
            {
                bool front = i>=2, near = i==nearFront || i==nearRear;
                CatRig.Leg2D leg = rig.Legs[i];
                PointF root = front ? chest : hip;
                float pair = front ? -1 : 1;
                float spread = (near ? 1 : -1)*pair*profile;
                float offset = (1-pose) * (CatPoint(leg.Hip,side).X - root.X + spread*2);
                root.X += offset*0.72f;
                PointF paw = CatPoint(leg.Paw, side);
                // Keep the gallop readable even with the wider feet of this skin.
                float baseX = CatPoint(leg.Hip,side).X + pair*profile;
                paw.X = baseX + (paw.X-baseX)*(1-0.43f*s.RunBlend) + 3.3f*spread;
                paw.Y -= near ? 1.2f : 1.9f;
                PointF knee = CatPoint(leg.Knee, side);
                knee.X += 2.5f*spread;
                knee.Y -= 1.8f;
                knee = Lerp(knee,Lerp(root,paw,0.47f),0.5f);
                float floor = (near ? -3.2f : -5.8f) - air;
                PointF plant = new PointF(root.X+(front ? (near ? -4 : 3) : (near ? 3 : -4)), floor);
                if (front)
                {
                    plant.X -= (near ? 20 : 6)*bow;
                    plant.Y -= near ? 7*Pulse(u, 0.11f, 0.24f, 0.35f)*strike : 0;
                    if (near) plant=Lerp(plant, new PointF(-28+3*(float)Math.Sin(u*29), -27), wave);
                    plant=Lerp(plant, new PointF(near ? -5 : -18, -13), sit);
                    plant.X -= (near ? 12 : 6)*leap;
                    plant.Y -= (near ? 11 : 6)*leap;
                    plant.X -= 5*nap;
                }
                else
                {
                    plant.X += 4*bow + (near ? 4 : -1)*leap - 7*erect;
                    plant.Y -= (near ? 2 : 6)*leap;
                }
                plant = Lerp(plant, new PointF(front ? -5 : 5, -11), curl);
                paw = Lerp(paw, plant, pose);
                PointF bend = Lerp(root, paw, 0.52f);
                bend.X += front ? 1.8f : -3f;
                bend.Y += (front ? 3*wave : 0);
                knee = Lerp(knee, bend, pose);
                // Rear knee points forward and the lower hock bends back under the haunch.
                PointF hock = Lerp(knee, paw, 0.59f);
                hock.X += 1.1f*profile;
                legs[i] = front ? new[]{root, knee, paw} : new[]{root, knee, hock, paw};
            }
            GraphicsState world = g.Save();
            g.ScaleTransform(dir, 1);
            if (curl > 0 || flip > 0)
            {
                float angle = s.RollAngle*57.29578f;
                float roll = angle - (float)Math.Round(angle/360f)*360f;
                g.TranslateTransform(0, -25);
                g.RotateTransform(roll*SmoothStep(0, 0.75f, curl)*dir + 180*flip);
                g.TranslateTransform(0, 25);
            }
            using (Pen ink = new Pen(DoroInk, 1.45f))
            using (Pen outline = new Pen(DoroInk, 3.0f))
            using (Brush shade = new SolidBrush(Color.FromArgb(224, 220, 239)))
            using (GraphicsPath body = CreateTaperedRibbon(new[]{hip, waist, chest, neck}, new[]{9.4f, 8.2f, 9f, 6.5f}))
            {
                ink.LineJoin = outline.LineJoin = LineJoin.Round;
                GraphicsPath[] paths = new GraphicsPath[4];
                try
                {
                    if (!tailInFront) DrawDoroTuft(g, ink, tuft);
                    for (int i=0;i<4;i++)
                    {
                        paths[i] = CreateTaperedRibbon(legs[i], i<2 ? new[]{5.3f, 4.15f, 3.1f, 2.75f} : new[]{4.2f, 3.6f, 2.8f});
                        if (i!=nearRear && i!=nearFront)
                        {
                            g.DrawPath(outline, paths[i]);
                            g.FillPath(shade, paths[i]);
                        }
                    }
                    g.DrawPath(outline,paths[nearFront]);
                    g.DrawPath(outline,paths[nearRear]);
                    g.DrawEllipse(outline,hip.X-9.55f,hip.Y-9.55f,19.1f,19.1f);
                    g.DrawPath(outline, body);
                    g.FillEllipse(Brushes.White,hip.X-9.55f,hip.Y-9.55f,19.1f,19.1f);
                    g.FillPath(Brushes.White, body);
                    g.FillPath(Brushes.White, paths[nearRear]);
                    g.FillPath(Brushes.White, paths[nearFront]);
                    if (tailInFront) DrawDoroTuft(g, ink, tuft);
                    GraphicsState face = g.Save();
                    g.TranslateTransform(head.X, head.Y);
                    g.RotateTransform(tilt);
                    g.ScaleTransform(0.84f+0.04f*dip, 0.84f-0.06f*dip-0.07f*nap);
                    DrawDoroHead(g, s, swish, joy, stars);
                    g.Restore(face);
                    if (sit>0.05f)
                    {
                        Mandarin(g, ink, -14, -9, sit);
                        PointF tip = legs[nearFront][2];
                        g.FillEllipse(Brushes.White, tip.X-4, tip.Y-3, 8, 6);
                        g.DrawArc(ink, tip.X-4, tip.Y-3, 8, 6, 60, 220);
                    }
                    if (wave>0.35f)
                    {
                        PointF tip=legs[nearFront][2];
                        g.FillEllipse(Brushes.White, tip.X-3.4f, tip.Y-3.4f, 6.8f, 6.8f);
                        g.DrawArc(ink, tip.X-3.4f, tip.Y-3.4f, 6.8f, 6.8f, 135, 190);
                    }
                }
                finally
                {
                    foreach (GraphicsPath path in paths) if (path!=null) path.Dispose();
                }
            }
            if (s.ShowBones)
            {
                g.DrawLines(_bonePen, new[]{hip, waist, chest, neck, head});
                DrawJointDot(g, _jointBrush, tuft);
                foreach (PointF[] joints in legs)
                {
                    g.DrawLines(_bonePen, joints);
                    foreach(PointF joint in joints) DrawJointDot(g, _jointBrush, joint);
                }
            }
            if (act == CatAction.Sleep)
            {
                GraphicsState z = g.Save();
                g.TranslateTransform(16, -12);
                g.ScaleTransform(dir, 1);
                DrawMinimalSleepZ(g, s.TotalTime);
                g.Restore(z);
            }
            if (act == CatAction.RightClick)
            {
                g.TranslateTransform(-9, 0);
                DrawClickAccents(g, act, u, -1);
            }
            else if (act == CatAction.MiddleClick)
            {
                g.TranslateTransform(-9, 0);
                DrawClickAccents(g, act, u, -1);
            }
            else if (act == CatAction.LeftClick) { g.TranslateTransform(-4, 1); DrawClickAccents(g, act, u, -1); }
            g.Restore(world);
            if (s.MeowBubbleTimer > 0 || act == CatAction.Meow)
                DrawMinimalMeowBubble(g, Math.Min(1, s.MeowBubbleTimer*3.8f), s.TotalTime, -34, s.DoroWords ?? "Doro!");
        }
    }
}
