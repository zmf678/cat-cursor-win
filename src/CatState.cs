using System;

namespace CatCursorWin
{
    internal enum CatCoat
    {
        Black = 0,
        Orange = 1,
        Doro = 2,
        Frog = 3,
        PawBlack, PawOrange, PawWhite, PawCalico, PawSilver, PawTabby, PawSiamese, Doro3D, Phoebe3D, Nuonuo3D, Songbao3D
    }

    internal enum FollowMode
    {
        Companion = 0,
        Sticky = 1
    }

    internal enum CatAction
    {
        Idle,
        Walk,
        Run,
        Sit,
        LieDown,
        Sleep,
        WakeUp,
        LeftClick,
        RightClick,
        MiddleClick,
        Drag,
        Scroll,
        Load,
        ShakeGently,
        ShakeHard,
        Meow,
        Laugh,
        Pounce, Wash, Knead, Scratch, Butterfly, Pet, Turn,
        PhoebeWow, PhoebeChirp, PhoebeBa,
        DoroHello, DoroCheer, DoroOrange,
        NuoCall, NuoDance, NuoTurn,
        NuoOriginal, NuoBright, NuoGentle, NuoSleepy, NuoExcited, NuoLong, NuoAsk, NuoSurprise, NuoCurious, NuoQuiet,
        SongPromise, SongSticker, SongOkay, SongComfort, SongFollow
    }

    internal sealed class CatState
    {
        public CatCoat Coat = CatCoat.Black;
        public bool IsDoro3D { get { return Coat == CatCoat.Doro3D; } }
        public bool IsPhoebe { get { return Coat == CatCoat.Phoebe3D; } }
        public bool IsDoro { get { return IsDoro3D || Coat == CatCoat.Doro; } }
        public bool IsSongbao { get { return Coat == CatCoat.Songbao3D; } }
        public bool HasVoice { get { return IsBiped || IsSongbao; } }
        public bool IsNuonuo { get { return Coat == CatCoat.Nuonuo3D; } }
        public bool IsBiped { get { return IsDoro3D || IsPhoebe || IsNuonuo; } }
        public bool Is3D { get { return Coat >= CatCoat.PawBlack; } }
        public int FurIndex { get { return (int)Coat - (int)CatCoat.PawBlack; } }
        public CatCoat Random3D(Random rng)
        {
            int next = rng.Next(Is3D && !HasVoice ? 6 : 7);
            if (Is3D && next >= FurIndex) next++;
            return CatCoat.PawBlack + next;
        }
        public FollowMode Mode = FollowMode.Companion;
        public float Scale = 1.0f;
        public bool SoundEnabled = true;
        public bool ShowBones = false;
        internal bool OnStage;

        public readonly CatRig Rig = new CatRig();

        // Screen coordinates (physical pixels)
        public float X;
        public float Y;
        public float VelX;
        public float VelY;

        // Smooth 360-degree heading
        public float HeadingRad = 0.25f;
        public float Facing = 1.0f;
        public float FrogYaw = -0.86f;
        private float _frogSpin;

        private void UpdateFrogHeading(float dt, float speed)
        {
            float goal = speed > 32f ? (float)Math.Atan2(VelX,VelY) : 0.84f*Facing;
            float delta = NormalizeAngle(goal-FrogYaw);
            if (Math.Abs(delta)>2.93f && Math.Abs(_frogSpin)>1f)
                delta = Math.Sign(_frogSpin)*Math.Abs(delta);
            float target = Math.Max(-9f,Math.Min(9f,delta*10.5f));
            _frogSpin += (target-_frogSpin)*(1f-(float)Math.Exp(-dt*25f));
            FrogYaw = NormalizeAngle(FrogYaw + _frogSpin*dt);
        }
        public float LookX;
        public float LookY;

        // Smooth blends & elastic spring squash/stretch
        public float SpeedBlend;
        public float RunBlend;
        public float SquashX = 1.0f;
        public float SquashY = 1.0f;
        private float _squashVelX;
        private float _squashVelY;

        // Multi-phase click animation state
        public float ClickDuration = 0.44f;
        public float ClickProgress; // 0..1 smooth normalized progress
        public int ClickPulseCount;
        public float ClickSide = 1f;
        public CatAction ClickOrigin;
        public float PreviousProgress;
        public float PreviousSide;
        public bool IsClicking
        {
            get { return IsClick(Action); }
        }

        public static bool IsClick(CatAction action)
        {
            return action == CatAction.LeftClick || action == CatAction.RightClick || action == CatAction.MiddleClick;
        }

        // Smooth kinetic scroll physics (curl-in -> momentum roll -> uncurl-out)
        public float RollAngle;
        public float RollVel;
        public float ScrollCurl; // 0 = standing, 1 = full furball
        public float ScrollDir = 1.0f;
        private float _scrollHoldTimer;

        // Smooth transition weights
        public float ActionBlend = 1.0f;

        public CatAction Action = CatAction.Idle;
        public float ActionTime;
        public float ActionLockTimer;
        public float TotalTime;
        public float WalkPhase;
        public float TailPhase;
        public float HairSwing;
        private float _hairVelocity;
        private float _previousSpeed;
        public float MeowBubbleTimer;
        internal int DoroCue = -1;
        internal bool DoroPreview;
        internal string DoroWords;
        internal float DoroMouth;
        public const float LaughDuration = 14.77f;
        public int LaughNumber;
        private bool _manualLaugh;
        private bool _laughedThisIdle;
        private float _laughCooldown;

        private void StartLaugh(bool manual)
        {
            Action = CatAction.Laugh;
            ActionTime = ActionLockTimer = MeowBubbleTimer = 0f;
            LaughNumber++;
            _manualLaugh = manual;
            _laughedThisIdle = true;
            _laughCooldown = 45f;
            _wasSleeping = false;
        }

        public bool IsBlinking;
        private float _blinkCountdown = 3.0f;
        private float _blinkElapsed;

        private int _rapidClicks;
        private float _rapidClickWindow;

        private bool _initialized;
        private bool _wasSleeping;
        private bool _isMovingToCursor;
        private readonly Random _rng = new Random();

        public event Action OnMeowRequested;

        public void InitializeAt(float x, float y)
        {
            X = x + 32f;
            Y = y + 26f;
            _initialized = true;
            DoroCue = -1;
            DoroPreview = false;
            DoroWords = null;
            DoroMouth = 0;
        }

        public void ImpulseSquash(float targetX, float targetY, float velX, float velY)
        {
            SquashX = targetX;
            SquashY = targetY;
            _squashVelX = velX;
            _squashVelY = velY;
        }

        private void BeginClick(CatAction action, float direction)
        {
            ClickOrigin = Action;
            PreviousProgress = ClickProgress;
            PreviousSide = ClickSide;
            ClickSide = direction < 0f ? -1f : 1f;
            Action = action;
            ClickDuration = action == CatAction.LeftClick ? 0.46f : action == CatAction.RightClick ? 0.72f : 0.69f;
            if (Coat == CatCoat.Frog && action == CatAction.RightClick) ClickDuration = 1.1f;
            ActionLockTimer = ClickDuration;
            ActionTime = ClickProgress = ActionBlend = 0f;
            ClickPulseCount++;
            _wasSleeping = false;
        }

        public void TriggerDemoAction(CatAction action)
        {
            if (Coat == CatCoat.Doro)
            {
                if (action == CatAction.DoroHello) action=CatAction.Meow;
                if (action == CatAction.DoroCheer) action=CatAction.MiddleClick;
                if (action == CatAction.DoroOrange) action=CatAction.Sit;
                if (action == CatAction.Meow || action == CatAction.MiddleClick ||
                    action == CatAction.ShakeHard || action == CatAction.Sit)
                {
                    DoroPreview=true;
                    DoroCue=action==CatAction.Meow?0:action==CatAction.Sit?2:1;
                }
            }
            if (action == CatAction.Laugh)
            {
                if (Coat == CatCoat.Frog) StartLaugh(true);
                return;
            }
            if (IsClick(action))
            {
                BeginClick(action, Facing);
                return;
            }
            Action = action;
            ActionTime = 0f;
            ActionBlend = 0f;
            switch (action)
            {
                case CatAction.Sit:
                    ActionLockTimer = Coat == CatCoat.Doro ? 1.6f : .8f;
                    break;
                case CatAction.Drag:
                    ActionLockTimer = 1.45f;
                    break;
                case CatAction.Scroll:
                    ScrollDir = 1f;
                    RollVel = 20.0f;
                    _scrollHoldTimer = 0.95f;
                    ActionLockTimer = 1.25f;
                    ImpulseSquash(1.14f, 0.86f, 0f, 0f);
                    break;
                case CatAction.Load:
                    ActionLockTimer = 2.2f;
                    break;
                case CatAction.ShakeGently:
                    ActionLockTimer = 1.15f;
                    break;
                case CatAction.ShakeHard:
                    ActionLockTimer = 2.2f;
                    ImpulseSquash(1.22f, 0.78f, 0f, 0f);
                    RequestMeow(false);
                    break;
                case CatAction.Sleep:
                    ActionLockTimer = 3.2f;
                    break;
                case CatAction.Meow:
                    ActionLockTimer = 1.2f;
                    ImpulseSquash(0.90f, 1.14f, 0f, 0f);
                    RequestMeow(true);
                    break;
                default:
                    ActionLockTimer = 0.8f;
                    break;
            }
        }

        private void RequestMeow(bool showBubble)
        {
            if (Coat == CatCoat.Doro)
            {
                DoroCue=showBubble?0:1;
                return;
            }
            if (showBubble)
            {
                MeowBubbleTimer = 1.25f;
            }
            Action handler = OnMeowRequested;
            if (handler != null)
            {
                handler();
            }
        }

        private static float NormalizeAngle(float a)
        {
            while (a > (float)Math.PI) a -= (float)(Math.PI * 2.0);
            while (a < -(float)Math.PI) a += (float)(Math.PI * 2.0);
            return a;
        }

        public void Update(float dt, MouseSnapshot mouse)
        {
            if (!_initialized)
            {
                InitializeAt(mouse.CursorX, mouse.CursorY);
            }

            float elapsed = dt;
            dt = Math.Min(dt, 0.04f);
            if (_laughCooldown > 0) _laughCooldown -= elapsed;
            if (mouse.IdleSeconds < 0.3f) _laughedThisIdle = false;
            TotalTime += dt;
            ActionTime += Action == CatAction.Laugh ? elapsed : dt;
            ActionBlend = Math.Min(1f, ActionBlend + dt * 9.5f);
            TailPhase += dt * (Action == CatAction.Run ? 9.5f : Action == CatAction.Walk ? 5.8f : 2.5f);

            if (MeowBubbleTimer > 0f)
            {
                MeowBubbleTimer = Math.Max(0f, MeowBubbleTimer - dt);
            }
            if (ActionLockTimer > 0f)
            {
                ActionLockTimer = Math.Max(0f, ActionLockTimer - dt);
            }

            // Second-order damped spring for juicy elastic squash & stretch
            const float springK = 210f;
            const float damping = 18.5f;
            _squashVelX += ((1f - SquashX) * springK - _squashVelX * damping) * dt;
            _squashVelY += ((1f - SquashY) * springK - _squashVelY * damping) * dt;
            SquashX = Math.Max(0.72f, Math.Min(1.32f, SquashX + _squashVelX * dt));
            SquashY = Math.Max(0.72f, Math.Min(1.32f, SquashY + _squashVelY * dt));

            // Update scroll momentum & smooth curl-in / uncurl-out every frame
            if (_scrollHoldTimer > 0f)
            {
                _scrollHoldTimer = Math.Max(0f, _scrollHoldTimer - dt);
                ScrollCurl += (1f - ScrollCurl) * Math.Min(1f, dt * 18f);
            }
            else
            {
                ScrollCurl += (0f - ScrollCurl) * Math.Min(1f, dt * 11f);
                if (ScrollCurl < 0.01f) ScrollCurl = 0f;
            }

            if (Math.Abs(RollVel) > 0.05f)
            {
                RollAngle += RollVel * dt;
                // Smooth exponential angular friction
                float drag = (float)Math.Exp(-dt * (_scrollHoldTimer > 0f ? 2.8f : 5.6f));
                RollVel *= drag;
            }
            else
            {
                RollVel = 0f;
            }

            // Normalized progress for click animations
            if (IsClicking)
            {
                ClickProgress = Math.Max(0f, Math.Min(1f, ActionTime / Math.Max(0.15f, ClickDuration)));
            }

            UpdateBlink(dt);

            if (_rapidClickWindow > 0f)
            {
                _rapidClickWindow -= dt;
                if (_rapidClickWindow <= 0f) _rapidClicks = 0;
            }

            // Stable non-oscillating target with hysteresis deadzone
            float targetX = mouse.CursorX;
            float targetY = mouse.CursorY + 12f * Scale;
            if (Mode == FollowMode.Sticky)
            {
                targetX = mouse.CursorX + 26f * Scale;
                targetY = mouse.CursorY + 24f * Scale;
            }

            float toTargetX = targetX - X;
            float toTargetY = targetY - Y;
            float dist = (float)Math.Sqrt(toTargetX * toTargetX + toTargetY * toTargetY);

            bool frozenPos = (Action == CatAction.ShakeHard && ActionLockTimer > 0.35f);
            if (OnStage)
            {
                VelX = VelY = 0;
                _isMovingToCursor = false;
            }
            else if (!frozenPos)
            {
                if (Mode == FollowMode.Sticky)
                {
                    float k = 1f - (float)Math.Exp(-dt * 22f);
                    float nextX = X + toTargetX * k;
                    float nextY = Y + toTargetY * k;
                    VelX = (nextX - X) / Math.Max(dt, 0.001f);
                    VelY = (nextY - Y) / Math.Max(dt, 0.001f);
                    X = nextX;
                    Y = nextY;
                }
                else
                {
                    float stopRadius = 36f * Scale;
                    float wakeRadius = 54f * Scale;
                    if (_isMovingToCursor)
                    {
                        if (dist <= stopRadius) _isMovingToCursor = false;
                    }
                    else
                    {
                        if (dist >= wakeRadius) _isMovingToCursor = true;
                    }

                    if (_isMovingToCursor && dist > stopRadius)
                    {
                        float maxSpeed = dist > 220f ? 840f : (dist > 100f ? 460f : 240f);
                        float desiredSpeed = Math.Min(maxSpeed, (dist - stopRadius) * 5.4f + 48f);
                        float dirX = toTargetX / dist;
                        float dirY = toTargetY / dist;
                        float desiredVx = dirX * desiredSpeed;
                        float desiredVy = dirY * desiredSpeed;
                        float accel = 1f - (float)Math.Exp(-dt * 12.5f);
                        VelX += (desiredVx - VelX) * accel;
                        VelY += (desiredVy - VelY) * accel;
                    }
                    else
                    {
                        float damp = 1f - (float)Math.Exp(-dt * 14.5f);
                        VelX += (0f - VelX) * damp;
                        VelY += (0f - VelY) * damp;
                        if (VelX * VelX + VelY * VelY < 4f)
                        {
                            VelX = 0f;
                            VelY = 0f;
                        }
                    }

                    X += VelX * dt;
                    Y += VelY * dt;
                }
            }
            else
            {
                VelX *= 0.85f;
                VelY *= 0.85f;
                _isMovingToCursor = false;
            }

            float moveSpeed = (float)Math.Sqrt(VelX * VelX + VelY * VelY);

            // A short, damped follow-through for the fringe and ribbon after a stop.
            _hairVelocity += Math.Max(-65f, Math.Min(65f, (_previousSpeed - moveSpeed) * 0.32f));
            _previousSpeed = moveSpeed;
            _hairVelocity += (-165f * HairSwing - 13f * _hairVelocity) * dt;
            HairSwing = Math.Max(-4f, Math.Min(4f, HairSwing + _hairVelocity * dt));

            // Smooth 360-degree heading interpolation
            float prevHeading = HeadingRad;
            float targetHeading = HeadingRad;
            if (moveSpeed > 42f)
            {
                targetHeading = (float)Math.Atan2(VelY, VelX);
            }
            else if (Action == CatAction.Idle)
            {
                float cdx = mouse.CursorX - X;
                float cdy = mouse.CursorY - Y;
                float cdist2 = cdx * cdx + cdy * cdy;
                if (cdist2 > (56f * Scale) * (56f * Scale))
                {
                    targetHeading = (float)Math.Atan2(cdy, cdx);
                }
            }

            float deltaAngle = NormalizeAngle(targetHeading - HeadingRad);
            HeadingRad = NormalizeAngle(HeadingRad + deltaAngle * (1f - (float)Math.Exp(-dt * 11f)));
            float angularVel = NormalizeAngle(HeadingRad - prevHeading) / Math.Max(dt, 0.001f);

            if (moveSpeed > 42f)
            {
                if (Math.Cos(HeadingRad) > 0.25) Facing = 1f;
                else if (Math.Cos(HeadingRad) < -0.25) Facing = -1f;
            }

            if (Coat == CatCoat.Frog) UpdateFrogHeading(dt, moveSpeed);

            // Smooth damped eye gaze toward cursor
            float curDx = mouse.CursorX - X;
            float curDy = mouse.CursorY - (Y - 24f * Scale);
            float goalLookX = Math.Max(-1f, Math.Min(1f, curDx / 75f));
            float goalLookY = Math.Max(-1f, Math.Min(1f, curDy / 75f));
            float lookLerp = 1f - (float)Math.Exp(-dt * 15f);
            LookX += (goalLookX - LookX) * lookLerp;
            LookY += (goalLookY - LookY) * lookLerp;

            // Smooth speed & gallop blend
            float targetSpeedBlend = Math.Max(0f, Math.Min(1f, (moveSpeed - 18f) / 105f));
            float targetRunBlend = Math.Max(0f, Math.Min(1f, (moveSpeed - 200f) / 180f));
            SpeedBlend += (targetSpeedBlend - SpeedBlend) * (1f - (float)Math.Exp(-dt * 11f));
            RunBlend += (targetRunBlend - RunBlend) * (1f - (float)Math.Exp(-dt * 9f));

            if (SpeedBlend > 0.03f)
            {
                WalkPhase += dt * (9.8f + RunBlend * 9.8f);
            }

            Rig.UpdateTailSpring(dt, angularVel, moveSpeed, TotalTime);
            Rig.BuildLocomotionPose(HeadingRad, WalkPhase, RunBlend, SpeedBlend, TotalTime, SquashX, SquashY);

            // --- Interactive triggers ---
            if (mouse.MiddleClicked || mouse.RightClicked || mouse.LeftClicked)
            {
                CatAction click = mouse.MiddleClicked ? CatAction.MiddleClick :
                                  mouse.RightClicked ? CatAction.RightClick : CatAction.LeftClick;
                // Keep the strike on one side even if the pointer crosses the cat mid-swing.
                BeginClick(click, Math.Abs(curDx) > 4f * Scale ? curDx : Facing);
                if (click == CatAction.MiddleClick) RequestMeow(false);
                if (click == CatAction.LeftClick)
                {
                    _rapidClickWindow = 1f;
                    if (++_rapidClicks >= 5)
                    {
                        _rapidClicks = 0;
                        RequestMeow(true);
                    }
                }
                return;
            }

            if (mouse.ShakeHard)
            {
                Action = CatAction.ShakeHard;
                ActionTime = 0f;
                ActionBlend = 0f;
                ActionLockTimer = 2.0f;
                ImpulseSquash(1.22f, 0.78f, 0f, 0f);
                RequestMeow(false);
                _wasSleeping = false;
                return;
            }

            if (mouse.ShakeGentle && Action != CatAction.ShakeHard)
            {
                Action = CatAction.ShakeGently;
                ActionTime = 0f;
                ActionBlend = 0f;
                ActionLockTimer = 0.90f;
                _wasSleeping = false;
                return;
            }

            if (mouse.VolumePressed && Action != CatAction.ShakeHard)
            {
                if (Coat == CatCoat.Frog)
                {
                    StartLaugh(true);
                    return;
                }
                Action = CatAction.Meow;
                ActionTime = 0f;
                ActionBlend = 0f;
                ActionLockTimer = 0.95f;
                ImpulseSquash(0.90f, 1.14f, 0f, 0f);
                RequestMeow(true);
                _wasSleeping = false;
                return;
            }

            if (mouse.ScrollDelta != 0 && Action != CatAction.ShakeHard)
            {
                ScrollDir = mouse.ScrollDelta > 0 ? 1f : -1f;
                if (Action != CatAction.Scroll)
                {
                    Action = CatAction.Scroll;
                    ActionTime = 0f;
                    ActionBlend = 0f;
                    ImpulseSquash(1.14f, 0.86f, 0f, 0f);
                }
                // Add real angular impulse per wheel notch (clamped for visual readability)
                float impulse = mouse.ScrollDelta * 13.5f;
                RollVel = Math.Max(-34f, Math.Min(34f, RollVel + impulse));
                _scrollHoldTimer = 0.48f;
                ActionLockTimer = 0.72f;
                _wasSleeping = false;
                return;
            }

            if (Action == CatAction.Laugh)
            {
                if (Coat == CatCoat.Frog && ActionTime < LaughDuration &&
                    (_manualLaugh || mouse.IdleSeconds > 0.15f) && !mouse.IsDragging) return;
                Action = CatAction.Idle;
                ActionTime = 0f;
            }

            // Let Scroll stay active smoothly until the cat finishes uncurling back to standing!
            if (Action == CatAction.Scroll)
            {
                if (_scrollHoldTimer > 0f || ScrollCurl > 0.08f || Math.Abs(RollVel) > 1.2f)
                {
                    return;
                }
                // Crisp elastic pop as cat uncurls back onto paws
                ImpulseSquash(0.90f, 1.12f, 0f, 0f);
            }

            if (ActionLockTimer > 0f)
            {
                return;
            }

            if (mouse.IsDragging)
            {
                if (Action != CatAction.Drag)
                {
                    Action = CatAction.Drag;
                    ActionTime = 0f;
                    ActionBlend = 0f;
                }
                _wasSleeping = false;
                return;
            }

            if (mouse.SystemBusy)
            {
                if (Action != CatAction.Load)
                {
                    Action = CatAction.Load;
                    ActionTime = 0f;
                    ActionBlend = 0f;
                }
                _wasSleeping = false;
                return;
            }

            if (moveSpeed > 32f)
            {
                if (_wasSleeping)
                {
                    _wasSleeping = false;
                    Action = CatAction.WakeUp;
                    ActionTime = 0f;
                    ActionBlend = 0f;
                    ActionLockTimer = 0.34f;
                    ImpulseSquash(1.14f, 0.88f, 0f, 0f);
                    return;
                }

                CatAction targetMove = RunBlend > 0.45f ? CatAction.Run : CatAction.Walk;
                if (Action != targetMove)
                {
                    Action = targetMove;
                    ActionTime = 0f;
                }
                return;
            }

            if (Coat == CatCoat.Frog && mouse.IdleSeconds >= 3.8f &&
                !_laughedThisIdle && _laughCooldown <= 0f && !mouse.LeftDown)
            {
                StartLaugh(false);
                return;
            }

            // Smooth rest progression: Idle -> Sit -> LieDown -> Sleep
            if (mouse.IdleSeconds >= 5.5f)
            {
                if (Action != CatAction.Sleep)
                {
                    Action = CatAction.Sleep;
                    ActionTime = 0f;
                    ActionBlend = 0f;
                }
                _wasSleeping = true;
            }
            else if (mouse.IdleSeconds >= 3.8f)
            {
                if (Action != CatAction.LieDown)
                {
                    Action = CatAction.LieDown;
                    ActionTime = 0f;
                    ActionBlend = 0f;
                }
                _wasSleeping = true;
            }
            else if (mouse.IdleSeconds >= 1.8f)
            {
                if (Action != CatAction.Sit)
                {
                    Action = CatAction.Sit;
                    ActionTime = 0f;
                    ActionBlend = 0f;
                }
            }
            else
            {
                if (Action != CatAction.Idle)
                {
                    Action = CatAction.Idle;
                    ActionTime = 0f;
                }
            }
        }

        private void UpdateBlink(float dt)
        {
            if (IsBlinking)
            {
                _blinkElapsed += dt;
                if (_blinkElapsed >= 0.12f)
                {
                    IsBlinking = false;
                    _blinkElapsed = 0f;
                    _blinkCountdown = 2.4f + (float)_rng.NextDouble() * 3.4f;
                }
            }
            else
            {
                _blinkCountdown -= dt;
                if (_blinkCountdown <= 0f)
                {
                    IsBlinking = true;
                    _blinkElapsed = 0f;
                }
            }
        }
    }
}
