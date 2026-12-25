using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CatCursorWin
{
    internal sealed class SettingsPopupForm : Form
    {
        private const int PanelWidth = 352, PanelHeight = 466;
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
        private Tile _sound, _voiceDemo;
        private enum Kind { Skin, Segment, Switch, Action, Check, Exit, Close }

        public SettingsPopupForm(CatState state, Func<bool> getVisible, Func<bool> getDebugHud,
            Action<CatCoat> onCoat, Action<FollowMode> onMode, Action<float> onScale,
            Action onToggleSound, Action onToggleVisible, Action onToggleBones,
            Action onToggleHud, Action onToggleAutoStart, Action<CatAction> onDemo, Action onExit)
        {
            _state = state;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.White;
            DoubleBuffered = true;
            AccessibleName = "Cat Cursor Win 快捷设置";

            Add(Kind.Close, "收起面板", 306, 11, 30, 30, Hide);
            string[] coats = { "黑猫", "橘猫", "Doro", "奶蛙" };
            for (int i = 0; i < coats.Length; i++)
            {
                CatCoat coat = (CatCoat)i;
                Add(Kind.Skin, coats[i], 18 + i * 80, 53, 76, 84,
                    delegate { onCoat(coat); }, delegate { return state.Coat == coat; }, i);
            }
            Add(Kind.Segment, "陪伴追随", 113, 156, 109, 30,
                delegate { onMode(FollowMode.Companion); }, delegate { return state.Mode == FollowMode.Companion; });
            Add(Kind.Segment, "紧贴光标", 222, 156, 109, 30,
                delegate { onMode(FollowMode.Sticky); }, delegate { return state.Mode == FollowMode.Sticky; });
            float[] scales = { 0.75f, 1.0f, 1.35f };
            string[] sizes = { "0.75×", "1.0×", "1.35×" };
            for (int i = 0; i < scales.Length; i++)
            {
                float factor = scales[i];
                Add(Kind.Segment, sizes[i], 113 + i * 73, 200, i == 2 ? 72 : 73, 30,
                    delegate { onScale(factor); }, delegate { return Math.Abs(state.Scale - factor) < 0.05f; });
            }

            Add(Kind.Switch, "显示角色", 18, 245, 100, 32, onToggleVisible, getVisible);
            _sound = Add(Kind.Switch, "喵声", 134, 245, 77, 32, onToggleSound, delegate { return state.SoundEnabled; });
            Add(Kind.Switch, "开机自启", 230, 245, 104, 32, onToggleAutoStart, delegate { return _autoStart; });

            string[] names = { "左键", "右键", "中键", "滚轮", "拖拽", "加载", "轻晃", "猛晃", "睡觉", "喵声" };
            CatAction[] actions = { CatAction.LeftClick, CatAction.RightClick, CatAction.MiddleClick, CatAction.Scroll,
                CatAction.Drag, CatAction.Load, CatAction.ShakeGently, CatAction.ShakeHard, CatAction.Sleep, CatAction.Meow };
            for (int i = 0; i < actions.Length; i++)
            {
                CatAction action = actions[i];
                Tile demo = Add(Kind.Action, names[i], 18 + (i % 5) * 64, 319 + (i / 5) * 47, 60, 42,
                    delegate { onDemo(action); }, null, i);
                if (action == CatAction.Meow) _voiceDemo = demo;
            }
            Add(Kind.Check, "显示骨骼", 18, 426, 92, 30, onToggleBones, delegate { return state.ShowBones; });
            Add(Kind.Check, "调试 HUD", 118, 426, 100, 30, onToggleHud, getDebugHud);
            Add(Kind.Exit, "退出", 268, 426, 66, 30, delegate { Hide(); onExit(); });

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

            using (Pen p = Stroke(Muted, 1.45f))
            {
                g.DrawPolygon(p, new PointF[] { new PointF(21,164), new PointF(34,170), new PointF(28,172),
                    new PointF(26,178) });
                g.DrawLine(p, 28, 172, 33, 177);
                g.DrawLine(p, 21, 221, 33, 209);
                g.DrawLines(p, new Point[] { new Point(21,216), new Point(21,221), new Point(26,221) });
                g.DrawLines(p, new Point[] { new Point(28,209), new Point(33,209), new Point(33,214) });
            }
            Caption(g, "跟随模式", Ink, 13, 39, 153, 70, 36, false, true);
            Caption(g, "角色尺寸", Ink, 13, 39, 197, 70, 36, false, true);
            Box(g, Track, 110, 153, 224, 36, 10);
            Box(g, Track, 110, 197, 224, 36, 10);
            using (Pen rule = new Pen(Line))
            {
                g.DrawLine(rule, 18, 287, 334, 287);
                g.DrawLine(rule, 18, 419, 334, 419);
            }
            Caption(g, "动作试玩", Ink, 13, 17, 288, 110, 31, true, true);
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
                if (kind == Kind.Skin)
                {
                    _pose = new CatState { Coat = (CatCoat)index, Facing = -1, HeadingRad = 2.72f,
                        Action = _index >= 2 ? CatAction.Idle : CatAction.Sit, TotalTime = 1, ActionTime = 1 };
                    _pose.Scale = _index == 3 ? 0.61f : _index == 2 ? 0.78f : 0.76f;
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
                g.Clear(_kind == Kind.Segment ? Track : Color.White);
                bool active = _selected != null && _selected();
                Color text = active || _hot ? Accent : Ink;
                Color surface = _pressed ? Color.FromArgb(255, 219, 235) : _hot ? Rose : Track;
                if (_kind == Kind.Skin)
                {
                    Box(g, active ? Rose : _hot ? Track : Color.FromArgb(251,250,253), 1, 1, w-2, h-2, 12,
                        active ? Accent : Line, active ? 1.5f : 1f);
                    _panel._renderer.RenderAt(g, _index == 2 ? 42 : _index == 3 ? 37 : 34, 52, _pose);
                    Caption(g, Text, text, 12.5f, 0, 58, w, 22, true);
                    if (active)
                    {
                        using (Brush b = new SolidBrush(Accent)) g.FillEllipse(b, w-21, 7, 14, 14);
                        Tick(g, w-14, 14);
                    }
                }
                else if (_kind == Kind.Segment)
                {
                    if (active || _hot) Box(g, active ? Color.White : surface, 0.7f, 0.7f, w-1.4f, h-1.4f,
                        7, active ? Color.FromArgb(222,218,229) : Color.Empty);
                    Caption(g, Text, active ? Accent : Muted, 12.5f, 0, 0, w, h, active);
                }
                else if (_kind == Kind.Switch)
                {
                    Caption(g, Text, _hot ? Accent : Ink, 12.5f, 0, 0, w-31, h, false, true);
                    Box(g, active ? Accent : Color.FromArgb(194,191,205), w-33, 7, 32, 18, 9);
                    g.FillEllipse(Brushes.White, active ? w-17 : w-31, 9, 14, 14);
                }
                else if (_kind == Kind.Action)
                {
                    Box(g, surface, 0, 0, w, h, 8);
                    GraphicsState save = g.Save();
                    g.TranslateTransform(w/2, 12);
                    ActionGlyph(g, _index == 9 && _panel._state.Coat == CatCoat.Frog ? 10 : _index, _hot ? Accent : Muted);
                    g.Restore(save);
                    Caption(g, Text, text, 11.5f, 0, 19, w, 21);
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
            _sound.Text = _sound.AccessibleName = frog ? "笑声" : "喵声";
            _voiceDemo.Text = frog ? "大笑" : "喵声";
            _voiceDemo.AccessibleName = "试玩" + _voiceDemo.Text;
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
            if (disposing) _renderer.Dispose();
            base.Dispose(disposing);
        }
    }
}
