using System;
using System.Drawing;

namespace CatCursorWin
{
    /// <summary>
    /// 2.5D articulated feline skeleton projected into local 2D screen coordinates (origin = ground center).
    /// Enables smooth 360-degree / 8-direction locomotion, curved organic spine, jointed limbs,
    /// and a 5-segment spring-simulated tail.
    /// </summary>
    internal sealed class CatRig
    {
        public struct Vec3
        {
            public float X; // forward (+) / backward (-) in cat local frame
            public float Y; // up (+) / down (-)
            public float Z; // right (+) / left (-)

            public Vec3(float x, float y, float z)
            {
                X = x;
                Y = y;
                Z = z;
            }
        }

        public struct Leg2D
        {
            public PointF Hip;
            public PointF Knee;
            public PointF Paw;
            public float Depth;
            public float BaseWidth;
            public float TipWidth;
        }

        // Projected 2D spine points (pelvis -> waist -> chest -> neck -> head)
        public PointF Pelvis;
        public PointF Waist;
        public PointF Chest;
        public PointF Neck;
        public PointF Head;
        public float HeadDepth;
        public float BodyDepth;

        // Ears in 2D
        public PointF LeftEarBaseA, LeftEarTip, LeftEarBaseB;
        public PointF RightEarBaseA, RightEarTip, RightEarBaseB;

        // 4 legs: 0=BackLeft, 1=BackRight, 2=FrontLeft, 3=FrontRight
        public readonly Leg2D[] Legs = new Leg2D[4];

        // 6-node smooth tail curve in 2D
        public readonly PointF[] Tail = new PointF[6];
        public float TailDepth;

        // Face center and visibility (false when cat faces directly away north)
        public PointF FaceCenter;
        public float FaceVisibility; // 0..1
        public float FaceSideShift;  // -1..1
        public float HeadRadiusX = 11.2f;
        public float HeadRadiusY = 9.8f;

        // Dynamic spring tail state (lateral & vertical lag)
        private float _tailSway;
        private float _tailSwayVel;

        public void UpdateTailSpring(float dt, float angularVel, float speed, float time)
        {
            float target = Math.Max(-10f, Math.Min(10f, -angularVel * 2.2f))
                         + (float)Math.Sin(time * (speed > 180f ? 8.5f : 3.2f)) * (speed > 180f ? 4.5f : 2.6f);
            float force = (target - _tailSway) * 28f - _tailSwayVel * 5.5f;
            _tailSwayVel += force * dt;
            _tailSway += _tailSwayVel * dt;
        }

        private PointF Project(Vec3 v, float cosY, float sinY, float pitchLift, out float depth)
        {
            // Rotate around Y axis by yaw heading:
            // yaw = 0 -> facing right (+X on screen), yaw = PI -> facing left (-X),
            // yaw = PI/2 -> facing toward viewer (front view), yaw = -PI/2 -> facing away (back view)
            float sx = v.X * cosY - v.Z * sinY;
            float sz = v.X * sinY + v.Z * cosY; // +sz = closer to viewer
            float sy = -v.Y + sz * pitchLift;
            depth = sz;
            return new PointF(sx, sy);
        }

        public void BuildLocomotionPose(float headingRad, float walkPhase, float runBlend, float speedBlend, float time, float squashX, float squashY)
        {
            float cosY = (float)Math.Cos(headingRad);
            float sinY = (float)Math.Sin(headingRad);
            const float pitchLift = 0.24f;

            // Gallop suspension bounce & spine flexion
            float hop = 0f;
            float spineFlex = 0f;
            float pitchBody = 0f;
            if (speedBlend > 0.02f)
            {
                float walkBob = Math.Abs((float)Math.Sin(walkPhase)) * 1.4f;
                float gallopBob = Math.Max(0f, (float)Math.Sin(walkPhase - 0.35f)) * 5.2f;
                hop = (walkBob * (1f - runBlend) + gallopBob * runBlend) * speedBlend;
                spineFlex = (float)Math.Cos(walkPhase) * (1.2f + runBlend * 3.8f) * speedBlend;
                pitchBody = (float)Math.Sin(walkPhase) * (1.0f + runBlend * 2.8f) * speedBlend;
            }
            float breath = (1f - speedBlend) * (float)Math.Sin(time * 2.4f) * 0.65f;

            // Sleek feline body proportions (in local 3D cat units)
            float halfLen = 13.5f + spineFlex * 0.45f;
            float bodyH = 14.5f + hop + breath;

            Vec3 vPelvis = new Vec3(-halfLen, bodyH - 0.6f - pitchBody * 0.4f, 0f);
            Vec3 vWaist = new Vec3(-1.5f, bodyH + 1.1f + spineFlex * 0.35f, 0f);
            Vec3 vChest = new Vec3(halfLen * 0.78f, bodyH + 0.5f + pitchBody * 0.4f, 0f);
            Vec3 vNeck = new Vec3(halfLen * 1.05f, bodyH + 5.8f + pitchBody * 0.3f, 0f);
            Vec3 vHead = new Vec3(halfLen * 1.18f + runBlend * 2.0f, bodyH + 12.2f - runBlend * 1.5f + breath * 0.5f, 0f);

            float d;
            Pelvis = Project(vPelvis, cosY, sinY, pitchLift, out d);
            Waist = Project(vWaist, cosY, sinY, pitchLift, out BodyDepth);
            Chest = Project(vChest, cosY, sinY, pitchLift, out d);
            Neck = Project(vNeck, cosY, sinY, pitchLift, out d);
            Head = Project(vHead, cosY, sinY, pitchLift, out HeadDepth);

            HeadRadiusX = 11.0f * squashX;
            HeadRadiusY = 9.5f * squashY;

            // 3D cone-silhouette ears: project ear base center & tip, then expand base perpendicular
            // to the projected axis so ears stay plump and symmetric at every angle across 360 degrees
            float earHalfBase = 4.7f * squashX;
            Vec3 leCenter3 = new Vec3(vHead.X + 0.5f, vHead.Y + 6.2f, -5.8f);
            Vec3 leTip3 = new Vec3(vHead.X + 1.2f, vHead.Y + 16.0f, -7.8f);
            Vec3 reCenter3 = new Vec3(vHead.X + 0.5f, vHead.Y + 6.2f, 5.8f);
            Vec3 reTip3 = new Vec3(vHead.X + 1.2f, vHead.Y + 16.0f, 7.8f);

            PointF leCenter2 = Project(leCenter3, cosY, sinY, pitchLift, out d);
            LeftEarTip = Project(leTip3, cosY, sinY, pitchLift, out d);
            ComputeConeEarBase(leCenter2, LeftEarTip, earHalfBase, out LeftEarBaseA, out LeftEarBaseB);

            PointF reCenter2 = Project(reCenter3, cosY, sinY, pitchLift, out d);
            RightEarTip = Project(reTip3, cosY, sinY, pitchLift, out d);
            ComputeConeEarBase(reCenter2, RightEarTip, earHalfBase, out RightEarBaseA, out RightEarBaseB);

            // Face visibility depends on how much +X (nose) faces viewer (+sinY) or sideways
            Vec3 vFace = new Vec3(vHead.X + 7.2f, vHead.Y - 0.6f, 0f);
            FaceCenter = Project(vFace, cosY, sinY, pitchLift, out d);
            // Smoothly show face in front, 3/4, and side-front views; hide when walking straight away (sinY < -0.58)
            FaceVisibility = Math.Max(0f, Math.Min(1f, (sinY + 0.65f) / 0.55f));
            FaceSideShift = cosY;

            // 4 articulated feline legs (hip -> knee -> paw)
            // Gait phases: walk = 4-beat diagonal, run = bounding paired front/rear!
            float[] phasesWalk = new float[] { 0f, (float)Math.PI, (float)(Math.PI * 0.5), (float)(Math.PI * 1.5) };
            float[] phasesRun = new float[] { 0f, 0.35f, (float)Math.PI, (float)(Math.PI + 0.35f) };
            float[] hipX = new float[] { -halfLen + 1.8f, -halfLen + 1.8f, halfLen * 0.72f, halfLen * 0.72f };
            float[] hipZ = new float[] { -4.4f, 4.4f, -4.2f, 4.2f };

            float stride = (5.8f + runBlend * 6.5f) * speedBlend;
            float lift = (3.4f + runBlend * 4.0f) * speedBlend;

            for (int i = 0; i < 4; i++)
            {
                bool isFront = i >= 2;
                float p = walkPhase + phasesWalk[i] * (1f - runBlend) + phasesRun[i] * runBlend;
                float swing = (float)Math.Sin(p) * stride;
                float pawLift = Math.Max(0f, -(float)Math.Cos(p)) * lift;

                Vec3 vHip = new Vec3(hipX[i], bodyH - 2.0f, hipZ[i]);
                // Natural feline joint bend: hind hock bends backward, front wrist bends subtly forward
                float kneeBend = isFront ? (1.4f + swing * 0.35f) : (-2.8f + swing * 0.35f);
                Vec3 vKnee = new Vec3(hipX[i] + kneeBend, (bodyH - 2.0f) * 0.50f + pawLift * 0.65f, hipZ[i]);
                Vec3 vPaw = new Vec3(hipX[i] + swing + (isFront ? 1.0f : -1.2f), 1.6f + pawLift, hipZ[i]);

                float dh, dk, dp;
                Leg2D leg = new Leg2D();
                leg.Hip = Project(vHip, cosY, sinY, pitchLift, out dh);
                leg.Knee = Project(vKnee, cosY, sinY, pitchLift, out dk);
                leg.Paw = Project(vPaw, cosY, sinY, pitchLift, out dp);
                leg.Depth = (dh + dp) * 0.5f;
                leg.BaseWidth = isFront ? 5.8f : 6.8f;
                leg.TipWidth = 3.8f;
                Legs[i] = leg;
            }

            // 6-node graceful upward-curving tapered tail (classic J/S feline curve).
            // In front/back views, curve gracefully outward beside the hip so tail never lines up behind an ear.
            float tailCurl = (float)Math.Sin(time * (speedBlend > 0.1f ? 7.5f : 2.8f)) * 2.2f;
            float tailStretch = runBlend * 4.5f;
            float frontAbs = Math.Abs(sinY);
            float sideBias = frontAbs * 14.5f;
            float heightDrop = frontAbs * 6.5f;
            Vec3[] t3 = new Vec3[]
            {
                new Vec3(vPelvis.X - 1.0f, vPelvis.Y + 1.5f, 0f),
                new Vec3(vPelvis.X - 7.5f - tailStretch * 0.4f, vPelvis.Y + 2.8f, _tailSway * 0.25f + sideBias * 0.40f),
                new Vec3(vPelvis.X - 13.5f - tailStretch * 0.8f, vPelvis.Y + 7.5f - runBlend * 3.0f - heightDrop * 0.35f, _tailSway * 0.55f + sideBias * 0.85f),
                new Vec3(vPelvis.X - 16.5f - tailStretch, vPelvis.Y + 14.5f - runBlend * 5.0f - heightDrop * 0.65f, _tailSway * 0.85f + tailCurl * 0.5f + sideBias * 1.15f),
                new Vec3(vPelvis.X - 14.5f - tailStretch * 0.8f, vPelvis.Y + 21.5f - runBlend * 6.0f - heightDrop * 0.85f, _tailSway + tailCurl + sideBias * 1.30f),
                new Vec3(vPelvis.X - 10.5f - tailStretch * 0.5f, vPelvis.Y + 25.5f - runBlend * 5.5f - heightDrop, _tailSway * 1.15f + tailCurl * 1.3f + sideBias * 1.20f)
            };

            float dtSum = 0f;
            for (int i = 0; i < 6; i++)
            {
                float td;
                Tail[i] = Project(t3[i], cosY, sinY, pitchLift, out td);
                dtSum += td;
            }
            TailDepth = dtSum / 6f;
        }

        private static void ComputeConeEarBase(PointF center, PointF tip, float halfBase, out PointF baseA, out PointF baseB)
        {
            float dx = tip.X - center.X;
            float dy = tip.Y - center.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f)
            {
                dx = 0f;
                dy = -1f;
                len = 1f;
            }
            // Perpendicular in 2D screen space
            float px = -dy / len;
            float py = dx / len;
            // Shift base slightly downward into the skull so ears merge seamlessly with head contour
            float sinkX = -(dx / len) * 2.2f;
            float sinkY = -(dy / len) * 2.2f;
            baseA = new PointF(center.X + sinkX + px * halfBase, center.Y + sinkY + py * halfBase);
            baseB = new PointF(center.X + sinkX - px * halfBase, center.Y + sinkY - py * halfBase);
        }
    }
}
