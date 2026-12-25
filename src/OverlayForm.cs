using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace CatCursorWin
{
    internal sealed class OverlayForm : Form
    {
        private readonly MouseTracker _mouse = new MouseTracker();
        private readonly CatState _state = new CatState();
        private readonly CatRenderer _renderer = new CatRenderer();
        private readonly MeowSynth _meow = new MeowSynth();
        private readonly FrogLaughAudio _laugh = new FrogLaughAudio();
        private readonly LayeredSurface _surface;

        // High-precision 90-120fps frame pacing using winmm 1ms timer + Application.Idle loop
        private readonly Stopwatch _frameClock = Stopwatch.StartNew();
        private readonly System.Windows.Forms.Timer _watchdogTimer;
        private double _lastTickSec;
        private double _lastTopmostSec;
        private bool _timerPeriodSet;
        private bool _closing;

        private readonly NotifyIcon _trayIcon;
        private Icon _currentIcon;
        private SettingsPopupForm _settingsPopup;
        private MouseTracker.ButtonPress _lastPopupPress;
        private MouseTracker.ButtonPress _dismissedBy;
        private MouseButtons _popupButtons;
        private bool _catVisible = true;

        private ToolStripMenuItem _miBlack;
        private ToolStripMenuItem _miOrange;
        private ToolStripMenuItem _miDoro, _miFrog, _miVoiceDemo;
        private ToolStripMenuItem _miLeftDemo, _miRightDemo, _miMiddleDemo, _miDragDemo;
        private ToolStripMenuItem _miCompanion;
        private ToolStripMenuItem _miSticky;
        private ToolStripMenuItem _miScaleSmall;
        private ToolStripMenuItem _miScaleNormal;
        private ToolStripMenuItem _miScaleLarge;
        private ToolStripMenuItem _miSound;
        private ToolStripMenuItem _miShowBones;
        private ToolStripMenuItem _miDebugHud;
        private ToolStripMenuItem _miVisible;
        private ToolStripMenuItem _miAutoStart;
        private bool _debugHud;

        private readonly EventWaitHandle _showSettings;
        private double _nextSettingsCheck;

        public OverlayForm(EventWaitHandle showSettings)
        {
            _showSettings = showSettings;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(CatRenderer.CanvasSize, CatRenderer.CanvasSize);
            Location = new Point(-1000, -1000);

            _surface = new LayeredSurface(CatRenderer.CanvasSize, CatRenderer.CanvasSize);

            SettingsStore.Load(_state);
            _state.OnMeowRequested += HandleMeowRequested;

            _currentIcon = IconBuilder.CreateCatIcon(_state.Coat);
            Icon = _currentIcon;
            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _currentIcon;
            _trayIcon.Text = "Cat Cursor Win · 单击打开快捷设置";
            _trayIcon.Visible = true;
            _trayIcon.ContextMenuStrip = BuildTrayMenu();
            _trayIcon.MouseClick += OnTrayMouseClick;

            _settingsPopup = new SettingsPopupForm(
                _state,
                delegate { return _catVisible; },
                delegate { return _debugHud; },
                SetCoat,
                SetMode,
                SetScale,
                ToggleSound,
                ToggleVisible,
                ToggleBones,
                ToggleDebugHud,
                ToggleAutoStart,
                Demo,
                delegate { Close(); });
            _settingsPopup.VisibleChanged += OnPopupVisibilityChanged;

            RefreshMenuChecks();

            // Watchdog timer guarantees rendering continues even while a tray context menu is open
            _watchdogTimer = new System.Windows.Forms.Timer();
            _watchdogTimer.Interval = 12;
            _watchdogTimer.Tick += delegate { StepFrameIfDue(0.008); };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style = NativeMethods.WS_POPUP;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED
                            | NativeMethods.WS_EX_TRANSPARENT
                            | NativeMethods.WS_EX_TOPMOST
                            | NativeMethods.WS_EX_TOOLWINDOW
                            | NativeMethods.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_INPUT)
            {
                _mouse.ProcessRawInput(m.LParam);
            }
            base.WndProc(ref m);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try
            {
                NativeMethods.timeBeginPeriod(1);
                _timerPeriodSet = true;
            }
            catch
            {
            }

            NativeMethods.POINT pt;
            NativeMethods.GetCursorPos(out pt);
            _state.InitializeAt(pt.X, pt.Y);
            _mouse.RegisterRawInput(Handle);
            _mouse.Start();
            _lastTickSec = _frameClock.Elapsed.TotalSeconds;

            Application.Idle += OnApplicationIdle;
            _watchdogTimer.Start();

            _trayIcon.ShowBalloonTip(
                2200,
                "Cat Cursor Win v2.5 已启动",
                "单击托盘角色图标或再次运行程序，打开快捷设置和动作试玩。",
                ToolTipIcon.None);
        }

        private void OnPopupVisibilityChanged(object sender, EventArgs e)
        {
            MouseTracker.ButtonPress press = _mouse.LastPress;
            if (_settingsPopup.Visible)
            {
                _lastPopupPress = press;
                _dismissedBy = null;
                _popupButtons = Control.MouseButtons;
            }
            else if (press != null && press != _lastPopupPress && !_settingsPopup.ContainsScreenPoint(press.Position))
            {
                // A tray press can deactivate the panel before NotifyIcon sends MouseClick on release.
                _dismissedBy = press;
            }
        }

        private void DismissOnOutsideClick()
        {
            MouseTracker.ButtonPress press = _mouse.LastPress;
            MouseButtons buttons = Control.MouseButtons;
            bool down = (buttons & ~_popupButtons) != 0;
            _popupButtons = buttons;
            if (press != _lastPopupPress)
            {
                if (!_settingsPopup.ContainsScreenPoint(press.Position)) _settingsPopup.Hide();
                else _lastPopupPress = press;
            }
            else if (down && !_settingsPopup.ContainsScreenPoint(Cursor.Position))
            {
                // Polling fallback if the hook is unavailable.
                _settingsPopup.Hide();
            }
        }

        private void OnTrayMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (_dismissedBy != null && _dismissedBy == _mouse.LastPress)
                {
                    _dismissedBy = null;
                    return;
                }
                if (_settingsPopup.Visible)
                {
                    _settingsPopup.Hide();
                }
                else
                {
                    _settingsPopup.ShowNearCursor();
                }
            }
        }

        private void OnApplicationIdle(object sender, EventArgs e)
        {
            NativeMethods.MSG msg;
            // Drive smooth ~100-120fps frame loop while no Win32 UI message is queued
            const double targetFrameSec = 1.0 / 120.0; // 8.33ms
            while (!_closing && !NativeMethods.PeekMessage(out msg, IntPtr.Zero, 0, 0, 0))
            {
                double now = _frameClock.Elapsed.TotalSeconds;
                double elapsed = now - _lastTickSec;
                if (elapsed >= targetFrameSec)
                {
                    StepFrame(now);
                }
                else
                {
                    int sleepMs = (int)((targetFrameSec - elapsed) * 1000.0);
                    if (sleepMs > 1)
                    {
                        Thread.Sleep(sleepMs - 1);
                    }
                    else
                    {
                        Thread.Sleep(1);
                    }
                }
            }
        }

        private void StepFrameIfDue(double minInterval)
        {
            if (_closing) return;
            double now = _frameClock.Elapsed.TotalSeconds;
            if (now - _lastTickSec >= minInterval)
            {
                StepFrame(now);
            }
        }

        private void StepFrame(double now)
        {
            try
            {
                double frameElapsed = now - _lastTickSec;
                float dt = (float)frameElapsed;
                _lastTickSec = now;
                if (dt <= 0f) dt = 0.0083f;
                if (dt > 0.05f) dt = 0.05f;

                // Relaunch opens settings even when the icon is in the tray overflow.
                if (now >= _nextSettingsCheck)
                {
                    _nextSettingsCheck = now + 0.2;
                    if (_showSettings.WaitOne(0))
                    {
                        _trayIcon.Visible = false;
                        _trayIcon.Visible = true;
                        _settingsPopup.ShowNearCursor();
                    }
                }

                if (_settingsPopup.Visible) DismissOnOutsideClick();
                if (!_catVisible)
                {
                    return;
                }

                MouseSnapshot snap = _mouse.Sample(dt);
                bool overPanel = _settingsPopup.Visible &&
                    _settingsPopup.ContainsScreenPoint(new Point((int)snap.CursorX, (int)snap.CursorY));
                // A button release can start a demo before this frame sees its mouse-down.
                if (overPanel)
                {
                    snap.LeftClicked = snap.RightClicked = snap.MiddleClicked = false;
                    snap.ShakeHard = snap.ShakeGentle = snap.IsDragging = false;
                }
                _state.Update(_state.Action == CatAction.Laugh ? (float)frameElapsed : dt, snap);
                _laugh.Sync(_state, _catVisible);
                _renderer.Render(_surface.Bitmap, _state);

                if (_debugHud)
                {
                    using (Graphics dg = Graphics.FromImage(_surface.Bitmap))
                    using (Font f = new Font("Consolas", 8f, FontStyle.Bold))
                    using (SolidBrush bg = new SolidBrush(Color.FromArgb(190, 20, 22, 28)))
                    {
                        string info = string.Format("{0} R:{1} C:{2} W:{3}",
                            _state.Action,
                            _mouse.RawInputRegistered ? "1" : "0",
                            _mouse.DebugClickCount,
                            _mouse.DebugScrollCount);
                        dg.FillRectangle(bg, 14, CatRenderer.CanvasSize - 24, CatRenderer.CanvasSize - 28, 18);
                        dg.DrawString(info, f, Brushes.Yellow, 18, CatRenderer.CanvasSize - 22);
                    }
                }

                int winX = (int)Math.Round(_state.X - CatRenderer.CanvasSize * 0.5f);
                int winY = (int)Math.Round(_state.Y - CatRenderer.CanvasSize * 0.70f);
                // Keep the companion beside the panel instead of obscuring the controls.
                if (overPanel)
                {
                    Rectangle panel = _settingsPopup.Bounds;
                    Rectangle area = Screen.FromRectangle(panel).WorkingArea;
                    int mid = CatRenderer.CanvasSize / 2;
                    int gap = (int)(64 * _state.Scale);
                    bool left = panel.Left - area.Left >= area.Right - panel.Right;
                    winX = (left ? panel.Left - gap : panel.Right + gap) - mid;
                    winY = Math.Max(area.Top, Math.Min(area.Bottom - CatRenderer.CanvasSize,
                        (int)snap.CursorY - mid));
                }
                _surface.Present(Handle, winX, winY);

                if (now - _lastTopmostSec > 1.5)
                {
                    _lastTopmostSec = now;
                    NativeMethods.SetWindowPos(
                        Handle,
                        NativeMethods.HWND_TOPMOST,
                        0, 0, 0, 0,
                        NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
                }
            }
            catch
            {
            }
        }

        private void HandleMeowRequested()
        {
            if (_state.SoundEnabled && _catVisible && _state.Coat != CatCoat.Frog)
            {
                _meow.Play();
            }
        }

        private ContextMenuStrip BuildTrayMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripMenuItem header = new ToolStripMenuItem("打开快捷设置面板...");
            header.Font = new Font(header.Font, FontStyle.Bold);
            header.Click += delegate { _settingsPopup.ShowNearCursor(); };
            menu.Items.Add(header);
            menu.Items.Add(new ToolStripSeparator());

            _miBlack = new ToolStripMenuItem("黑猫 (Black cat)", null, delegate { SetCoat(CatCoat.Black); });
            _miOrange = new ToolStripMenuItem("橘猫 (Orange cat)", null, delegate { SetCoat(CatCoat.Orange); });
            _miDoro = new ToolStripMenuItem("Doro · 粉色玫瑰", null, delegate { SetCoat(CatCoat.Doro); });
            menu.Items.Add(_miBlack);
            menu.Items.Add(_miOrange);
            menu.Items.Add(_miDoro);
            _miFrog = new ToolStripMenuItem("奶蛙 · 捧腹大笑", null, delegate { SetCoat(CatCoat.Frog); });
            menu.Items.Add(_miFrog);
            menu.Items.Add(new ToolStripSeparator());

            _miCompanion = new ToolStripMenuItem("陪伴追随模式（推荐）", null, delegate { SetMode(FollowMode.Companion); });
            _miSticky = new ToolStripMenuItem("紧贴光标模式", null, delegate { SetMode(FollowMode.Sticky); });
            menu.Items.Add(_miCompanion);
            menu.Items.Add(_miSticky);
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem miSize = new ToolStripMenuItem("角色尺寸");
            _miScaleSmall = new ToolStripMenuItem("小 (0.75x)", null, delegate { SetScale(0.75f); });
            _miScaleNormal = new ToolStripMenuItem("标准 (1.0x)", null, delegate { SetScale(1.0f); });
            _miScaleLarge = new ToolStripMenuItem("大 (1.35x)", null, delegate { SetScale(1.35f); });
            miSize.DropDownItems.Add(_miScaleSmall);
            miSize.DropDownItems.Add(_miScaleNormal);
            miSize.DropDownItems.Add(_miScaleLarge);
            menu.Items.Add(miSize);

            ToolStripMenuItem miDemo = new ToolStripMenuItem("互动动作演示");
            _miLeftDemo = new ToolStripMenuItem("", null, delegate { Demo(CatAction.LeftClick); });
            miDemo.DropDownItems.Add(_miLeftDemo);
            _miRightDemo = new ToolStripMenuItem("", null, delegate { Demo(CatAction.RightClick); });
            miDemo.DropDownItems.Add(_miRightDemo);
            _miMiddleDemo = new ToolStripMenuItem("", null, delegate { Demo(CatAction.MiddleClick); });
            miDemo.DropDownItems.Add(_miMiddleDemo);
            _miDragDemo = new ToolStripMenuItem("", null, delegate { Demo(CatAction.Drag); });
            miDemo.DropDownItems.Add(_miDragDemo);
            miDemo.DropDownItems.Add(new ToolStripMenuItem("滚轮翻滚 (Scroll)", null, delegate { Demo(CatAction.Scroll); }));
            miDemo.DropDownItems.Add(new ToolStripMenuItem("加载转圈 (Load)", null, delegate { Demo(CatAction.Load); }));
            miDemo.DropDownItems.Add(new ToolStripMenuItem("轻晃摇摆 (Shake gently)", null, delegate { Demo(CatAction.ShakeGently); }));
            miDemo.DropDownItems.Add(new ToolStripMenuItem("猛晃翻倒 (Shake hard)", null, delegate { Demo(CatAction.ShakeHard); }));
            miDemo.DropDownItems.Add(new ToolStripMenuItem("趴下睡觉 (Rest)", null, delegate { Demo(CatAction.Sleep); }));
            _miVoiceDemo = new ToolStripMenuItem("喵一声", null, delegate { Demo(CatAction.Meow); });
            miDemo.DropDownItems.Add(_miVoiceDemo);
            menu.Items.Add(miDemo);
            menu.Items.Add(new ToolStripSeparator());

            _miSound = new ToolStripMenuItem("开启喵声音效", null, delegate { ToggleSound(); });
            menu.Items.Add(_miSound);

            _miShowBones = new ToolStripMenuItem("显示骨骼 (Show bones)", null, delegate { ToggleBones(); });
            menu.Items.Add(_miShowBones);

            _miDebugHud = new ToolStripMenuItem("调试状态显示 (HUD)", null, delegate { ToggleDebugHud(); });
            menu.Items.Add(_miDebugHud);

            _miVisible = new ToolStripMenuItem("显示角色", null, delegate { ToggleVisible(); });
            menu.Items.Add(_miVisible);

            _miAutoStart = new ToolStripMenuItem("开机自动启动", null, delegate { ToggleAutoStart(); });
            menu.Items.Add(_miAutoStart);

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("退出", null, delegate { Close(); }));

            return menu;
        }

        private void SetCoat(CatCoat coat)
        {
            _laugh.Stop();
            _state.Coat = coat;
            SettingsStore.Save(_state);
            UpdateTrayIcon();
            RefreshMenuChecks();
            _state.TriggerDemoAction(coat == CatCoat.Frog ? CatAction.RightClick : CatAction.Meow);
        }

        private void SetMode(FollowMode mode)
        {
            _state.Mode = mode;
            SettingsStore.Save(_state);
            RefreshMenuChecks();
        }

        private void SetScale(float scale)
        {
            _state.Scale = scale;
            SettingsStore.Save(_state);
            RefreshMenuChecks();
        }

        private void Demo(CatAction action)
        {
            if (!_catVisible) ToggleVisible();
            _state.TriggerDemoAction(_state.Coat == CatCoat.Frog && action == CatAction.Meow ? CatAction.Laugh : action);
        }

        private void ToggleVisible()
        {
            _laugh.Stop();
            if (_state.Action == CatAction.Laugh) _state.Action = CatAction.Idle;
            _catVisible = !_catVisible;
            if (!_catVisible)
            {
                using (Graphics g = Graphics.FromImage(_surface.Bitmap))
                {
                    g.Clear(Color.Transparent);
                }
                _surface.Present(Handle, -1000, -1000);
            }
            RefreshMenuChecks();
        }

        private void ToggleSound()
        {
            _state.SoundEnabled = !_state.SoundEnabled;
            SettingsStore.Save(_state);
            RefreshMenuChecks();
            if (!_state.SoundEnabled) _laugh.Stop();
            else if (_state.Coat == CatCoat.Frog) Demo(CatAction.Laugh);
            else _meow.Play();
        }

        private void ToggleBones()
        {
            _state.ShowBones = !_state.ShowBones;
            RefreshMenuChecks();
        }

        private void ToggleDebugHud()
        {
            _debugHud = !_debugHud;
            RefreshMenuChecks();
        }

        private void ToggleAutoStart()
        {
            bool next = !SettingsStore.IsAutoStartEnabled();
            SettingsStore.SetAutoStart(next, Application.ExecutablePath);
            RefreshMenuChecks();
        }

        private void UpdateTrayIcon()
        {
            Icon next = IconBuilder.CreateCatIcon(_state.Coat);
            Icon prev = _currentIcon;
            _currentIcon = next;
            _trayIcon.Icon = next;
            Icon = next;
            if (prev != null) prev.Dispose();
        }

        private void RefreshMenuChecks()
        {
            _miBlack.Checked = _state.Coat == CatCoat.Black;
            _miOrange.Checked = _state.Coat == CatCoat.Orange;
            _miDoro.Checked = _state.Coat == CatCoat.Doro;
            _miFrog.Checked = _state.Coat == CatCoat.Frog;
            _miLeftDemo.Text = _miFrog.Checked ? "左键马步出掌" : "左键扑拍";
            _miRightDemo.Text = _miFrog.Checked ? "右键定格比耶" : "右键爱心招手";
            _miMiddleDemo.Text = _miFrog.Checked ? "中键吐舌扮兔" : "中键星星跳";
            _miDragDemo.Text = _miFrog.Checked ? "拖拽扎马步" : "拖拽扑抓";
            _miVoiceDemo.Text = _miFrog.Checked ? "捧腹大笑" : "喵一声";
            _miSound.Text = _miFrog.Checked ? "开启笑声" : "开启喵声音效";
            _miCompanion.Checked = _state.Mode == FollowMode.Companion;
            _miSticky.Checked = _state.Mode == FollowMode.Sticky;
            _miScaleSmall.Checked = Math.Abs(_state.Scale - 0.75f) < 0.05f;
            _miScaleNormal.Checked = Math.Abs(_state.Scale - 1.0f) < 0.05f;
            _miScaleLarge.Checked = Math.Abs(_state.Scale - 1.35f) < 0.05f;
            _miSound.Checked = _state.SoundEnabled;
            _miShowBones.Checked = _state.ShowBones;
            _miDebugHud.Checked = _debugHud;
            _miVisible.Checked = _catVisible;
            _miAutoStart.Checked = SettingsStore.IsAutoStartEnabled();
            if (_settingsPopup != null && !_settingsPopup.IsDisposed)
            {
                _settingsPopup.RefreshUi();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _closing = true;
            Application.Idle -= OnApplicationIdle;
            _watchdogTimer.Stop();
            _watchdogTimer.Dispose();
            if (_timerPeriodSet)
            {
                try { NativeMethods.timeEndPeriod(1); } catch { }
                _timerPeriodSet = false;
            }
            if (_settingsPopup != null && !_settingsPopup.IsDisposed)
            {
                _settingsPopup.VisibleChanged -= OnPopupVisibilityChanged;
                _settingsPopup.Close();
                _settingsPopup.Dispose();
            }
            _laugh.Dispose();
            _mouse.Dispose();
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            if (_currentIcon != null) _currentIcon.Dispose();
            _renderer.Dispose();
            _surface.Dispose();
            base.OnFormClosing(e);
        }
    }
}
