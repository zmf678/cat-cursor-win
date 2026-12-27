using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace CatCursorWin
{
    /// <summary>
    /// Builds proper multi-size PNG-in-ICO Icon instances from MemoryStream so Windows 11
    /// system tray (NotifyIcon) always receives a valid, crisp, DPI-aware icon handle.
    /// </summary>
    internal static class IconBuilder
    {
        public static Icon CreateCatIcon(CatCoat coat)
        {
            int[] sizes = new int[] { 16, 32, 48 };
            byte[][] pngs = new byte[sizes.Length][];
            for (int i = 0; i < sizes.Length; i++)
            {
                pngs[i] = RenderCatIconPng(sizes[i], coat);
            }

            using (MemoryStream icoStream = new MemoryStream())
            using (BinaryWriter bw = new BinaryWriter(icoStream))
            {
                bw.Write((ushort)0);
                bw.Write((ushort)1);
                bw.Write((ushort)sizes.Length);

                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    int sz = sizes[i];
                    byte[] data = pngs[i];
                    bw.Write((byte)(sz >= 256 ? 0 : sz));
                    bw.Write((byte)(sz >= 256 ? 0 : sz));
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write((ushort)1);
                    bw.Write((ushort)32);
                    bw.Write((uint)data.Length);
                    bw.Write((uint)offset);
                    offset += data.Length;
                }
                for (int i = 0; i < sizes.Length; i++)
                {
                    bw.Write(pngs[i]);
                }
                bw.Flush();
                icoStream.Position = 0;
                return new Icon(icoStream);
            }
        }

        private static byte[] RenderCatIconPng(int size, CatCoat coat)
        {
            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                float s = size / 32f;
                g.ScaleTransform(s, s);

                if (coat >= CatCoat.PawBlack)
                {
                    using (var model = new Paw.Cat(2))
                    using (var icon = new MemoryStream())
                    {
                        var pose = Paw.Moves.Sit(1.25, false);
                        pose.open = 1;
                        if(coat==CatCoat.Songbao3D){pose=Paw.Posture.Stand();pose.yaw=-.68;}
                        g.TranslateTransform(coat==CatCoat.Songbao3D?21:16, coat==CatCoat.Songbao3D ? 38 : coat == CatCoat.Nuonuo3D ? 42 : coat == CatCoat.Phoebe3D ? 41 : coat == CatCoat.Doro3D ? 46 : 48);
                        float factor = coat==CatCoat.Songbao3D ? .46f : coat == CatCoat.Nuonuo3D ? .45f : coat == CatCoat.Phoebe3D ? .46f : coat == CatCoat.Doro3D ? .5f : .57f;
                        g.ScaleTransform(factor, factor);
                        model.Draw(g, (int)coat - (int)CatCoat.PawBlack, pose, 1.6);
                        bmp.Save(icon, ImageFormat.Png);
                        return icon.ToArray();
                    }
                }

                if (coat == CatCoat.Frog)
                {
                    FrogRenderer.DrawIcon(g);
                    using (MemoryStream icon = new MemoryStream())
                    {
                        bmp.Save(icon, ImageFormat.Png);
                        return icon.ToArray();
                    }
                }
                if (coat == CatCoat.Doro)
                {
                    g.TranslateTransform(15, 16);
                    g.ScaleTransform(0.54f, 0.54f);
                    CatRenderer.DrawDoroHead(g, null, 0, 0, 0);
                    using (MemoryStream icon = new MemoryStream())
                    {
                        bmp.Save(icon, ImageFormat.Png);
                        return icon.ToArray();
                    }
                }

                Color body = coat == CatCoat.Orange
                    ? Color.FromArgb(255, 242, 152, 54)
                    : Color.FromArgb(255, 16, 16, 19);

                using (Pen wp = new Pen(Color.White, 2.6f))
                using (SolidBrush bb = new SolidBrush(body))
                {
                    wp.LineJoin = LineJoin.Round;
                    PointF[] e1 = new PointF[] { new PointF(4.2f, 15.5f), new PointF(5.2f, 3.2f), new PointF(14.2f, 10.2f) };
                    PointF[] e2 = new PointF[] { new PointF(17.8f, 10.2f), new PointF(26.8f, 3.2f), new PointF(27.8f, 15.5f) };
                    RectangleF head = new RectangleF(4.2f, 8.6f, 23.6f, 19.6f);

                    g.FillPolygon(Brushes.White, e1);
                    g.DrawPolygon(wp, e1);
                    g.FillPolygon(Brushes.White, e2);
                    g.DrawPolygon(wp, e2);
                    g.FillEllipse(Brushes.White, head);
                    g.DrawEllipse(wp, head);

                    g.FillPolygon(bb, e1);
                    g.FillPolygon(bb, e2);
                    g.FillEllipse(bb, head);

                    if (coat == CatCoat.Black)
                    {
                        using (Pen ring = new Pen(Color.FromArgb(255, 246, 214, 118), 1.85f))
                        using (SolidBrush glint = new SolidBrush(Color.FromArgb(235, 255, 252, 232)))
                        {
                            g.DrawEllipse(ring, 9.0f, 15.2f, 5.0f, 5.0f);
                            g.DrawEllipse(ring, 18.0f, 15.2f, 5.0f, 5.0f);
                            g.FillEllipse(glint, 10.6f, 16.5f, 1.4f, 1.4f);
                            g.FillEllipse(glint, 19.6f, 16.5f, 1.4f, 1.4f);
                        }
                    }
                    else
                    {
                        using (Pen stripe = new Pen(Color.FromArgb(255, 204, 96, 24), 1.6f))
                        using (SolidBrush eye = new SolidBrush(Color.FromArgb(255, 34, 28, 24)))
                        {
                            stripe.StartCap = LineCap.Round;
                            stripe.EndCap = LineCap.Round;
                            g.DrawLine(stripe, 16f, 9.5f, 16f, 13.0f);
                            g.DrawLine(stripe, 12.6f, 10.2f, 13.4f, 13.0f);
                            g.DrawLine(stripe, 19.4f, 10.2f, 18.6f, 13.0f);
                            g.FillEllipse(eye, 9.6f, 15.6f, 4.2f, 4.2f);
                            g.FillEllipse(eye, 18.2f, 15.6f, 4.2f, 4.2f);
                            g.FillEllipse(Brushes.White, 10.5f, 16.3f, 1.5f, 1.5f);
                            g.FillEllipse(Brushes.White, 19.1f, 16.3f, 1.5f, 1.5f);
                        }
                    }
                }

                using (MemoryStream ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    return ms.ToArray();
                }
            }
        }
    }
}
