using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace CatCursorWin
{
    /// <summary>
    /// Persistent Win32 32-bit premultiplied DIB section surface for zero-allocation UpdateLayeredWindow presentation.
    /// Eliminates per-frame GetHbitmap / DeleteObject allocations and enables silky-smooth 60-120fps rendering.
    /// </summary>
    internal sealed class LayeredSurface : IDisposable
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Bitmap Bitmap;

        internal IntPtr Pixels
        {
            get
            {
                if (_disposed) throw new ObjectDisposedException("LayeredSurface");
                return _bitsPtr;
            }
        }

        private IntPtr _memDc;
        private IntPtr _hBitmap;
        private IntPtr _oldBitmap;
        private IntPtr _bitsPtr;
        private bool _disposed;

        public LayeredSurface(int width, int height)
        {
            Width = width;
            Height = height;

            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            try
            {
                _memDc = NativeMethods.CreateCompatibleDC(screenDc);

                NativeMethods.BITMAPINFO bmi = new NativeMethods.BITMAPINFO();
                bmi.bmiHeader.biSize = 40;
                bmi.bmiHeader.biWidth = width;
                bmi.bmiHeader.biHeight = -height; // top-down DIB so GDI+ Bitmap wraps bits directly
                bmi.bmiHeader.biPlanes = 1;
                bmi.bmiHeader.biBitCount = 32;
                bmi.bmiHeader.biCompression = NativeMethods.BI_RGB;

                _hBitmap = NativeMethods.CreateDIBSection(screenDc, ref bmi, NativeMethods.DIB_RGB_COLORS, out _bitsPtr, IntPtr.Zero, 0);
                if (_hBitmap == IntPtr.Zero || _bitsPtr == IntPtr.Zero)
                {
                    throw new InvalidOperationException("CreateDIBSection failed.");
                }
                _oldBitmap = NativeMethods.SelectObject(_memDc, _hBitmap);
                Bitmap = new Bitmap(width, height, width * 4, PixelFormat.Format32bppPArgb, _bitsPtr);
            }
            finally
            {
                NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        public bool Present(IntPtr hwnd, int screenX, int screenY)
        {
            if (_disposed) return false;
            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            try
            {
                NativeMethods.SIZE size = new NativeMethods.SIZE(Width, Height);
                NativeMethods.POINT srcPt = new NativeMethods.POINT(0, 0);
                NativeMethods.POINT dstPt = new NativeMethods.POINT(screenX, screenY);
                NativeMethods.BLENDFUNCTION blend = new NativeMethods.BLENDFUNCTION();
                blend.BlendOp = NativeMethods.AC_SRC_OVER;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;

                return NativeMethods.UpdateLayeredWindow(
                    hwnd,
                    screenDc,
                    ref dstPt,
                    ref size,
                    _memDc,
                    ref srcPt,
                    0,
                    ref blend,
                    NativeMethods.ULW_ALPHA);
            }
            finally
            {
                NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (Bitmap != null) Bitmap.Dispose();
            if (_memDc != IntPtr.Zero)
            {
                if (_oldBitmap != IntPtr.Zero) NativeMethods.SelectObject(_memDc, _oldBitmap);
                if (_hBitmap != IntPtr.Zero) NativeMethods.DeleteObject(_hBitmap);
                NativeMethods.DeleteDC(_memDc);
                _memDc = IntPtr.Zero;
                _hBitmap = IntPtr.Zero;
                _oldBitmap = IntPtr.Zero;
            }
        }
    }
}
