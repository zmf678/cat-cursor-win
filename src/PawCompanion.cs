using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using CatCursorWin.Paw;

namespace CatCursorWin
{
    // Only one animation clock runs. The panel and the desktop take turns displaying it.
    internal sealed partial class PawCompanion : IDisposable
    {
        internal static readonly string[] Names =
            { "黑猫", "橘猫", "Doro", "奶蛙", "黑猫", "橘猫", "爱心白", "三花", "银虎斑", "狸花", "暹罗", "Doro 3D", "菲比啾比", "糯糯", "松宝" };
        internal static readonly CatAction[] Actions = {
            CatAction.LeftClick, CatAction.RightClick, CatAction.MiddleClick, CatAction.Scroll, CatAction.Drag,
            CatAction.Load, CatAction.ShakeGently, CatAction.ShakeHard, CatAction.Sleep, CatAction.Meow,
            CatAction.Pounce, CatAction.Wash, CatAction.Knead, CatAction.Scratch, CatAction.Butterfly };
        internal static readonly string[] Labels =
            { "左爪", "右爪", "双爪", "翻滚", "毛线球", "加载", "转圈", "翻倒", "睡觉", "喵声",
              "飞扑", "洗脸", "踩奶", "挠耳", "扑蝶" };
        private static readonly string[] Commands =
            { "pawLeft", "pawRight", "pawBoth", "roll", "stretch", "loading", "purr360", "spinFall",
              "sleep", "meow", "pounce", "wash", "knead", "earScratch", "peekBug" };
        internal static readonly Rectangle StageArea = new Rectangle(0, 0, 320, 300);

        internal readonly Kitten Animal;

        internal PawCompanion(int? seed = null)
        {
            Animal = new Kitten(seed);
        }
        private Effects _effects;
        // A turntable preview rotates a copy of the very same animated pose.
        private double _turn = -1;
        internal Posture RenderPose
        {
            get
            {
                Posture pose = Animal.pose;
                ApplySpeech(ref pose);
                ApplyNuo(ref pose);
                PoseSongbao(ref pose);
                if (_turn >= 0) pose.yaw += Ease.Tau * Ease.Smooth(_turn / 2.90);
                return pose;
            }
        }
        private Cat _model;
        private bool _reset = true;
        private string _pending;
        private double _time, _fruitRoll;
        private float _unit;
        private Rectangle _area;
        private int _density;
        private float _stageLimit = 3;
        internal float StageLimit { get { return _stageLimit; } }
        private int _rapid;
        private double _lastLeft;
        internal string ActionName { get { return Animal.state ?? "idle"; } }

        internal void StopSound()
        {
            if (_effects != null) _effects.Stop();
        }

        internal void Reset()
        {
            _reset = true;
            _turn = -1;
            _pending = null;
            _line = null;
            _requestedLine = -1;
            _speakingPet = false;
            _nuoDemo=CatAction.Idle; _nuoActive=false;
            ClearSongbao();
            _stageLimit = 3;
            _rapid = 0;
            StopSound();
        }

        internal void Preview(CatAction action)
        {
            _turn = action == CatAction.Turn ? 0 : -1;
            _requestedLine = -1;
            _nuoDemo=CatAction.Idle;
            if (action == CatAction.NuoDance || action == CatAction.NuoTurn)
            {
                _nuoDemo=action;
                _nuoAge=0;
                _pending="idle";
                return;
            }
            if(action>=CatAction.NuoOriginal && action<=CatAction.NuoQuiet)
            {
                _requestedLine=action-CatAction.NuoOriginal;
                _pending="meow";
                return;
            }
            if(action>=CatAction.SongPromise && action<=CatAction.SongFollow)
            {
                _requestedLine=action-CatAction.SongPromise;
                _pending=_requestedLine==1?"pawBoth":_requestedLine==0?"pet":"meow";
                return;
            }
            if(action == CatAction.NuoCall)action=CatAction.Meow;
            if ((action >= CatAction.PhoebeWow && action <= CatAction.PhoebeBa) ||
                (action >= CatAction.DoroHello && action <= CatAction.DoroOrange))
            {
                _requestedLine = action >= CatAction.DoroHello ? action - CatAction.DoroHello : action - CatAction.PhoebeWow;
                _pending = _requestedLine==1 ? "pawBoth" : _requestedLine==2 ? "stretch" : "meow";
                return;
            }
            if (action == CatAction.Turn) { _pending = "walk"; return; }
            int i = Array.IndexOf(Actions, action);
            if (i >= 0) { _pending = Commands[i]; return; }
            switch (action)
            {
                case CatAction.Pet: _pending = "pet"; break;
                case CatAction.Idle: _pending = "idle"; break;
                case CatAction.Walk: _pending = "walk"; break;
                case CatAction.Run: _pending = "run"; break;
                case CatAction.LieDown: _pending = "lieDown"; break;
                case CatAction.WakeUp: _pending = "wake"; break;
                default: _pending = "sit"; break;
            }
        }

        internal void Step(CatState settings, MouseSnapshot mouse, Rectangle area, float unit,
            double time, double dt, bool stage, bool audible)
        {
            bool reset = _reset || _area != area || Math.Abs(_unit - unit) > .001;
            if (reset) _rapid = 0;
            _reset = false;
            _area = area;
            _unit = unit;
            _time = time;
            int press = mouse.MiddleClicked ? 3 : (mouse.LeftClicked ? 1 : 0) | (mouse.RightClicked ? 2 : 0);
            bool meow = mouse.VolumePressed;
            if (mouse.LeftClicked)
            {
                if (time - _lastLeft > 1) _rapid = 0;
                if (++_rapid >= 5) { meow = true; _rapid = 0; }
                _lastLeft = time;
            }
            var frame = new FrameInput {
                x = mouse.CursorX - area.Left, y = mouse.CursorY - area.Top,
                unit = unit, width = area.Width, height = area.Height, dt = dt, time = time,
                songbao = settings.IsSongbao, reset = reset, stage = stage, sticky = !stage && settings.Mode == FollowMode.Sticky,
                fastRest = false, toy = CursorToys.Laser, toyReaction = stage && mouse.ChasingDot,
                press = press, scroll = mouse.ScrollDelta, volume = meow ? 1 : 0,
                grab = mouse.IsDragging, busy = mouse.SystemBusy, demo = _pending
            };
            _pending = null;
            double oldX=Animal.x, oldY=Animal.y;
            string before = reset ? null : Animal.state;
            Animal.Step(frame);
            AdvanceNuo(settings,frame);
            _songPanel=frame.stage && !frame.toyReaction;
            bool speak = StepSpeech(settings, before, frame.demo);
            if (reset || !settings.HasVoice || Animal.pose.stretch < .02) _fruitRoll=0;
            else
            {
                double travel=((Animal.x-oldX)*Math.Sin(Animal.pose.yaw)
                    +(Animal.y-oldY)*Math.Cos(Animal.pose.yaw))/unit;
                _fruitRoll=Ease.Delta(_fruitRoll+Ease.Bound(travel/11.2,-14*dt,14*dt));
                if (Math.Abs(travel)<8*dt) _fruitRoll*=Math.Exp(-5*dt);
            }
            if (_turn >= 0)
            {
                _turn += dt;
                if (Animal.state != "walk" || _turn >= 2.90) _turn = -1;
            }
            if (stage)
            {
                // Reserve room above the head for a leap, stars or a speech bubble.
                Posture p = RenderPose;
                double rise = p.offset.y + p.head.y * .93 + 36 + 28 * p.call + 12 * p.hearts;
                if (Animal.state == "pounce") rise = Math.Max(rise, 134);
                if (Animal.state == "meow") rise = Math.Max(rise, 128);
                if(settings.IsSongbao) rise=Math.Max(98+(p.songRolling?0:p.offset.y),p.sticker>0?109:0);
                else if (_line != null) rise = Math.Max(rise, 132 + p.offset.y);
                float target = (float)(195 / Math.Max(75, rise));
                _stageLimit = (float)Ease.Mix(_stageLimit, target, Ease.Follow(target < _stageLimit ? 22 : 6, dt));
            }
            if (!audible || !settings.SoundEnabled)
            {
                StopSound();
                return;
            }
            EnsureEffects();
            if (settings.HasVoice)
            {
                if (speak) _effects.Speak(_line);
                else if (_line == null && !settings.IsSongbao)
                {
                    // Keep non-vocal impact/rolling effects without interrupting a line.
                    bool roll = settings.IsDoro3D && Animal.state == "roll";
                    if (settings.IsDoro3D || Animal.hit > 0)
                        _effects.Step(roll ? "roll" : "idle", time, false, Animal.hit, false);
                }
                return;
            }
            _effects.Step(Animal.state, time, settings.FurIndex == 1, Animal.hit, Animal.voice);
        }

        private Cat Model(int density)
        {
            if (_model == null || _density != density)
            {
                if (_model != null) _model.Dispose();
                _model = new Cat(density);
                _density = density;
            }
            _model.FruitRoll = _fruitRoll;
            return _model;
        }

        internal static int CanvasSide(float unit)
        {
            return Math.Max(176, (int)Math.Ceiling(224 * unit));
        }

        // Render straight into the top-down, square, premultiplied window DIB.
        internal Point RenderDesktop(LayeredSurface surface, CatState state)
        {
            int side = surface.Width;
            if (side != surface.Height) throw new ArgumentException("Square DIB required");
            double x = Animal.x + _area.Left;
            double y = Animal.y + _area.Top;
            int left = (int)Math.Round(x - side * .5);
            int top = (int)Math.Round(y - side * .7);
            float cx = (float)(x - left), cy = (float)(y - top);

            using (Graphics g = Graphics.FromImage(surface.Bitmap))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                Cat cat = Model(state.IsNuonuo ? (_unit > 2.4f ? 4 : 3) : _unit > 1.85f ? 3 : 2);
                cat.DrawDirect(surface.Pixels, side, g, cx, cy, _unit, state.FurIndex, RenderPose, _time);
                if (state.ShowBones)
                {
                    g.ResetTransform();
                    g.TranslateTransform(cx, cy);
                    g.ScaleTransform(_unit, _unit);
                    cat.DrawSkeleton(g);
                }
            }
            return new Point(left, top);
        }

        internal void RenderStage(Graphics g, CatState state, float x, float y, float scale)
        {
            GraphicsState saved = g.Save();
            g.TranslateTransform(x, y);
            g.ScaleTransform(scale, scale);
            var cat = Model(3);
            cat.Draw(g, state.FurIndex, _reset ? Moves.Sit(1, false) : RenderPose, _time);
            if (state.ShowBones) cat.DrawSkeleton(g);
            g.Restore(saved);
        }

        public void Dispose()
        {
            if (_model != null) _model.Dispose();
            if (_effects != null) _effects.Dispose();
        }
    }
}

namespace CatCursorWin.Paw
{
    // Only the animation identifiers are needed. No cursor replacement or OS hooks.
    internal static class CursorToys
    {
        public const int Default = 0, Laser = 1, Fish = 2, Yarn = 3, Feather = 4, Mouse = 5;
    }

    internal sealed partial class Cat
    {
        internal void DrawSkeleton(Graphics g)
        {
            using (var bone = new Pen(Color.FromArgb(215, 0, 195, 235), 1.2f))
            using (var joint = new SolidBrush(Color.FromArgb(245, 255, 77, 103)))
            {
                Action<V, V> link = delegate(V a, V b)
                {
                    g.DrawLine(bone, (float)a.x, (float)a.y, (float)b.x, (float)b.y);
                    g.FillEllipse(joint, (float)b.x - 1.6f, (float)b.y - 1.6f, 3.2f, 3.2f);
                };
                if(Biped) { link(head,neckJoint); link(neckJoint,chest); }
                else link(head,chest);
                link(chest, hips);
                if(!Biped) link(hips, tail[0]);
                for (int i = 1; i <= (Biped ? 0 : Segments); i++)
                    g.DrawLine(bone, (float)tail[i-1].x, (float)tail[i-1].y, (float)tail[i].x, (float)tail[i].y);
                for (int i = 0; i < 4; i++)
                {
                    link(i < 2 ? chest : hips, mounts[i]);
                    link(mounts[i], knees[i]);
                    link(knees[i], paws[i]);
                }
            }
        }
    }
}
