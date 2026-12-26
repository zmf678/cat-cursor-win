using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace CatCursorWin
{
    internal struct MouseSnapshot
    {
        public float CursorX;
        public float CursorY;
        public float VelocityX;
        public float VelocityY;
        public float Speed;
        public float IdleSeconds;
        public bool LeftDown;
        public bool IsDragging;
        public bool LeftClicked;
        public bool RightClicked;
        public bool MiddleClicked;
        public int ScrollDelta;
        public bool ShakeGentle;
        public bool ShakeHard;
        public bool SystemBusy;
        public bool VolumePressed;
        public bool ChasingDot;
    }

    internal sealed class MouseTracker : IDisposable
    {
        // Publish one immutable press to the UI thread. Never run UI code in the hook.
        internal sealed class ButtonPress
        {
            internal readonly System.Drawing.Point Position;

            internal ButtonPress(IntPtr data)
            {
                Position = new System.Drawing.Point(Marshal.ReadInt32(data), Marshal.ReadInt32(data, 4));
            }
        }

        internal volatile ButtonPress LastPress;

        private IntPtr _hookId = IntPtr.Zero;
        private readonly NativeMethods.LowLevelMouseProc _hookProc;
        private Thread _hookThread;
        private uint _hookThreadId;
        private readonly ManualResetEvent _hookReady = new ManualResetEvent(false);
        private volatile bool _disposed;

        private readonly Stopwatch _clock = Stopwatch.StartNew();

        private volatile bool _hookLeftHeld;
        private int _pendingLeftClick;
        private int _pendingRightClick;
        private int _pendingMiddleClick;
        private int _pendingScrollDelta;

        // Polling fallback on desktops where Windows permits it.
        private bool _prevLeftAsync;
        private bool _prevRightAsync;
        private bool _prevMiddleAsync;
        private double _lastLeftEventTime = -10.0;
        private double _lastRightEventTime = -10.0;
        private double _lastMiddleEventTime = -10.0;

        private float _leftDownX;
        private float _leftDownY;
        private bool _leftHeld;
        private bool _dragging;

        private bool _hasLastPos;
        private float _lastX;
        private float _lastY;
        private double _lastMoveTime;

        private int _lastDirX;
        private readonly Queue<double> _shakeEvents = new Queue<double>();
        private double _lastShakeGentleTime = -10.0;
        private double _lastShakeHardTime = -10.0;

        private double _lastBusyCheckTime = -10.0;
        private bool _cachedSystemBusy;
        private readonly IntPtr _waitCursor;
        private readonly IntPtr _appStartCursor;

        private bool _volKeyWasDown;
        private double _lastVolumeTrigger = -10.0;

        public MouseTracker()
        {
            _hookProc = HookCallback;
            _waitCursor = NativeMethods.LoadCursor(IntPtr.Zero, NativeMethods.IDC_WAIT);
            _appStartCursor = NativeMethods.LoadCursor(IntPtr.Zero, NativeMethods.IDC_APPSTARTING);
            _lastMoveTime = _clock.Elapsed.TotalSeconds;
        }

        public bool RawInputRegistered;
        public int DebugClickCount;
        public int DebugScrollCount;

        public void RegisterRawInput(IntPtr hwnd)
        {
            try
            {
                NativeMethods.RAWINPUTDEVICE[] rid = new NativeMethods.RAWINPUTDEVICE[1];
                rid[0].usUsagePage = NativeMethods.HID_USAGE_PAGE_GENERIC;
                rid[0].usUsage = NativeMethods.HID_USAGE_GENERIC_MOUSE;
                rid[0].dwFlags = NativeMethods.RIDEV_INPUTSINK;
                rid[0].hwndTarget = hwnd;
                RawInputRegistered = NativeMethods.RegisterRawInputDevices(
                    rid,
                    1,
                    (uint)Marshal.SizeOf(typeof(NativeMethods.RAWINPUTDEVICE)));
            }
            catch
            {
                RawInputRegistered = false;
            }
        }

        public void ProcessRawInput(IntPtr lParam)
        {
            uint dwSize = 0;
            uint headerSize = (uint)Marshal.SizeOf(typeof(NativeMethods.RAWINPUTHEADER));
            NativeMethods.GetRawInputData(lParam, NativeMethods.RID_INPUT, IntPtr.Zero, ref dwSize, headerSize);
            if (dwSize == 0 || dwSize > 1024) return;

            IntPtr buffer = Marshal.AllocHGlobal((int)dwSize);
            try
            {
                if (NativeMethods.GetRawInputData(lParam, NativeMethods.RID_INPUT, buffer, ref dwSize, headerSize) == dwSize)
                {
                    NativeMethods.RAWINPUT_MOUSE raw = (NativeMethods.RAWINPUT_MOUSE)Marshal.PtrToStructure(buffer, typeof(NativeMethods.RAWINPUT_MOUSE));
                    if (raw.header.dwType == NativeMethods.RIM_TYPEMOUSE)
                    {
                        ushort flags = raw.mouse.usButtonFlags;
                        if ((flags & NativeMethods.RI_MOUSE_LEFT_BUTTON_DOWN) != 0)
                        {
                            _hookLeftHeld = true;
                            Interlocked.Exchange(ref _pendingLeftClick, 1);
                            DebugClickCount++;
                        }
                        if ((flags & NativeMethods.RI_MOUSE_LEFT_BUTTON_UP) != 0)
                        {
                            _hookLeftHeld = false;
                        }
                        if ((flags & NativeMethods.RI_MOUSE_RIGHT_BUTTON_DOWN) != 0)
                        {
                            Interlocked.Exchange(ref _pendingRightClick, 1);
                            DebugClickCount++;
                        }
                        if ((flags & NativeMethods.RI_MOUSE_MIDDLE_BUTTON_DOWN) != 0)
                        {
                            Interlocked.Exchange(ref _pendingMiddleClick, 1);
                            DebugClickCount++;
                        }
                        if ((flags & NativeMethods.RI_MOUSE_WHEEL) != 0)
                        {
                            short wheelDelta = unchecked((short)raw.mouse.usButtonData);
                            if (wheelDelta != 0)
                            {
                                Interlocked.Add(ref _pendingScrollDelta, wheelDelta > 0 ? 1 : -1);
                                DebugScrollCount++;
                            }
                        }
                    }
                }
            }
            catch
            {
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        public void Start()
        {
            if (_hookThread != null || _disposed) return;

            // Seed async key states so holding a button at launch doesn't false-trigger
            _prevLeftAsync = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0;
            _prevRightAsync = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_RBUTTON) & 0x8000) != 0;
            _prevMiddleAsync = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_MBUTTON) & 0x8000) != 0;

            // Dedicated ultra-lightweight message-pump thread for WH_MOUSE_LL so it NEVER hits LowLevelHooksTimeout
            _hookThread = new Thread(HookThreadMain);
            _hookThread.IsBackground = true;
            _hookThread.Name = "CatCursorMouseHook";
            _hookThread.Start();
            _hookReady.WaitOne(1000);
        }

        private void HookThreadMain()
        {
            _hookThreadId = NativeMethods.GetCurrentThreadId();
            try
            {
                using (Process curProcess = Process.GetCurrentProcess())
                using (ProcessModule curModule = curProcess.MainModule)
                {
                    IntPtr hMod = curModule != null ? NativeMethods.GetModuleHandle(curModule.ModuleName) : IntPtr.Zero;
                    _hookId = NativeMethods.SetWindowsHookEx(NativeMethods.WH_MOUSE_LL, _hookProc, hMod, 0);
                }
            }
            catch
            {
                _hookId = IntPtr.Zero;
            }
            finally
            {
                _hookReady.Set();
            }

            if (_hookId == IntPtr.Zero) return;

            NativeMethods.MSG msg;
            while (!_disposed && NativeMethods.GetMessage(out msg, IntPtr.Zero, 0, 0) > 0)
            {
                NativeMethods.TranslateMessage(ref msg);
                NativeMethods.DispatchMessage(ref msg);
            }

            if (_hookId != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == NativeMethods.WM_LBUTTONDOWN || msg == NativeMethods.WM_RBUTTONDOWN ||
                    msg == NativeMethods.WM_MBUTTONDOWN || msg == NativeMethods.WM_XBUTTONDOWN)
                {
                    LastPress = new ButtonPress(lParam);
                }
                if (msg == NativeMethods.WM_LBUTTONDOWN)
                {
                    _hookLeftHeld = true;
                    Interlocked.Exchange(ref _pendingLeftClick, 1);
                }
                else if (msg == NativeMethods.WM_LBUTTONUP)
                {
                    _hookLeftHeld = false;
                }
                else if (msg == NativeMethods.WM_RBUTTONDOWN)
                {
                    Interlocked.Exchange(ref _pendingRightClick, 1);
                }
                else if (msg == NativeMethods.WM_MBUTTONDOWN)
                {
                    Interlocked.Exchange(ref _pendingMiddleClick, 1);
                }
                else if (msg == NativeMethods.WM_MOUSEWHEEL)
                {
                    NativeMethods.MSLLHOOKSTRUCT hs = (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));
                    short delta = (short)((hs.mouseData >> 16) & 0xFFFF);
                    Interlocked.Add(ref _pendingScrollDelta, delta > 0 ? 1 : -1);
                }
            }
            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        public MouseSnapshot Sample(float dt)
        {
            double now = _clock.Elapsed.TotalSeconds;
            NativeMethods.POINT pt;
            NativeMethods.GetCursorPos(out pt);

            float cx = pt.X;
            float cy = pt.Y;
            float vx = 0f;
            float vy = 0f;

            if (_hasLastPos && dt > 0.0001f)
            {
                float dx = cx - _lastX;
                float dy = cy - _lastY;
                vx = dx / dt;
                vy = dy / dt;

                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                if (dist > 1.0f)
                {
                    _lastMoveTime = now;
                }

                if (Math.Abs(dx) > 9f)
                {
                    int dir = dx > 0 ? 1 : -1;
                    if (_lastDirX != 0 && dir != _lastDirX)
                    {
                        _shakeEvents.Enqueue(now);
                    }
                    _lastDirX = dir;
                }
            }
            else
            {
                _hasLastPos = true;
                _lastMoveTime = now;
            }

            _lastX = cx;
            _lastY = cy;

            while (_shakeEvents.Count > 0 && now - _shakeEvents.Peek() > 0.65)
            {
                _shakeEvents.Dequeue();
            }

            bool shakeGentle = false;
            bool shakeHard = false;
            float speed = (float)Math.Sqrt(vx * vx + vy * vy);

            if (_shakeEvents.Count >= 7 && speed > 720f && now - _lastShakeHardTime > 2.0)
            {
                shakeHard = true;
                _lastShakeHardTime = now;
                _lastShakeGentleTime = now;
                _shakeEvents.Clear();
            }
            else if (_shakeEvents.Count >= 4 && speed > 300f && now - _lastShakeGentleTime > 0.9 && now - _lastShakeHardTime > 2.0)
            {
                shakeGentle = true;
                _lastShakeGentleTime = now;
            }

            // Combine WH_MOUSE_LL hook clicks + GetAsyncKeyState edge detection
            bool leftAsync = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0;
            bool rightAsync = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_RBUTTON) & 0x8000) != 0;
            bool middleAsync = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_MBUTTON) & 0x8000) != 0;

            bool hookL = Interlocked.Exchange(ref _pendingLeftClick, 0) != 0;
            bool hookR = Interlocked.Exchange(ref _pendingRightClick, 0) != 0;
            bool hookM = Interlocked.Exchange(ref _pendingMiddleClick, 0) != 0;

            bool edgeL = leftAsync && !_prevLeftAsync;
            bool edgeR = rightAsync && !_prevRightAsync;
            bool edgeM = middleAsync && !_prevMiddleAsync;

            _prevLeftAsync = leftAsync;
            _prevRightAsync = rightAsync;
            _prevMiddleAsync = middleAsync;

            bool leftClicked = false;
            if ((hookL || edgeL) && now - _lastLeftEventTime > 0.04)
            {
                leftClicked = true;
                _lastLeftEventTime = now;
                _leftDownX = cx;
                _leftDownY = cy;
                _dragging = false;
            }

            bool rightClicked = false;
            if ((hookR || edgeR) && now - _lastRightEventTime > 0.04)
            {
                rightClicked = true;
                _lastRightEventTime = now;
            }

            bool middleClicked = false;
            if ((hookM || edgeM) && now - _lastMiddleEventTime > 0.04)
            {
                middleClicked = true;
                _lastMiddleEventTime = now;
            }

            _leftHeld = leftAsync || _hookLeftHeld;

            int scrollDelta = Interlocked.Exchange(ref _pendingScrollDelta, 0);

            bool volDown = ((NativeMethods.GetAsyncKeyState(NativeMethods.VK_VOLUME_UP) & 0x8000) != 0)
                        || ((NativeMethods.GetAsyncKeyState(NativeMethods.VK_VOLUME_DOWN) & 0x8000) != 0);
            bool volumePressed = false;
            if (volDown && !_volKeyWasDown && now - _lastVolumeTrigger > 0.45)
            {
                volumePressed = true;
                _lastVolumeTrigger = now;
            }
            _volKeyWasDown = volDown;

            if (leftClicked || rightClicked || middleClicked || scrollDelta != 0 || volumePressed)
            {
                _lastMoveTime = now;
            }

            if (_leftHeld)
            {
                float dragDist = (float)Math.Sqrt((cx - _leftDownX) * (cx - _leftDownX) + (cy - _leftDownY) * (cy - _leftDownY));
                if (dragDist > 15f)
                {
                    _dragging = true;
                }
            }
            else
            {
                _dragging = false;
            }

            if (now - _lastBusyCheckTime > 0.14)
            {
                _lastBusyCheckTime = now;
                _cachedSystemBusy = IsSystemCursorBusy();
            }

            MouseSnapshot snap = new MouseSnapshot();
            snap.CursorX = cx;
            snap.CursorY = cy;
            snap.VelocityX = vx;
            snap.VelocityY = vy;
            snap.Speed = speed;
            snap.IdleSeconds = (float)Math.Max(0.0, now - _lastMoveTime);
            snap.LeftDown = _leftHeld;
            snap.IsDragging = _dragging;
            snap.LeftClicked = leftClicked;
            snap.RightClicked = rightClicked;
            snap.MiddleClicked = middleClicked;
            snap.ScrollDelta = scrollDelta;
            snap.ShakeGentle = shakeGentle;
            snap.ShakeHard = shakeHard;
            snap.SystemBusy = _cachedSystemBusy;
            snap.VolumePressed = volumePressed;
            return snap;
        }

        private bool IsSystemCursorBusy()
        {
            try
            {
                NativeMethods.CURSORINFO ci = new NativeMethods.CURSORINFO();
                ci.cbSize = Marshal.SizeOf(typeof(NativeMethods.CURSORINFO));
                if (NativeMethods.GetCursorInfo(ref ci) && (ci.flags & NativeMethods.CURSOR_SHOWING) != 0)
                {
                    return ci.hCursor == _waitCursor || ci.hCursor == _appStartCursor;
                }
            }
            catch
            {
            }
            return false;
        }

        public void Dispose()
        {
            _disposed = true;
            if (_hookThreadId != 0)
            {
                NativeMethods.PostThreadMessage(_hookThreadId, NativeMethods.WM_QUIT, IntPtr.Zero, IntPtr.Zero);
            }
            if (_hookThread != null && _hookThread.IsAlive)
            {
                _hookThread.Join(500);
            }
            _hookReady.Close();
        }
    }
}
