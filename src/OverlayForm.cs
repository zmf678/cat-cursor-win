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
        private LayeredSurface _surface;
        private readonly PawCompanion _paw = new PawCompanion();
        private readonly ToolStripMenuItem[] _pawItems = new ToolStripMenuItem[PawCompanion.Names.Length - (int)CatCoat.PawBlack];
        private ToolStripMenuItem _pawMenu, _extraActions;
        private readonly Random _random = new Random();
        private bool _suppressClick;
        private Rectangle _desktop;
        private float _dpi = 1;
        private double _nextScreenCheck;
        private Rectangle _monitor;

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
                _state, _paw,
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
            _watchdogTimer.Tick += delegate { StepFrameIfDue(); };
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
                "Cat Cursor Win v" + typeof(OverlayForm).Assembly.GetName().Version.ToString(3) + " 已启动",
                "单击托盘图标选择伙伴。松宝会在按下中键时送出超棒贴纸。",
                ToolTipIcon.None);
        }

        private void OnPopupVisibilityChanged(object sender, EventArgs e)
        {
            _paw.Reset();
            _suppressClick = true;
            _nextScreenCheck = 0;
            _laugh.Stop();
            if (_state.Action == CatAction.Laugh) _state.Action = CatAction.Idle;
            _state.InitializeAt(Cursor.Position.X, Cursor.Position.Y);
            _state.VelX = _state.VelY = 0;
            MouseTracker.ButtonPress press = _mouse.LastPress;
            if (_settingsPopup.Visible)
            {
                ClearOverlay();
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

        private double FrameInterval()
        {
            if (_settingsPopup.Visible) return 1.0 / 60;
            if (!_catVisible) return .10;
            bool sleeping = _state.Is3D ? _paw.ActionName == "sleep" : _state.Action == CatAction.Sleep;
            if(_state.IsSongbao)
            {
                if(sleeping)return 1.0/24;
                if(_paw.ActionName=="idle" || _paw.ActionName=="sit")return 1.0/40;
                return 1.0/60;
            }
            return sleeping ? 1.0 / 30 : 1.0 / 120;
        }

        private void OnApplicationIdle(object sender, EventArgs e)
        {
            NativeMethods.MSG msg;
            while (!_closing && !NativeMethods.PeekMessage(out msg, IntPtr.Zero, 0, 0, 0))
            {
                double now = _frameClock.Elapsed.TotalSeconds;
                // Let the watchdog service a hidden companion without a busy loop.
                if (!_catVisible && !_settingsPopup.Visible) return;
                double targetFrameSec = FrameInterval();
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
                        Thread.Sleep(Math.Min(7, sleepMs - 1));
                    }
                    else
                    {
                        Thread.Sleep(1);
                    }
                }
            }
        }

        private void StepFrameIfDue()
        {
            if (_closing) return;
            double now = _frameClock.Elapsed.TotalSeconds;
            if (now - _lastTickSec >= FrameInterval())
            {
                StepFrame(now);
            }
        }

        private void ClearOverlay()
        {
            using (Graphics g = Graphics.FromImage(_surface.Bitmap)) g.Clear(Color.Transparent);
            _surface.Present(Handle, -1000, -1000);
        }

        private void SizeSurface(int side)
        {
            if (side == _surface.Width) return;
            LayeredSurface old = _surface;
            _surface = new LayeredSurface(side, side);
            old.Dispose();
        }

        private bool _inFrame;
        private void StepFrame(double now)
        {
            if (_inFrame) return;
            _inFrame = true;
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
                bool stage = _settingsPopup.Visible;
                MouseSnapshot snap = _mouse.Sample(dt);
                if (!_catVisible && !stage) return;
                if (_suppressClick)
                {
                    snap.LeftClicked = snap.RightClicked = snap.MiddleClicked = false;
                    snap.ScrollDelta = 0;
                    _suppressClick = false;
                }
                if (stage) snap = _settingsPopup.StageInput(snap);

                int winX = 0, winY = 0;
                if (_state.Is3D)
                {
                    Point pointer = new Point((int)snap.CursorX, (int)snap.CursorY);
                    if (!stage && (now >= _nextScreenCheck || !_monitor.Contains(pointer)))
                    {
                        _monitor = Screen.FromPoint(pointer).Bounds;
                        _desktop = SystemInformation.VirtualScreen;
                        _dpi = NativeMethods.ScaleAt(pointer);
                        _nextScreenCheck = now + 1;
                    }
                    float unit = stage ? 1f : Math.Min(4f, _state.Scale * _dpi);
                    _paw.Step(_state, snap, stage ? PawCompanion.StageArea : _desktop, unit,
                        now, dt, stage, _catVisible);
                    if (!stage)
                    {
                        SizeSurface(PawCompanion.CanvasSide(unit));
                        Point origin = _paw.RenderDesktop(_surface, _state);
                        winX = origin.X;
                        winY = origin.Y;
                    }
                }
                else
                {
                    _state.OnStage = stage;
                    _state.Update(_state.Action == CatAction.Laugh ? (float)frameElapsed : dt, snap);
                    _laugh.Sync(_state, _catVisible);
                    if (_state.Coat == CatCoat.Doro) _paw.StepClassicDoro(_state,now,_catVisible);
                    if (!stage)
                    {
                        SizeSurface(CatRenderer.CanvasSize);
                        _renderer.Render(_surface.Bitmap, _state);
                        winX = (int)Math.Round(_state.X - _surface.Width * .5f);
                        winY = (int)Math.Round(_state.Y - _surface.Height * .70f);
                    }
                }
                if (stage)
                {
                    _settingsPopup.RefreshStage();
                    return;
                }

                if (_debugHud)
                {
                    using (Graphics dg = Graphics.FromImage(_surface.Bitmap))
                    using (Font f = new Font("Consolas", 8f, FontStyle.Bold))
                    using (SolidBrush bg = new SolidBrush(Color.FromArgb(190, 20, 22, 28)))
                    {
                        string info = string.Format("{0} R:{1} C:{2} W:{3}",
                            _state.Is3D ? _paw.ActionName : _state.Action.ToString(),
                            _mouse.RawInputRegistered ? "1" : "0",
                            _mouse.DebugClickCount,
                            _mouse.DebugScrollCount);
                        dg.FillRectangle(bg, 14, _surface.Height - 24, _surface.Width - 28, 18);
                        dg.DrawString(info, f, Brushes.Yellow, 18, _surface.Height - 22);
                    }
                }

                if (!_surface.Present(Handle, winX, winY))
                    Debug.WriteLine("Could not present the layered companion window.");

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
            catch (Exception error)
            {
                Debug.WriteLine(error);
            }
            finally { _inFrame = false; }
        }

        private void HandleMeowRequested()
        {
            if (_state.SoundEnabled && _catVisible && !_state.IsDoro && _state.Coat != CatCoat.Frog)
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
            _pawMenu = new ToolStripMenuItem("3D 伙伴");
            for (int i = 0; i < _pawItems.Length; i++)
            {
                CatCoat coat = CatCoat.PawBlack + i;
                _pawItems[i] = new ToolStripMenuItem(PawCompanion.Names[(int)coat], null, delegate { SetCoat(coat); });
                _pawMenu.DropDownItems.Add(_pawItems[i]);
            }
            _pawMenu.DropDownItems.Add(new ToolStripMenuItem("随机花色", null, delegate { SetCoat(_state.Random3D(_random)); }));
            menu.Items.Add(_pawMenu);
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
            _extraActions = new ToolStripMenuItem("3D 伙伴特技");
            _extraActions.DropDownItems.Add(new ToolStripMenuItem("摸头呼噜", null, delegate { Demo(CatAction.Pet); }));
            for (int i = 10; i < PawCompanion.Actions.Length; i++)
            {
                CatAction action = PawCompanion.Actions[i];
                _extraActions.DropDownItems.Add(new ToolStripMenuItem(PawCompanion.Labels[i], null, delegate { Demo(action); }));
            }
            miDemo.DropDownItems.Add(_extraActions);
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
            _paw.Reset();
            _state.Coat = coat;
            _state.Action = CatAction.Idle;
            _state.ActionLockTimer = _state.MeowBubbleTimer = _state.ActionTime = 0;
            _state.VelX = _state.VelY = 0;
            _state.InitializeAt(Cursor.Position.X, Cursor.Position.Y);
            _nextScreenCheck = 0;
            SettingsStore.Save(_state);
            UpdateTrayIcon();
            RefreshMenuChecks();
            if (_state.Is3D) _paw.Preview(_state.HasVoice ? CatAction.Idle : CatAction.Sit);
            else _state.TriggerDemoAction(coat == CatCoat.Frog ? CatAction.RightClick : CatAction.Meow);
        }

        private void SetMode(FollowMode mode)
        {
            _paw.Reset();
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
            if (_state.Is3D) _paw.Preview(action);
            else _state.TriggerDemoAction(_state.Coat == CatCoat.Frog && action == CatAction.Meow ? CatAction.Laugh : action);
        }

        private void ToggleVisible()
        {
            _laugh.Stop();
            if (_state.Action == CatAction.Laugh) _state.Action = CatAction.Idle;
            _catVisible = !_catVisible;
            _paw.Reset();
            _suppressClick = true;
            if (!_catVisible) ClearOverlay();
            RefreshMenuChecks();
        }

        private void ToggleSound()
        {
            _state.SoundEnabled = !_state.SoundEnabled;
            SettingsStore.Save(_state);
            RefreshMenuChecks();
            if (!_state.SoundEnabled) { _laugh.Stop(); _paw.StopSound(); }
            else if (_state.Is3D) _paw.Preview(CatAction.Meow);
            else if (_state.Coat == CatCoat.Frog) Demo(CatAction.Laugh);
            else if (_state.Coat == CatCoat.Doro) Demo(CatAction.DoroHello);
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
            bool paw = _state.Is3D;
            _pawMenu.Checked = paw;
            _extraActions.Available = paw;
            _extraActions.DropDownItems[0].Text = _state.HasVoice ? "摸头" : "摸头呼噜";
            for (int i = 0; i < _pawItems.Length; i++) _pawItems[i].Checked = i == _state.FurIndex;
            if (paw)
            {
                _miLeftDemo.Text = "左爪轻拍";
                _miRightDemo.Text = "右爪轻拍";
                _miMiddleDemo.Text = "双爪拍击";
                _miDragDemo.Text = _state.IsNuonuo ? "抱遥控器" : _state.IsPhoebe ? "推雪球" : _state.IsDoro3D ? "推橘子" : "抱毛线球";
                _miSound.Text = _state.HasVoice ? "开启角色语音" : "开启互动音效";
                if (_state.IsSongbao)
                {
                    _miMiddleDemo.Text = "中键 · 超棒贴纸";
                    _miDragDemo.Text = "推松果";
                    _miVoiceDemo.Text = "松宝 · 等等我";
                }
                if (_state.IsPhoebe || _state.IsNuonuo)
                {
                    _miVoiceDemo.Text = _state.IsNuonuo ? "糯糯" : "哇菲比啾比";
                    _miLeftDemo.Text = "左手轻拍";
                    _miRightDemo.Text = "右手轻拍";
                    _miMiddleDemo.Text = _state.IsNuonuo ? "双手拍击 · 糯糯" : "双手拍击 · 菲啾比";
                }
            }
            if (_state.IsDoro)
            {
                _miVoiceDemo.Text = "说话 · Doro!";
                _miSound.Text = "开启角色语音";
                _miMiddleDemo.Text = _state.IsDoro3D ? "双手欢呼" : "星星跳 · 欢呼";
                if (_state.IsDoro3D)
                {
                    _miLeftDemo.Text = "左手轻拍";
                    _miRightDemo.Text = "右手轻拍";
                    _extraActions.DropDownItems[0].Text = "摸头";
                }
            }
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
            _paw.Dispose();
            _renderer.Dispose();
            _surface.Dispose();
            base.OnFormClosing(e);
        }
    }
}
