using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace CatCursorWin
{
    internal sealed partial class CatRenderer
    {
        // Screen-space joints, in the same ground-relative units as CatRig.
        private struct ClickPose
        {
            public PointF Hip, Chest, Head, FootA, FootB, PawA, PawB, BendA, BendB, TailMid, TailTip;
            public float Tilt, PadsA, PadsB, Squint, Gaze, Weight, Ear, Smile;

            public void Blend(ClickPose b, float t)
            {
                Hip = Lerp(Hip, b.Hip, t); Chest = Lerp(Chest, b.Chest, t); Head = Lerp(Head, b.Head, t);
                FootA = Lerp(FootA, b.FootA, t); FootB = Lerp(FootB, b.FootB, t);
                PawA = Lerp(PawA, b.PawA, t); PawB = Lerp(PawB, b.PawB, t);
                BendA = Lerp(BendA, b.BendA, t); BendB = Lerp(BendB, b.BendB, t);
                TailMid = Lerp(TailMid, b.TailMid, t); TailTip = Lerp(TailTip, b.TailTip, t);
                Tilt += (b.Tilt-Tilt)*t; PadsA += (b.PadsA-PadsA)*t; PadsB += (b.PadsB-PadsB)*t;
                Squint += (b.Squint-Squint)*t; Gaze += (b.Gaze-Gaze)*t; Weight += (b.Weight-Weight)*t;
                Ear += (b.Ear-Ear)*t; Smile += (b.Smile-Smile)*t;
            }
        }

        private static float JumpArc(float u)
        {
            float t = Math.Max(0f, Math.Min(1f, (u - 0.17f) / 0.55f));
            return 4f * t * (1f - t);
        }

        private static float Pulse(float u, float start, float peak, float end)
        {
            return u < peak ? SmoothStep(start, peak, u) : 1f - SmoothStep(peak, end, u);
        }

        private static ClickPose BasePose(CatRig r)
        {
            ClickPose p = new ClickPose();
            p.Hip = r.Pelvis; p.Chest = r.Chest; p.Head = r.Head;
            p.FootA = r.Legs[0].Paw; p.FootB = r.Legs[1].Paw;
            p.PawA = r.Legs[2].Paw; p.PawB = r.Legs[3].Paw;
            p.BendA = r.Legs[2].Knee; p.BendB = r.Legs[3].Knee;
            p.TailMid = r.Tail[3]; p.TailTip = r.Tail[5];
            p.Gaze = r.FaceSideShift * 2.9f;
            return p;
        }

        private static ClickPose Gesture(CatAction action, float u, float d)
        {
            ClickPose p = new ClickPose();
            p.Weight = 1f;
            float prep = Pulse(u, 0f, 0.14f, 0.3f);
            float flick = (float)Math.Sin((u - 0.12f) * 2 * Math.PI);
            if (action == CatAction.LeftClick)
            {
                // A play bow, then the nearer forepaw reaches out and plants before the shoulders.
                float reach = SmoothStep(0.13f, 0.34f, u) * (1f - SmoothStep(0.48f, 0.81f, u));
                float lift = Pulse(u, 0.01f, 0.2f, 0.34f) * 14f + Pulse(u, 0.43f, 0.59f, 0.82f) * 7f;
                float bounce = Pulse(u, 0.38f, 0.59f, 0.82f);
                p.Hip = new PointF(-11*d, -14 - 4*reach + 2*prep);
                p.Chest = new PointF((6 + 8*reach - 4*prep)*d, -13 + 4*reach - 3*bounce);
                p.Head = new PointF((12 + 7*reach - 5*prep)*d, -26 + 8*reach - 3*bounce);
                p.FootA = new PointF(-19*d, -2); p.FootB = new PointF(-8*d, -2);
                p.PawA = new PointF((5 + 4*reach)*d, -2);
                p.BendA = new PointF(3*d, -8);
                p.PawB = new PointF((17 + 18*reach)*d, -3 - lift);
                p.BendB = new PointF((11 + 13*reach)*d, -6 - lift*0.52f);
                p.TailMid = new PointF((-28 + 6*reach)*d, -23 - 6*reach);
                p.TailTip = new PointF((-18 + 6*flick)*d, -36 - 4*reach);
                p.Tilt = (9*reach - 11*prep - 5*bounce)*d;
                p.Gaze = 2.6f*d; p.Ear = 4*reach - 1.5f*bounce;
                p.Squint = Pulse(u, 0.29f, 0.36f, 0.5f);
            }
            else if (action == CatAction.RightClick)
            {
                // Wrist leads two beats of a wave. The head tilts away to clear the raised paw.
                float up = SmoothStep(0.07f, 0.31f, u) * (1f - SmoothStep(0.64f, 0.84f, u));
                float wave = (float)Math.Sin((u-0.29f)*Math.PI*9.5f) * up;
                p.Hip = new PointF(-2*d, -9);
                p.Chest = new PointF(-3*d, -22 + 3*prep - 2*up);
                p.Head = new PointF((-2 - 4*up)*d, -33 + 5*prep - 2*up + wave);
                p.FootA = new PointF(-10*d, -2); p.FootB = new PointF(6*d, -2);
                p.PawA = new PointF(-6*d, -3); p.BendA = new PointF(-7*d, -13);
                p.PawB = new PointF((5 + 12*up + 4*wave)*d, -3 - 33*up + 2*wave);
                p.BendB = new PointF((6 + 7*up + wave)*d, -13 - 8*up);
                p.TailMid = new PointF(-23*d, -9 - 3*flick);
                p.TailTip = new PointF((-21 - 3*flick)*d, -22 + 3*flick);
                p.Tilt = (-17*up + 4*wave)*d; p.PadsB = up;
                p.Squint = Pulse(u, 0.29f, 0.39f, 0.64f); p.Smile = up;
                p.Ear = 1.8f*wave;
            }
            else
            {
                // Compress on the ground, take a ballistic leap and tuck the hind feet in flight.
                float air = JumpArc(u);
                float stretch = SmoothStep(0.16f, 0.35f, u) * (1f-SmoothStep(0.56f, 0.74f, u));
                float compression = prep + Pulse(u, 0.66f, 0.76f, 0.9f);
                float y = -21f*air;
                p.Hip = new PointF(0, y-11 + compression*3);
                p.Chest = new PointF(0, y-21 + compression*7 - 3*air);
                p.Head = new PointF(0, y-32 + compression*9 - 4*air);
                p.FootA = new PointF(-8 - 3*air, y-2 - 3*air);
                p.FootB = new PointF(8 + 3*air, y-2 - 2*air);
                p.PawA = new PointF(-5 - 14*stretch, y-3 - 35*stretch);
                p.PawB = new PointF(-p.PawA.X, p.PawA.Y);
                p.BendA = new PointF(-7 - 8*stretch, y-12 - 13*stretch);
                p.BendB = new PointF(-p.BendA.X, p.BendA.Y);
                p.TailMid = new PointF((21 - 5*air)*d, y-8 + 4*flick);
                p.TailTip = new PointF((18 + 8*air)*d, y-21 + 11*air + 4*flick);
                p.PadsA = p.PadsB = stretch; p.Squint = stretch + compression;
                p.Smile = stretch; p.Ear = 4*compression - 1.5f*air;
            }
            return p;
        }

        private void DrawClick(Graphics g, CatState s)
        {
            float u = s.ClickProgress, d = s.ClickSide;
            ClickPose rest = BasePose(s.Rig);
            ClickPose pose = rest;
            if (CatState.IsClick(s.ClickOrigin))
            {
                pose.Blend(Gesture(s.ClickOrigin, s.PreviousProgress, s.PreviousSide),
                    SmoothStep(0f, 0.15f, s.PreviousProgress) * (1f-SmoothStep(0.78f, 1f, s.PreviousProgress)));
            }
            else if (s.ClickOrigin == CatAction.Sit || s.ClickOrigin == CatAction.Load)
            {
                pose = Gesture(CatAction.RightClick, 0f, -1f);
            }
            pose.Blend(Gesture(s.Action, u, d), SmoothStep(0f, 0.15f, u));
            pose.Blend(rest, SmoothStep(0.78f, 1f, u));
            if (pose.Weight < 0.001f) DrawRiggedLocomotionCat(g, s);
            else DrawClickBody(g, s, pose);
            DrawClickAccents(g, s.Action, u, d);
        }

        private void DrawClickBody(Graphics g, CatState s, ClickPose p)
        {
            float w = p.Weight;
            float r = 11f + 2.3f*w;
            PointF hip = p.Hip, chest = p.Chest;
            PointF spine = Lerp(hip, chest, 0.5f);
            spine.Y -= 2.5f;
            spine = Lerp(s.Rig.Waist, spine, w);
            PointF tailBase = Lerp(hip, p.TailMid, 0.55f);
            tailBase.Y += 3.5f;
            PointF curl = Lerp(p.TailMid, p.TailTip, 0.56f);
            curl.X += (p.TailMid.X < hip.X ? -2 : 2);
            PointF neck = Lerp(chest, p.Head, 0.65f);
            float pawR = 2f + 1.5f*w;
            // Rotate the projected ears toward the camera together with the head.
            CatRig rig = s.Rig;
            bool swap = rig.LeftEarTip.X > rig.RightEarTip.X;
            PointF leftTip = swap ? rig.RightEarTip : rig.LeftEarTip;
            PointF rightTip = swap ? rig.LeftEarTip : rig.RightEarTip;
            PointF leftA = swap ? rig.RightEarBaseB : rig.LeftEarBaseB;
            PointF leftB = swap ? rig.RightEarBaseA : rig.LeftEarBaseA;
            PointF rightA = swap ? rig.LeftEarBaseB : rig.RightEarBaseB;
            PointF rightB = swap ? rig.LeftEarBaseA : rig.RightEarBaseA;
            using (GraphicsPath tail = CreateTaperedRibbon(new[] { hip, tailBase, p.TailMid, curl, p.TailTip }, new[] { 3.5f, 3f, 2.65f, 2.3f, 1.9f }))
            using (GraphicsPath body = CreateTaperedRibbon(new[] { hip, spine, chest, neck }, new[] { 9f+w, 8.6f, 8.7f, 6.3f }))
            using (GraphicsPath legA = CreateTaperedRibbon(new[] { hip, p.FootA }, new[] { 5f, 2.2f+w}))
            using (GraphicsPath legB = CreateTaperedRibbon(new[] { hip, p.FootB }, new[] { 5f, 2.2f+w}))
            using (GraphicsPath armA = CreateTaperedRibbon(new[] { chest, p.BendA, p.PawA }, new[] { 4f, 3.2f, pawR+1.9f*p.PadsA}))
            using (GraphicsPath armB = CreateTaperedRibbon(new[] { chest, p.BendB, p.PawB }, new[] { 4f, 3.2f, pawR+1.9f*p.PadsB}))
            using (GraphicsPath head = new GraphicsPath(FillMode.Winding))
            using (GraphicsPath earL = CreateSmoothEar(
                Lerp(leftA, new PointF(p.Head.X-r+0.5f, p.Head.Y-2), w),
                Lerp(leftTip, new PointF(p.Head.X-r+0.5f-p.Ear*0.5f, p.Head.Y-17+p.Ear), w),
                Lerp(leftB, new PointF(p.Head.X-2, p.Head.Y-8), w)))
            using (GraphicsPath earR = CreateSmoothEar(
                Lerp(rightA, new PointF(p.Head.X+2, p.Head.Y-8), w),
                Lerp(rightTip, new PointF(p.Head.X+r-0.5f+p.Ear*0.5f, p.Head.Y-17+p.Ear), w),
                Lerp(rightB, new PointF(p.Head.X+r-0.5f, p.Head.Y-2), w)))
            using (Matrix face = new Matrix())
            {
                head.AddEllipse(-r, -9.5f-w, 2*r, 19+2*w);
                face.Translate(p.Head.X, p.Head.Y);
                face.Rotate(p.Tilt);
                head.Transform(face);
                using (Matrix rotation = new Matrix())
                {
                    rotation.RotateAt(p.Tilt, p.Head);
                    earL.Transform(rotation);
                    earR.Transform(rotation);
                }
                GraphicsPath[] parts = {tail, legA, legB, body, armA, armB, earL, earR, head};
                foreach (GraphicsPath part in parts) PaintWhiteOutline(g, part);
                Brush coat = CoatBrush(s.Coat);
                foreach (GraphicsPath part in parts) g.FillPath(coat, part);

                if (s.Coat == CatCoat.Orange)
                {
                    GraphicsState clip = g.Save();
                    g.SetClip(tail, CombineMode.Intersect);
                    g.DrawEllipse(_orangeStripePen, p.TailMid.X-3, p.TailMid.Y-3, 6, 6);
                    g.DrawEllipse(_orangeStripePen, curl.X-2.5f, curl.Y-2.5f, 5, 5);
                    g.Restore(clip);
                    if (s.Action != CatAction.LeftClick && w > 0.1f)
                    {
                        PointF belly = Lerp(hip, chest, 0.46f);
                        g.FillEllipse(_orangeCreamBrush, belly.X-5*w, belly.Y-6*w, 10*w, 12*w);
                    }
                    g.FillPath(coat, armA); g.FillPath(coat, armB);
                    DrawOrangeTorso(g, body, hip, spine, chest);
                    g.FillPath(coat, earL); g.FillPath(coat, earR);
                    g.FillPath(coat, head);
                }
                DrawPads(g, p.PawA, p.PadsA, s.Coat);
                DrawPads(g, p.PawB, p.PadsB, s.Coat);

                GraphicsState save = g.Save();
                g.MultiplyTransform(face);
                if (s.Coat == CatCoat.Orange) DrawMinimalForeheadStripes(g, 0, -8.6f);
                DrawSignatureEyes(g, s.Coat, p.Gaze, 0.4f, 4.6f+w*0.65f, s.LookX*0.45f, s.LookY*0.45f,
                    p.Squint>0.55f, false, false, false, w+(1f-w)*s.Rig.FaceVisibility);
                if (p.Smile > 0.5f)
                {
                    using (Pen mouth = new Pen(s.Coat == CatCoat.Black ? Color.White : OrangeEye, 1.1f))
                    {
                        g.DrawArc(mouth, -3f, 3, 3, 3, 0, 180);
                        g.DrawArc(mouth, 0, 3, 3, 3, 0, 180);
                    }
                }
                g.Restore(save);
            }
        }

        private static void DrawPads(Graphics g, PointF tip, float amount, CatCoat coat)
        {
            if (amount < 0.5f) return;
            int opacity = (int)(255*SmoothStep(0.5f, 1f, amount));
            if (coat == CatCoat.Orange)
            {
                using (Brush cream = new SolidBrush(Color.FromArgb(opacity, OrangeCream)))
                    g.FillEllipse(cream, tip.X-5, tip.Y-5, 10, 10);
            }
            Color pad = coat == CatCoat.Black ? Color.FromArgb(255, 148, 167) : Color.FromArgb(224, 91, 102);
            using (Brush pink = new SolidBrush(Color.FromArgb(opacity, pad)))
            {
                g.FillEllipse(pink, tip.X-2.45f, tip.Y-0.6f, 4.9f, 3.6f);
                for (int i=-1; i<=1; i++)
                    g.FillEllipse(pink, tip.X+2.65f*i-1.05f, tip.Y-3.9f+Math.Abs(i), 2.1f, 2.2f);
            }
        }

        private static void DrawClickAccents(Graphics g, CatAction action, float u, float d)
        {
            float start = action == CatAction.MiddleClick ? 0.25f : 0.30f;
            float t = (u-start) / (action == CatAction.LeftClick ? 0.43f : 0.54f);
            if (t <= 0 || t >= 1) return;
            float a = SmoothStep(0, 0.15f, t) * (1-SmoothStep(0.48f, 1, t));
            float drift = 1-(1-t)*(1-t);
            Color gold = Color.FromArgb(255, 184, 45);
            Color coral = Color.FromArgb(255, 105, 139);
            if (action == CatAction.LeftClick)
            {
                Spark(g, (38+9*drift)*d, -6-10*drift, 6*a, gold);
                Spark(g, (38+13*drift)*d, -3+3*drift, 3.3f*a, gold);
                Spark(g, (34+1*drift)*d, -8-14*drift, 3.4f*a, coral);
            }
            else if (action == CatAction.RightClick)
            {
                GraphicsState save = g.Save();
                g.TranslateTransform((19+6*drift)*d, -43-19*drift);
                g.RotateTransform(13*d);
                using (GraphicsPath heart = new GraphicsPath())
                using (Brush pink = new SolidBrush(Color.FromArgb((int)(255*a), coral)))
                using (Pen rim = new Pen(Color.FromArgb((int)(255*a), Color.White), 2.3f))
                {
                    heart.AddBezier(0, 6, -14, -3, -5, -10, 0, -4);
                    heart.AddBezier(0, -4, 5, -10, 14, -3, 0, 6);
                    g.DrawPath(rim, heart); g.FillPath(pink, heart);
                }
                g.Restore(save);
                Spark(g, (24+12*drift)*d, -36-9*drift, 3.5f*a, gold);
            }
            else
            {
                for (int side=-1; side<=1; side+=2)
                {
                    Spark(g, side*(20+14*drift), -57-13*drift+14*t*t, 5.4f*a, gold);
                    Spark(g, side*(23+17*drift), -48+12*t*t, 3.8f*a, side<0 ? coral : Color.Turquoise);
                    Spark(g, side*(13+9*drift), -60-19*drift+4*t*t, 3*a, gold);
                }
            }
        }

        private static void Spark(Graphics g, float x, float y, float r, Color color)
        {
            if (r < 0.7f) return;
            float k = r*0.29f;
            PointF[] points = { new PointF(x, y-r), new PointF(x+k, y-k), new PointF(x+r*0.8f, y),
                new PointF(x+k, y+k), new PointF(x, y+r), new PointF(x-k, y+k),
                new PointF(x-r*0.8f, y), new PointF(x-k, y-k) };
            using (Pen rim = new Pen(Color.White, Math.Min(2.2f, r*0.5f)))
            using (Brush fill = new SolidBrush(color))
            {
                rim.LineJoin = LineJoin.Round;
                g.DrawPolygon(rim, points); g.FillPolygon(fill, points);
            }
        }
    }
}
