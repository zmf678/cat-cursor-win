using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CatCursorWin
{
    internal sealed partial class SettingsPopupForm : Form
    {
        private const int PanelWidth = 700, PanelHeight = 556;
        private static readonly Color Ink = Color.FromArgb(41, 37, 54);
        private static readonly Color Muted = Color.FromArgb(104, 99, 118);
        private static readonly Color Line = Color.FromArgb(228, 225, 234);
        private static readonly Color Track = Color.FromArgb(244, 243, 248);
        private static readonly Color Accent = Color.FromArgb(190, 56, 113);
        private static readonly Color Rose = Color.FromArgb(255, 238, 246);
        private readonly CatRenderer _renderer = new CatRenderer();
        private float _scale;
        private bool _autoStart;
        private readonly CatState _state;
        private readonly PawCompanion _paw;
        private readonly Tile[] _demos = new Tile[15];
        private readonly Tile[] _poses = new Tile[7];
        private readonly Tile[] _replies = new Tile[5];
        private readonly Tile[] _voices = new Tile[Paw.PhoebeVoice.Titles.Length];
        private readonly Tile _posesTab, _takesTab;
        private readonly Tile[] _takes=new Tile[PawCompanion.NuoTakeNames.Length];
        private bool _showTakes;
        private bool _showPoses;
        private readonly Tile _sound, _turn;
        private readonly Random _random = new Random();
        private readonly Bitmap[] _portraits = new Bitmap[PawCompanion.Names.Length - (int)CatCoat.PawBlack];
        private static readonly string[] OriginalActions =
            { "左键", "右键", "中键", "滚轮", "拖拽", "加载", "轻晃", "猛晃", "睡觉", "喵声" };
        private enum Kind { Skin, Shuffle, Segment, Switch, Action, Voice, Check, Exit, Close }

        public SettingsPopupForm(CatState state, PawCompanion paw, Func<bool> getVisible, Func<bool> getDebugHud,
            Action<CatCoat> onCoat, Action<FollowMode> onMode, Action<float> onScale,
            Action onToggleSound, Action onToggleVisible, Action onToggleBones,
            Action onToggleHud, Action onToggleAutoStart, Action<CatAction> onDemo, Action onExit)
        {
            _state = state;
            _paw = paw;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.White;
            DoubleBuffered = true;
            AccessibleName = "Cat Cursor Win 快捷设置";

            Add(Kind.Close, "收起面板", 650, 11, 30, 30, Hide);
            for (int i = 0; i < PawCompanion.Names.Length; i++)
            {
                CatCoat coat = (CatCoat)i;
                int row = i < 4 ? 79 : i < 10 ? 185 : 265;
                int col = i < 4 ? i : i < 10 ? i-4 : i-10;
                int pitch = i < 4 ? 91 : i < 10 ? 61 : 73;
                Tile skin = Add(Kind.Skin, PawCompanion.Names[i], 322 + col * pitch, row, pitch - (i<4?6:7), 74,
                    delegate { onCoat(coat); }, delegate { return state.Coat == coat; }, i);
                skin.AccessibleName = (i < 4 ? "经典伙伴 " : "3D 伙伴 ") + skin.Text;
            }
            Add(Kind.Shuffle, "随机猫咪", 599, 155, 81, 27, delegate { onCoat(state.Random3D(_random)); });
            Add(Kind.Segment, "陪伴追随", 99, 356, 99, 32,
                delegate { onMode(FollowMode.Companion); }, delegate { return state.Mode == FollowMode.Companion; });
            Add(Kind.Segment, "紧贴光标", 198, 356, 99, 32,
                delegate { onMode(FollowMode.Sticky); }, delegate { return state.Mode == FollowMode.Sticky; });
            float[] scales = { .75f, 1, 1.35f };
            string[] sizes = { "0.75×", "1.0×", "1.35×" };
            for (int i = 0; i < scales.Length; i++)
            {
                float factor = scales[i];
                Add(Kind.Segment, sizes[i], 99 + i * 66, 405, 66, 32,
                    delegate { onScale(factor); }, delegate { return Math.Abs(state.Scale - factor) < .05f; });
            }
            Add(Kind.Switch, "显示角色", 20, 458, 120, 32, onToggleVisible, getVisible);
            _takesTab = Add(Kind.Voice, "10 段原声", 395, 343, 83, 27, delegate {
                _showTakes = !_showTakes;
                _showPoses = false;
                RefreshUi();
            });
            _posesTab = Add(Kind.Segment, "更多动作", 489, 343, 88, 27, delegate {
                _showTakes = false;
                _showPoses = !_showPoses;
                RefreshUi();
            });
            _turn = Add(Kind.Shuffle, "转一圈", 592, 343, 88, 27, delegate { onDemo(CatAction.Turn); });
            _sound = Add(Kind.Switch, "互动音效", 181, 458, 119, 32, onToggleSound, delegate { return state.SoundEnabled; });
            for (int i = 0; i < _demos.Length; i++)
            {
                CatAction action = PawCompanion.Actions[i];
                _demos[i] = Add(Kind.Action, PawCompanion.Labels[i], 322 + i % 5 * 73, 373 + i / 5 * 43, 66, 38,
                    delegate { onDemo(action); }, null, i);
            }
            CatAction[] basics = { CatAction.Idle, CatAction.Walk, CatAction.Run, CatAction.Sit,
                CatAction.LieDown, CatAction.WakeUp, CatAction.Pet };
            string[] names = { "站立", "慢走", "奔跑", "端坐", "趴下", "伸懒腰", "摸头" };
            for (int i=0;i<basics.Length;i++)
            {
                CatAction action = basics[i];
                _poses[i] = Add(Kind.Action,names[i],322 + i%5*73,373 + i/5*43,66,38,
                    delegate { onDemo(action); },null,16+i);
            }
            for(int i=0; i<_takes.Length; i++)
            {
                CatAction action=CatAction.NuoOriginal+i;
                _takes[i]=Add(Kind.Voice, PawCompanion.NuoTakeNames[i],322+i%5*73,373+i/5*43,66,38,
                    delegate { onDemo(action); });
                _takes[i].AccessibleName="糯糯原声 "+_takes[i].Text;
            }
            for (int i=0; i<_voices.Length; i++)
            {
                int line = i;
                _voices[i] = Add(Kind.Voice, Paw.PhoebeVoice.Titles[i], 322 + 122*i, 459, 114, 38,
                    delegate { onDemo((state.IsNuonuo ? CatAction.NuoCall : state.IsDoro ? CatAction.DoroHello : CatAction.PhoebeWow) + line); });
                _voices[i].AccessibleName = "点播" + _voices[i].Text;
            }
            for(int i=0;i<_replies.Length;i++)
            {
                int number=i;
                _replies[i]=Add(Kind.Voice,Paw.SongbaoVoice.Titles[i],322+73*i,459,66,38,
                    delegate { onDemo(CatAction.SongPromise+number); });
                _replies[i].AccessibleName="点播松宝短音"+_replies[i].Text;
            }
            Add(Kind.Check, "开机自启", 19, 516, 104, 30, onToggleAutoStart, delegate { return _autoStart; });
            Add(Kind.Check, "显示骨骼", 139, 516, 97, 30, onToggleBones, delegate { return state.ShowBones; });
            Add(Kind.Check, "调试 HUD", 255, 516, 100, 30, onToggleHud, getDebugHud);
            Add(Kind.Exit, "退出", 616, 516, 66, 30, delegate { Hide(); onExit(); });

            LayoutAt(Cursor.Position);
            RefreshUi();
            Deactivate += delegate { if (Visible) Hide(); };
        }

        private Tile Add(Kind kind, string label, int x, int y, int w, int h, Action action,
            Func<bool> selected = null, int index = 0)
        {
            Tile button = new Tile(this, kind, label, new Rectangle(x, y, w, h), selected, index);
            button.Click += delegate { action(); };
            Controls.Add(button);
            return button;
        }

        private void LayoutAt(Point cursor)
        {
            Rectangle area = Screen.FromPoint(cursor).WorkingArea;
            float scale = Math.Min(NativeMethods.ScaleAt(cursor),
                Math.Min((area.Width - 20f) / PanelWidth, (area.Height - 20f) / PanelHeight));
            if (Math.Abs(_scale - scale) < 0.001f) return;
            LayoutForScale(scale);
        }

        internal void LayoutForScale(float scale)
        {
            _scale = scale;
            SuspendLayout();
            ClientSize = new Size(Px(PanelWidth), Px(PanelHeight));
            foreach (Tile tile in Controls)
            {
                Rectangle r = tile.LogicalBounds;
                tile.Bounds = Rectangle.FromLTRB(Px(r.Left), Px(r.Top), Px(r.Right), Px(r.Bottom));
            }
            using (GraphicsPath path = Rounded(0, 0, Width, Height, 16 * _scale))
                Region = new Region(path);
            ResumeLayout();
        }

        private int Px(float value) { return (int)Math.Round(_scale * value); }

        private static GraphicsPath Rounded(float x, float y, float w, float h, float radius)
        {
            float d = Math.Min(Math.Min(w, h), 2 * radius);
            GraphicsPath path = new GraphicsPath();
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void Box(Graphics g, Color fill, float x, float y, float w, float h,
            float radius, Color border = default(Color), float stroke = 1f)
        {
            using (GraphicsPath path = Rounded(x, y, w, h, radius))
            using (Brush brush = new SolidBrush(fill))
            {
                g.FillPath(brush, path);
                if (!border.IsEmpty)
                    using (Pen pen = new Pen(border, stroke)) g.DrawPath(pen, path);
            }
        }

        private static void Caption(Graphics g, string text, Color color, float size, float x, float y,
            float width, float height, bool bold = false, bool left = false, string family = "Microsoft YaHei UI")
        {
            using (Font font = new Font(family, size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
            using (Brush brush = new SolidBrush(color))
            using (StringFormat format = new StringFormat(StringFormatFlags.NoWrap))
            {
                format.Alignment = left ? StringAlignment.Near : StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                g.DrawString(text, font, brush, new RectangleF(x, y, width, height), format);
            }
        }

        private static Pen Stroke(Color color, float width)
        {
            return new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.ScaleTransform(_scale, _scale);
            if (e.ClipRectangle.Left >= Px(18) && e.ClipRectangle.Right <= Px(302) &&
                e.ClipRectangle.Top >= Px(53) && e.ClipRectangle.Bottom <= Px(342))
            {
                DrawStage(g);
                return;
            }
            Box(g, Color.White, 0.6f, 0.6f, PanelWidth - 1.2f, PanelHeight - 1.2f, 16, Line);
            Box(g, Rose, 18, 12, 28, 28, 9);
            using (Brush paw = new SolidBrush(Accent))
            {
                g.FillEllipse(paw, 26, 25, 12, 8);
                for (int i = 0; i < 4; i++)
                    g.FillEllipse(paw, 23 + i * 4.85f, i == 0 || i == 3 ? 21 : 18, 3.7f, 5);
            }
            Caption(g, "Cat Cursor Win", Ink, 17, 53, 10, 136, 30, true, true, "Segoe UI");
            Caption(g, "v" + typeof(SettingsPopupForm).Assembly.GetName().Version.ToString(3),
                Muted, 11, 182, 12, 45, 30, false, false, "Segoe UI");

            Caption(g, "经典伙伴", Ink, 13.5f, 322, 50, 110, 25, true, true);
            Caption(g, "3D 伙伴", Ink, 13.5f, 322, 156, 110, 26, true, true);
            Caption(g, "PawCursor  /  miniongk", Muted, 11.8f, 419, 156, 175, 26, false, false, "Segoe UI");
            Caption(g, "动作试玩", Ink, 13.5f, 322, 343, 110, 27, true, true);
            Caption(g, "跟随模式", Ink, 13, 20, 353, 76, 38, false, true);
            Caption(g, "角色尺寸", Ink, 13, 20, 402, 76, 38, false, true);
            Box(g, Track, 96, 353, 204, 38, 10);
            Box(g, Track, 96, 402, 204, 38, 10);
            using (Pen rule = new Pen(Line)) g.DrawLine(rule, 20, 507, 680, 507);
            if (_showPoses && _state.IsSongbao)
                Caption(g, _state.SoundEnabled ? "每组有 3 段短音，点击轮换" : "已静音，仍会送贴纸", Muted, 11.8f, 465, 416, 215, 38);
            else if (_showPoses && _state.IsNuonuo)
                Caption(g, _state.SoundEnabled ? "试试糯糯的招牌动作" : "已静音，仍可预览表情", Muted, 11.8f, 465, 416, 215, 38);
            else if (_showPoses && _state.IsBiped)
                Caption(g, _state.SoundEnabled ? "点击下方台词试听" : "语音已关闭，可预览口型", Muted, 11.8f, 465, 416, 215, 38);
            else if (_showPoses)
                Caption(g, "在左侧舞台移动鼠标，试试视线跟随和摸头。", Muted, 12, 322, 458, 358, 38);
            if (!_state.Is3D && !_state.IsDoro)
            {
                string guide = _state.Coat == CatCoat.Frog ? "左键出掌  ·  右键比耶  ·  中键吐舌" :
                    "左键扑拍  ·  右键招手  ·  中键星星跳";
                Caption(g, guide, Muted, 12, 322, 458, 358, 38);
            }
            DrawStage(g);
        }

        private Bitmap Portrait(int index)
        {
            if (_portraits[index] == null)
            {
                var image = new Bitmap(216, 150, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(image))
                using (var cat = new Paw.Cat(3))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.TranslateTransform(index>=Paw.Cat.Doro ? 110 : 94, 125);
                    g.ScaleTransform(1.25f, 1.25f);
                    Paw.Posture pose = Paw.Moves.Sit(1.5, false);
                    if (index >= Paw.Cat.Doro) pose=Paw.Posture.Stand();
                    pose.yaw = -.25;
                    pose.look.x = .2;
                    if(index==Paw.Cat.Songbao){pose.yaw=-.75;pose.look.x=0;}
                    pose.open = 1;
                    cat.Draw(g, index, pose, 1.5);
                }
                _portraits[index] = image;
            }
            return _portraits[index];
        }

        private sealed class Tile : Button
        {
            private readonly SettingsPopupForm _panel;
            private readonly Kind _kind;
            private readonly Func<bool> _selected;
            private readonly int _index;
            private bool _hot, _pressed;
            private readonly CatState _pose;
            internal readonly Rectangle LogicalBounds;

            internal Tile(SettingsPopupForm panel, Kind kind, string label, Rectangle bounds,
                Func<bool> selected, int index)
            {
                _panel = panel;
                _kind = kind;
                _selected = selected;
                _index = index;
                if (kind == Kind.Skin && index < 4)
                {
                    _pose = new CatState { Coat = (CatCoat)index, Facing = -1, HeadingRad = 2.72f,
                        Action = _index >= 2 ? CatAction.Idle : CatAction.Sit, TotalTime = 1, ActionTime = 1 };
                    _pose.Scale = _index == 3 ? .49f : _index == 2 ? .73f : .69f;
                    _pose.Rig.BuildLocomotionPose(_pose.HeadingRad, 0, 0, 0, 1, 1, 1);
                }
                LogicalBounds = bounds;
                Text = label;
                AccessibleName = kind == Kind.Action ? "试玩" + label : label;
                Cursor = Cursors.Hand;
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                TabStop = kind != Kind.Close;
                DoubleBuffered = true;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
            }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hot = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = false; Invalidate(); }
            protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _pressed = true; Invalidate(); }
            protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
            protected override void OnMouseCaptureChanged(EventArgs e)
            {
                base.OnMouseCaptureChanged(e);
                if (!Capture) { _pressed = false; Invalidate(); }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                float w = LogicalBounds.Width, h = LogicalBounds.Height;
                g.ScaleTransform(Width / w, Height / h);
                g.Clear(_kind == Kind.Segment && this != _panel._posesTab ? Track : Color.White);
                bool active = _selected != null && _selected();
                Color text = active || _hot ? Accent : Ink;
                Color surface = _pressed ? Color.FromArgb(255, 219, 235) : _hot ? Rose : Track;
                if (_kind == Kind.Skin)
                {
                    Box(g, active ? Rose : _hot ? Track : Color.FromArgb(251,250,253), 1, 1, w-2, h-2, 12,
                        active ? Accent : Line, active ? 1.5f : 1f);
                    if (_index >= 4) g.DrawImage(_panel.Portrait(_index-4), (w-75)*.5f, 1, 75, 52);
                    else _panel._renderer.RenderAt(g, _index == 2 ? 46 : _index == 3 ? 42 : 38, 46, _pose);
                    Caption(g, Text, text, 12, 0, 50, w, 21, active);
                    if (active)
                    {
                        using (Brush b = new SolidBrush(Accent)) g.FillEllipse(b, w-21, 7, 14, 14);
                        Tick(g, w-14, 14);
                    }
                }
                else if (_kind == Kind.Shuffle)
                {
                    if (_hot) Box(g, Rose, 0, 0, w, h, 8);
                    using (Pen p = Stroke(Accent, 1.4f))
                    {
                        if (this == _panel._turn)
                        {
                            g.DrawArc(p, 7,7,14,14,-46,291);
                            g.DrawLines(p,new Point[] {new Point(14,10),new Point(19,9),new Point(18,4)});
                        }
                        else
                        {
                            g.DrawBezier(p, 5,9,12,9,12,18,19,18);
                            g.DrawBezier(p, 5,18,12,18,12,9,19,9);
                            g.DrawLines(p,new Point[] { new Point(16,6),new Point(19,9),new Point(16,12) });
                            g.DrawLines(p,new Point[] { new Point(16,15),new Point(19,18),new Point(16,21) });
                        }
                    }
                    Caption(g, Text, Accent, 12, 21, 0, w-21, h);
                }
                else if (_kind == Kind.Segment)
                {
                    if (this == _panel._posesTab) Box(g, _hot ? Rose : Track, .6f, .6f, w-1.2f, h-1.2f, 8);
                    else if (active || _hot) Box(g, active ? Color.White : surface, 0.7f, 0.7f, w-1.4f, h-1.4f,
                        7, active ? Color.FromArgb(222,218,229) : Color.Empty);
                    Caption(g, Text, active ? Accent : Muted, 12.5f, 0, 0, w, h, active);
                }
                else if (_kind == Kind.Switch)
                {
                    Caption(g, Text, _hot ? Accent : Ink, 12.5f, 0, 0, w-31, h, false, true);
                    Box(g, active ? Accent : Color.FromArgb(194,191,205), w-33, 7, 32, 18, 9);
                    g.FillEllipse(Brushes.White, active ? w-17 : w-31, 9, 14, 14);
                }
                else if (_kind == Kind.Voice)
                {
                    Box(g, _pressed ? surface : Rose, 0, 0, w, h, 9);
                    Caption(g, Text, Accent, 12, 0, 0, w, h, true);
                }
                else if (_kind == Kind.Action)
                {
                    Box(g, surface, 0, 0, w, h, 8);
                    GraphicsState save = g.Save();
                    g.TranslateTransform(w/2, 11);
                    int glyph = _index > 9 ? _index + 1 : _index;
                    if (_index == 4 && _panel._state.IsSongbao) glyph=28;
                    if (_index == 4 && _panel._state.IsBiped) glyph = _panel._state.IsNuonuo ? 27 : _panel._state.IsPhoebe ? 25 : 24;
                    if (_index == 9 && _panel._state.Coat == CatCoat.Frog) glyph = 10;
                    if (_index == 9 && (_panel._state.HasVoice || _panel._state.IsDoro)) glyph = 26;
                    if(_index==2 && _panel._state.IsSongbao)
                        g.DrawImage(Paw.SongbaoMesh.Excellent,-9,-9,18,18);
                    else ActionGlyph(g, glyph, _hot ? Accent : Muted);
                    g.Restore(save);
                    Caption(g, Text, text, 11.5f, 0, 17, w, 20);
                }
                else if (_kind == Kind.Check)
                {
                    Box(g, active ? Accent : Color.White, 2, 8, 14, 14, 4,
                        active ? Accent : Color.FromArgb(175,169,187));
                    if (active) Tick(g, 9, 15);
                    Caption(g, Text, _hot ? Accent : Muted, 12, 20, 0, w-20, h, false, true);
                }
                else if (_kind == Kind.Exit)
                {
                    Color red = Color.FromArgb(184, 54, 73);
                    if (_hot) Box(g, Rose, 0, 0, w, h, 8);
                    using (Pen p = Stroke(red, 1.5f))
                    {
                        g.DrawArc(p, 10, 9, 12, 12, -50, 280);
                        g.DrawLine(p, 16, 8, 16, 14);
                    }
                    Caption(g, Text, red, 12, 23, 0, 40, h);
                }
                else
                {
                    if (_hot) Box(g, Track, 0, 0, w, h, 9);
                    using (Pen p = Stroke(Muted, 1.6f))
                    {
                        g.DrawLine(p, 10, 10, 20, 20);
                        g.DrawLine(p, 10, 20, 20, 10);
                    }
                }
                if (Focused && ShowFocusCues)
                    using (Pen p = new Pen(Accent) { DashStyle = DashStyle.Dot })
                        g.DrawRectangle(p, 3, 3, w-6, h-6);
            }

            private static void Tick(Graphics g, float x, float y)
            {
                using (Pen pen = Stroke(Color.White, 1.6f))
                    g.DrawLines(pen, new PointF[] { new PointF(x-3,y), new PointF(x-1,y+2), new PointF(x+3,y-2) });
            }
        }

        private static void ActionGlyph(Graphics g, int i, Color color)
        {
            using (Pen p = Stroke(color, 1.35f))
            using (Brush b = new SolidBrush(Accent))
            {
                if (i < 3)
                {
                    using (GraphicsPath mouse = Rounded(-5, -7, 10, 14, 5))
                        g.DrawPath(p, mouse);
                    g.DrawLine(p, -4.5f, -1, 4.5f, -1);
                    if (i == 2) Box(g, Accent, -1.2f, -5.5f, 2.4f, 4, 1.2f);
                    else
                    {
                        g.DrawLine(p, 0, -6.5f, 0, -1);
                        g.FillEllipse(b, i == 0 ? -4 : 1, -5.5f, 3, 3.5f);
                    }
                }
                else if (i == 3)
                {
                    g.DrawArc(p, -6, -6, 12, 12, -45, 304);
                    g.DrawLines(p, new Point[] { new Point(1,-4), new Point(5,-4), new Point(5,-8) });
                    g.DrawArc(p, -2.6f, -2.6f, 5.2f, 5.2f, 10, 240);
                }
                else if (i == 4)
                {
                    GraphicsState st = g.Save();
                    for (int n = 0; n < 4; n++)
                    {
                        g.DrawLine(p, 0, 0, 0, -7);
                        g.DrawLines(p, new Point[] { new Point(-2,-5), new Point(0,-7), new Point(2,-5) });
                        g.RotateTransform(90);
                    }
                    g.Restore(st);
                }
                else if (i == 5)
                {
                    for (int n = 0; n < 8; n++)
                    {
                        p.Color = Color.FromArgb(60 + 27*n, color);
                        g.DrawLine(p, 0, -4, 0, -7);
                        g.RotateTransform(45);
                    }
                }
                else if (i == 6 || i == 7)
                {
                    int height = i == 6 ? 3 : 6;
                    g.DrawLines(p, new Point[] { new Point(-8,0), new Point(-5,0), new Point(-3,-height),
                        new Point(0,height), new Point(3,-height), new Point(5,0), new Point(8,0) });
                }
                else if (i == 11)
                {
                    g.DrawBezier(p,-7,5,-5,-6,3,-7,6,-1);
                    g.DrawLines(p,new Point[] { new Point(1,-1), new Point(6,0), new Point(6,-5) });
                    g.FillEllipse(b,-3,3,4,3);
                }
                else if (i == 12)
                {
                    g.DrawBezier(p,0,-7,-11,5,-2,6,0,6);
                    g.DrawBezier(p,0,-7,11,5,2,6,0,6);
                    g.DrawArc(p,-3,-2,6,6,90,72);
                }
                else if (i == 13)
                {
                    g.DrawEllipse(p,-6,-1,12,7);
                    for(int j=0;j<4;j++) g.FillEllipse(b,-7+j*3.8f,j==0||j==3?-4:-7,3.1f,4.2f);
                }
                else if (i == 14)
                {
                    g.DrawLines(p,new Point[] {new Point(-6,5),new Point(-4,-7),new Point(4,2)});
                    g.DrawLine(p,3,-6,6,-4);g.DrawLine(p,5,-1,8,0);
                    g.FillEllipse(b,-3,-1,3,4);
                }
                else if (i == 15)
                {
                    foreach (int d in new int[] {-1,1})
                    {
                        g.DrawBezier(p,0,0,10*d,-14,10*d,2,2*d,1);
                        g.DrawBezier(p,0,0,11*d,2,4*d,10,0,3);
                    }
                    g.DrawLine(p,0,-3,0,5);
                }
                else if (i == 18 || i == 19)
                {
                    // Two paw prints, offset further for the sprint.
                    for (int d=-1;d<=1;d+=2)
                    {
                        float x=d*3.3f,y=-d*(i==19?3.5f:1.8f);
                        g.DrawEllipse(p,x-2.3f,y-1,4.6f,3.8f);
                        for (int n=-1;n<=1;n++)
                            g.FillEllipse(b,x-1+n*2.1f,y-4+Math.Abs(n)*.6f,1.8f,2);
                    }
                }
                else if (i == 20)
                {
                    g.DrawLines(p,new Point[]{new Point(-6,5),new Point(-4,-5),new Point(0,-2),new Point(4,-5),new Point(6,5)});
                    g.DrawLine(p,-6,5,6,5);
                    g.DrawArc(p,3,-1,7,6,-60,165);
                }
                else if (i == 21)
                {
                    g.DrawArc(p,-7,-2,14,10,180,180);
                    g.DrawLine(p,-7,3,7,3);
                    g.DrawLine(p,3,-4,6,-7);
                    g.DrawLine(p,3,-7,6,-7);
                    g.DrawLine(p,3,-4,6,-4);
                }
                else if (i == 22)
                {
                    g.DrawBezier(p,-8,5,-3,5,-4,-6,1,-5);
                    g.DrawLine(p,1,-5,6,5);
                    g.DrawLine(p,-8,5,-4,5);
                    g.DrawArc(p,0,-8,6,4,0,140);
                }
                else if (i == 25)
                {
                    using (var snow = new SolidBrush(Color.FromArgb(174,208,248)))
                    {
                        g.FillEllipse(snow,-6,-6,12,12);
                        g.FillEllipse(Brushes.White,-4,-5,8,8);
                        g.DrawEllipse(p,-6,-6,12,12);
                    }
                }
                else if (i == 27)
                {
                    g.RotateTransform(22);
                    Box(g, color,-4.5f,-7.5f,9,15,2);
                    g.FillEllipse(Brushes.White,-2,-2,4,4);
                    g.FillEllipse(Brushes.Pink,-3,-6,2.8f,2.8f);
                    g.DrawLine(Pens.White,-2,4,2,4);
                }
                else if (i == 26)
                {
                    for(int k=-2;k<=2;k++)
                    {
                        float half = k==0?7:Math.Abs(k)==1?4:2;
                        g.DrawLine(p,k*3,-half,k*3,half);
                    }
                }
                else if (i == 28)
                {
                    using (var cone = new SolidBrush(Color.FromArgb(154,88,52)))
                    using (var scale = new SolidBrush(Color.FromArgb(239,181,100)))
                    using (var leaf = new SolidBrush(Color.FromArgb(108,162,70)))
                    {
                        g.FillEllipse(cone,-5.6f,-5.7f,11.2f,13);
                        g.FillEllipse(leaf,0,-7,5.5f,2.7f);
                        for(int j=0;j<3;j++)
                            for(int k=0;k<3;k++)
                                g.FillEllipse(scale,k*3-4.28f+(j%2)*.72f,j*3.45f-4,2.44f,2.9f);
                    }
                }
                else if (i == 24)
                {
                    using (var peel = new SolidBrush(Color.FromArgb(247,146,48)))
                    using (var leaf = new SolidBrush(Color.FromArgb(94,156,57)))
                    {
                        g.FillEllipse(peel,-6,-4,12,11);
                        g.FillEllipse(leaf,-5,-7,6,3);
                        g.DrawArc(Pens.White,-4,-2,5,4,180,88);
                    }
                }
                else if (i == 23)
                {
                    g.DrawBezier(p,0,6,-14,-3,-4,-10,0,-4);
                    g.DrawBezier(p,0,-4,4,-10,14,-3,0,6);
                }
                else if (i == 10)
                {
                    g.DrawEllipse(p, -7,-7,14,14);
                    g.DrawArc(p, -4,-3,3,3,195,150);
                    g.DrawArc(p, 1,-3,3,3,195,150);
                    g.FillPie(b,-4,-3,8,8,0,180);
                }
                else if (i == 8)
                {
                    g.DrawArc(p, -6, -6, 12, 12, 10, 250);
                    g.DrawArc(p, -1.7f, -9.3f, 11, 11, 115, 130);
                    g.DrawLine(p, 4,-6,4,-2);
                    g.DrawLine(p, 2,-4,6,-4);
                }
                else
                {
                    g.DrawLines(p, new Point[] { new Point(-5,-1), new Point(-6,-6), new Point(-2,-4),
                        new Point(2,-4), new Point(6,-6), new Point(5,-1) });
                    g.DrawArc(p, -6,-4,12,10,-18,216);
                    g.DrawLine(p,-2,0,-2,1);
                    g.DrawLine(p,2,0,2,1);
                }
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData != Keys.Escape) return base.ProcessCmdKey(ref msg, keyData);
            Hide();
            return true;
        }

        public void RefreshUi()
        {
            _autoStart = SettingsStore.IsAutoStartEnabled();
            bool frog = _state.Coat == CatCoat.Frog;
            if (!_state.Is3D) _showPoses = false;
            if (!_state.IsNuonuo) _showTakes=false;
            _takesTab.Visible = _state.IsNuonuo;
            _takesTab.Text = _takesTab.AccessibleName = _showTakes ? "返回互动" : "10 段原声";
            foreach(var take in _takes)take.Visible=_showTakes;
            _turn.Visible = _posesTab.Visible = _state.Is3D;
            _posesTab.Text = _posesTab.AccessibleName = _showPoses ? "返回互动" : _state.HasVoice ? "动作和语音" : "更多动作";
            foreach (var tile in _poses) tile.Visible = _showPoses;
            foreach (var tile in _replies) tile.Visible = _showPoses && _state.IsSongbao;
            for (int i=0;i<_voices.Length;i++)
            {
                var tile=_voices[i];
                tile.Visible = _state.Coat==CatCoat.Doro || (_showPoses && _state.IsBiped) || _showTakes;
                tile.Text = _state.IsNuonuo ? PawCompanion.NuoLabels[i] : _state.IsDoro ? Paw.DoroVoice.Titles[i] : Paw.PhoebeVoice.Titles[i];
                tile.AccessibleName = (_state.IsNuonuo && i>0 ? "专属动作" : "点播") + tile.Text;
            }
            _sound.Text = _sound.AccessibleName = frog ? "笑声" : _state.HasVoice || _state.IsDoro ? "角色语音" : _state.Is3D ? "互动音效" : "喵声";
            for (int i = 0; i < _demos.Length; i++)
            {
                var demo = _demos[i];
                demo.Visible = !_showTakes && !_showPoses && (i < 10 || _state.Is3D);
                demo.Text = frog && i == 9 ? "大笑" : _state.Is3D || i >= 10 ? PawCompanion.Labels[i] : OriginalActions[i];
                if (_state.IsSongbao)
                {
                    if(i==2) demo.Text="超棒贴纸";
                    if(i==4) demo.Text="推松果";
                    if(i==9) demo.Text="等等我";
                }
                if (_state.IsDoro3D && i==4) demo.Text="推橘子";
                if (_state.IsDoro && i==9) demo.Text="说话";
                if (_state.IsDoro3D && i<3) demo.Text=i==0 ? "左手" : i==1 ? "右手" : "双手";
                if (_state.IsPhoebe || _state.IsNuonuo)
                {
                    if (i<3) demo.Text=i==0 ? "左手" : i==1 ? "右手" : "双手";
                    if (i==4) demo.Text=_state.IsNuonuo ? "抱遥控器" : "推雪球";
                    if (i==9) demo.Text="说话";
                }
                demo.AccessibleName = "试玩" + demo.Text;
            }
            Invalidate(true);
        }

        public bool ContainsScreenPoint(Point point)
        {
            if (!Bounds.Contains(point)) return false;
            return Region == null || Region.IsVisible(point.X - Left, point.Y - Top);
        }

        public void ShowNearCursor()
        {
            Point cursor = Cursor.Position;
            LayoutAt(cursor);
            RefreshUi();
            Rectangle area = Screen.FromPoint(cursor).WorkingArea;
            int x = cursor.X - Width / 2;
            int y = cursor.Y - Height - Px(10);
            if (y < area.Top + 10) y = cursor.Y + Px(12);
            Location = new Point(Math.Max(area.Left + 10, Math.Min(x, area.Right - Width - 10)),
                Math.Max(area.Top + 10, Math.Min(y, area.Bottom - Height - 10)));
            if (!Visible) Show();
            Activate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _renderer.Dispose();
                foreach (Bitmap image in _portraits) if (image != null) image.Dispose();
                if (_room != null) _room.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
