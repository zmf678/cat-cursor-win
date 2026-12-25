using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CatCursorWin
{
    /// <summary>
    /// Modern Windows 11-style quick settings popup anchored near the system tray icon.
    /// Left-clicking the tray cat icon opens this card for 1-click skin, mute, mode, size, and demo actions.
    /// </summary>
    internal sealed class SettingsPopupForm : Form
    {
        private readonly CatState _state;
        private readonly Func<bool> _getVisible;
        private readonly Func<bool> _getDebugHud;
        private readonly Action<CatCoat> _onCoat;
        private readonly Action<FollowMode> _onMode;
        private readonly Action<float> _onScale;
        private readonly Action _onToggleSound;
        private readonly Action _onToggleVisible;
        private readonly Action _onToggleBones;
        private readonly Action _onToggleHud;
        private readonly Action _onToggleAutoStart;
        private readonly Action<CatAction> _onDemo;
        private readonly Action _onExit;

        private Button _btnBlack;
        private Button _btnOrange;
        private Button _btnCompanion;
        private Button _btnSticky;
        private Button _btnSmall;
        private Button _btnNormal;
        private Button _btnLarge;
        private Button _btnSound;
        private Button _btnVisible;
        private Button _btnBones;
        private Button _btnAutoStart;
        private Button _btnHud;

        private static readonly Color BgCard = Color.FromArgb(255, 250, 250, 252);
        private static readonly Color BorderCard = Color.FromArgb(255, 224, 226, 232);
        private static readonly Color TextPrimary = Color.FromArgb(255, 26, 28, 34);
        private static readonly Color TextMuted = Color.FromArgb(255, 108, 112, 124);
        private static readonly Color BtnIdleBg = Color.FromArgb(255, 240, 242, 246);
        private static readonly Color BtnIdleFg = Color.FromArgb(255, 42, 45, 54);
        private static readonly Color BtnActiveBg = Color.FromArgb(255, 28, 30, 38);
        private static readonly Color BtnActiveFg = Color.White;
        private static readonly Color AccentOrange = Color.FromArgb(255, 236, 138, 42);
        private static readonly Color DangerBg = Color.FromArgb(255, 253, 236, 238);
        private static readonly Color DangerFg = Color.FromArgb(255, 198, 48, 62);

        public SettingsPopupForm(
            CatState state,
            Func<bool> getVisible,
            Func<bool> getDebugHud,
            Action<CatCoat> onCoat,
            Action<FollowMode> onMode,
            Action<float> onScale,
            Action onToggleSound,
            Action onToggleVisible,
            Action onToggleBones,
            Action onToggleHud,
            Action onToggleAutoStart,
            Action<CatAction> onDemo,
            Action onExit)
        {
            _state = state;
            _getVisible = getVisible;
            _getDebugHud = getDebugHud;
            _onCoat = onCoat;
            _onMode = onMode;
            _onScale = onScale;
            _onToggleSound = onToggleSound;
            _onToggleVisible = onToggleVisible;
            _onToggleBones = onToggleBones;
            _onToggleHud = onToggleHud;
            _onToggleAutoStart = onToggleAutoStart;
            _onDemo = onDemo;
            _onExit = onExit;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            BackColor = BgCard;
            Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
            DoubleBuffered = true;
            Size = new Size(312, 456);

            BuildLayout();
            ApplyRoundedRegion();
            RefreshUi();

            Deactivate += delegate
            {
                if (Visible) Hide();
            };
        }

        private void ApplyRoundedRegion()
        {
            int r = 14;
            int w = Width;
            int h = Height;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(0, 0, r * 2, r * 2, 180, 90);
                path.AddArc(w - r * 2, 0, r * 2, r * 2, 270, 90);
                path.AddArc(w - r * 2, h - r * 2, r * 2, r * 2, 0, 90);
                path.AddArc(0, h - r * 2, r * 2, r * 2, 90, 90);
                path.CloseFigure();
                Region = new Region(path);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int r = 14;
            using (GraphicsPath path = new GraphicsPath())
            using (Pen border = new Pen(BorderCard, 1.5f))
            {
                path.AddArc(1, 1, r * 2, r * 2, 180, 90);
                path.AddArc(Width - r * 2 - 2, 1, r * 2, r * 2, 270, 90);
                path.AddArc(Width - r * 2 - 2, Height - r * 2 - 2, r * 2, r * 2, 0, 90);
                path.AddArc(1, Height - r * 2 - 2, r * 2, r * 2, 90, 90);
                path.CloseFigure();
                e.Graphics.DrawPath(border, path);
            }
        }

        private void BuildLayout()
        {
            int pad = 16;
            int innerW = Width - pad * 2;
            int y = 14;

            // Title row
            Label lblTitle = new Label();
            lblTitle.Text = "Cat Cursor Win";
            lblTitle.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            lblTitle.ForeColor = TextPrimary;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(pad, y);
            Controls.Add(lblTitle);

            Label lblVer = new Label();
            lblVer.Text = "v2.2";
            lblVer.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            lblVer.ForeColor = TextMuted;
            lblVer.AutoSize = true;
            lblVer.Location = new Point(Width - pad - 30, y + 4);
            Controls.Add(lblVer);

            y += 30;

            // Section 1: Skin
            AddSectionLabel("外观皮肤", pad, y);
            y += 20;
            int halfW = (innerW - 8) / 2;
            _btnBlack = CreatePillButton("黑猫 Black", pad, y, halfW, 32, delegate { _onCoat(CatCoat.Black); RefreshUi(); });
            _btnOrange = CreatePillButton("橘猫 Orange", pad + halfW + 8, y, halfW, 32, delegate { _onCoat(CatCoat.Orange); RefreshUi(); });
            y += 42;

            // Section 2: Follow mode
            AddSectionLabel("跟随模式", pad, y);
            y += 20;
            _btnCompanion = CreatePillButton("陪伴追随", pad, y, halfW, 30, delegate { _onMode(FollowMode.Companion); RefreshUi(); });
            _btnSticky = CreatePillButton("紧贴光标", pad + halfW + 8, y, halfW, 30, delegate { _onMode(FollowMode.Sticky); RefreshUi(); });
            y += 40;

            // Section 3: Size
            AddSectionLabel("小猫尺寸", pad, y);
            y += 20;
            int thirdW = (innerW - 12) / 3;
            _btnSmall = CreatePillButton("小 0.75x", pad, y, thirdW, 28, delegate { _onScale(0.75f); RefreshUi(); });
            _btnNormal = CreatePillButton("标准 1.0x", pad + thirdW + 6, y, thirdW, 28, delegate { _onScale(1.0f); RefreshUi(); });
            _btnLarge = CreatePillButton("大 1.35x", pad + (thirdW + 6) * 2, y, thirdW, 28, delegate { _onScale(1.35f); RefreshUi(); });
            y += 38;

            // Section 4: Quick toggles
            AddSectionLabel("常用开关", pad, y);
            y += 20;
            _btnSound = CreatePillButton("喵声：开", pad, y, halfW, 30, delegate { _onToggleSound(); RefreshUi(); });
            _btnVisible = CreatePillButton("显示：开", pad + halfW + 8, y, halfW, 30, delegate { _onToggleVisible(); RefreshUi(); });
            y += 36;
            _btnBones = CreatePillButton("骨骼显示", pad, y, thirdW, 28, delegate { _onToggleBones(); RefreshUi(); });
            _btnAutoStart = CreatePillButton("开机自启", pad + thirdW + 6, y, thirdW, 28, delegate { _onToggleAutoStart(); RefreshUi(); });
            _btnHud = CreatePillButton("调试HUD", pad + (thirdW + 6) * 2, y, thirdW, 28, delegate { _onToggleHud(); RefreshUi(); });
            y += 38;

            // Section 5: Interactive action playground strip
            AddSectionLabel("动作试玩", pad, y);
            y += 20;
            string[] demoNames = new string[] { "左键", "右键", "中键", "滚轮", "拖拽", "加载", "轻晃", "猛晃", "睡觉", "喵!" };
            CatAction[] demoActions = new CatAction[]
            {
                CatAction.LeftClick, CatAction.RightClick, CatAction.MiddleClick, CatAction.Scroll, CatAction.Drag,
                CatAction.Load, CatAction.ShakeGently, CatAction.ShakeHard, CatAction.Sleep, CatAction.Meow
            };
            int demoCols = 5;
            int demoGap = 5;
            int demoW = (innerW - demoGap * (demoCols - 1)) / demoCols;
            for (int i = 0; i < demoNames.Length; i++)
            {
                int r = i / demoCols;
                int c = i % demoCols;
                CatAction act = demoActions[i];
                Button b = CreatePillButton(demoNames[i], pad + c * (demoW + demoGap), y + r * 30, demoW, 25, delegate { _onDemo(act); });
                b.Font = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Regular);
            }
            y += 66;

            // Footer Exit button
            Button btnExit = CreatePillButton("退出 Cat Cursor Win", pad, y, innerW, 30, delegate { Hide(); _onExit(); });
            btnExit.BackColor = DangerBg;
            btnExit.ForeColor = DangerFg;
            btnExit.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 249, 218, 222);
        }

        private void AddSectionLabel(string text, int x, int y)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Font = new Font("Microsoft YaHei UI", 8.2f, FontStyle.Bold);
            lbl.ForeColor = TextMuted;
            lbl.AutoSize = true;
            lbl.Location = new Point(x, y);
            Controls.Add(lbl);
        }

        private Button CreatePillButton(string text, int x, int y, int w, int h, EventHandler onClick)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Location = new Point(x, y);
            btn.Size = new Size(w, h);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = BtnIdleBg;
            btn.ForeColor = BtnIdleFg;
            btn.Cursor = Cursors.Hand;
            btn.TabStop = false;
            btn.Click += onClick;
            Controls.Add(btn);
            return btn;
        }

        private static void SetActive(Button btn, bool active, Color activeBg)
        {
            btn.BackColor = active ? activeBg : BtnIdleBg;
            btn.ForeColor = active ? BtnActiveFg : BtnIdleFg;
        }

        public void RefreshUi()
        {
            SetActive(_btnBlack, _state.Coat == CatCoat.Black, BtnActiveBg);
            SetActive(_btnOrange, _state.Coat == CatCoat.Orange, AccentOrange);

            SetActive(_btnCompanion, _state.Mode == FollowMode.Companion, BtnActiveBg);
            SetActive(_btnSticky, _state.Mode == FollowMode.Sticky, BtnActiveBg);

            SetActive(_btnSmall, Math.Abs(_state.Scale - 0.75f) < 0.05f, BtnActiveBg);
            SetActive(_btnNormal, Math.Abs(_state.Scale - 1.0f) < 0.05f, BtnActiveBg);
            SetActive(_btnLarge, Math.Abs(_state.Scale - 1.35f) < 0.05f, BtnActiveBg);

            _btnSound.Text = _state.SoundEnabled ? "喵声：开启" : "喵声：已静音";
            SetActive(_btnSound, _state.SoundEnabled, BtnActiveBg);

            bool vis = _getVisible();
            _btnVisible.Text = vis ? "小猫：显示中" : "小猫：已隐藏";
            SetActive(_btnVisible, vis, BtnActiveBg);

            SetActive(_btnBones, _state.ShowBones, BtnActiveBg);
            SetActive(_btnAutoStart, SettingsStore.IsAutoStartEnabled(), BtnActiveBg);
            SetActive(_btnHud, _getDebugHud(), BtnActiveBg);
        }

        public void ShowNearCursor()
        {
            RefreshUi();
            Point cur = Cursor.Position;
            Screen scr = Screen.FromPoint(cur);
            Rectangle wa = scr.WorkingArea;

            int x = cur.X - Width / 2;
            int y = cur.Y - Height - 12;

            if (x + Width > wa.Right - 10) x = wa.Right - Width - 10;
            if (x < wa.Left + 10) x = wa.Left + 10;
            if (y < wa.Top + 10) y = cur.Y + 16;
            if (y + Height > wa.Bottom - 10) y = wa.Bottom - Height - 10;

            Location = new Point(x, y);
            Show();
            Activate();
        }
    }
}
