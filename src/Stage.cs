using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CatCursorWin
{
    internal sealed partial class SettingsPopupForm
    {
        private Bitmap _room;
        private bool _overStage;
        private PointF _dot;
        private const float GroundX = 160, GroundY = 257;

        private float Zoom
        {
            get
            {
                float factor = _state.IsSongbao ? 1.93f : _state.IsBiped ? 1.85f : _state.Is3D ? 1.62f : _state.Coat == CatCoat.Frog ? 1.48f : 1.85f;
                float zoom = factor * (1 + (_state.Scale - 1) * .5f);
                if (_state.Coat==CatCoat.Doro && _state.DoroWords!=null) return Math.Min(zoom,1.90f);
                return _state.Is3D ? Math.Min(zoom, _paw.StageLimit) : zoom;
            }
        }

        internal MouseSnapshot StageInput(MouseSnapshot mouse)
        {
            float x = (mouse.CursorX - Left) / _scale, y = (mouse.CursorY - Top) / _scale;
            _overStage = x >= 20 && x < 300 && y >= 58 && y < 301;
            _dot = new PointF(x, y);
            if (!_overStage)
            {
                mouse.LeftClicked = mouse.RightClicked = mouse.MiddleClicked = mouse.IsDragging = mouse.LeftDown = false;
                mouse.ScrollDelta = 0;
                x = GroundX - (_state.IsNuonuo ? 1 : _state.IsPhoebe ? 3 : 31);
                y = GroundY + 19;
            }
            mouse.ShakeHard = mouse.ShakeGentle = mouse.SystemBusy = false;
            float dx = (x - GroundX) / Zoom, dy = (y - GroundY) / Zoom;
            if (_state.Is3D)
            {
                mouse.CursorX = PawCompanion.StageArea.Width * .5f + dx;
                mouse.CursorY = PawCompanion.StageArea.Height * .7f + dy;
                mouse.ChasingDot = _overStage;
            }
            else
            {
                // Gaze follows the pointer while the character stays on the rug.
                mouse.CursorX = _state.X + dx;
                mouse.CursorY = _state.Y + dy;
            }
            return mouse;
        }

        internal void RefreshStage()
        {
            Invalidate(new Rectangle(Px(19), Px(54), Px(282), Px(286)));
        }

        private void DrawStage(Graphics g)
        {
            if (_room == null || _room.Width != Px(280))
            {
                if (_room != null) _room.Dispose();
                _room = new Bitmap(Px(280), Px(284));
                using (Graphics art = Graphics.FromImage(_room))
                {
                    art.SmoothingMode = SmoothingMode.AntiAlias;
                    art.ScaleTransform(_room.Width / 280f, _room.Height / 284f);
                    DrawRoom(art);
                }
            }
            g.DrawImage(_room, 20, 55, 280, 284);
            GraphicsState save = g.Save();
            using (var path = Rounded(20, 55, 280, 246, 16)) g.SetClip(path, CombineMode.Intersect);
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (_state.Is3D)
            {
                _paw.RenderStage(g, _state, GroundX, GroundY, Zoom);
                if (_overStage)
                {
                    using (var glow = new SolidBrush(Color.FromArgb(52, 255, 75, 78)))
                        g.FillEllipse(glow, _dot.X - 8, _dot.Y - 8, 16, 16);
                    using (var red = new SolidBrush(Color.FromArgb(249, 76, 78)))
                        g.FillEllipse(red, _dot.X - 3, _dot.Y - 3, 6, 6);
                }
            }
            else
            {
                g.TranslateTransform(GroundX, GroundY);
                g.ScaleTransform(Zoom / _state.Scale, Zoom / _state.Scale);
                _renderer.RenderAt(g, 0, 0, _state);
            }
            g.Restore(save);
            if (!(_state.IsSongbao && _paw.RenderPose.sticker>0) && (!_state.IsBiped || _paw.RenderPose.words == null) &&
                (_state.Coat != CatCoat.Doro || _state.DoroWords == null))
            {
                Caption(g, PawCompanion.Names[(int)_state.Coat], Ink, 18, 36, 66, 100, 28, true, true);
                Box(g, Color.FromArgb(215, Color.White), 215, 67, 70, 24, 12);
                Caption(g, _state.IsSongbao ? "松宝 3D" : _state.IsNuonuo ? "糯糯 3D" : _state.IsPhoebe ? "原声互动" : _state.IsDoro3D ? "粉色玫瑰" : _state.Is3D ? "3D 猫咪" : "经典伙伴", Accent, 11.5f, 215, 67, 70, 24, true);
            }
            string tip = _state.Is3D ? "在猫头或背上轻轻来回抚摸" : "在这里试试点击、拖动和滚轮";
            if (_state.IsSongbao) tip = _showPoses ? "轻点「超棒贴纸」，收下松宝的鼓励" : "中键收贴纸，拖动推松果";
            if (_state.IsDoro3D) tip = _showPoses ? "点击台词试听，试试推橘子" : "左键拖动推橘子，点「动作和语音」试听";
            if (_state.Coat == CatCoat.Doro) tip = "左键扑星星，右键送心，中键欢呼";
            if (_state.Is3D && !_state.HasVoice && _paw.ActionName == "pet") tip = "呼噜噜…";
            if (_state.IsPhoebe)
                tip = _showPoses ? "点下方台词，看菲比边说边动" : "按住左键推雪球，点「动作和语音」试听";
            if (_state.IsNuonuo)
                tip = _showTakes ? (_state.SoundEnabled ? "点选语气试听，点「糯糯」轮换播放" : "已静音，打开「角色语音」即可试听") :
                    _showPoses ? "试试「委屈回头」和「左右摇摆」" : "点「10 段原声」试听，拖动抱遥控器";
            Caption(g, tip, Color.FromArgb(111,75,85), 12.5f, 24, 301, 272, 36);
        }

        private static void Oval(Graphics g, Color color, float x, float y, float w, float h)
        {
            using (Brush brush = new SolidBrush(color)) g.FillEllipse(brush, x, y, w, h);
        }

        // A sunlit alcove. The background is cached once per DPI, separately from the live model.
        private static void DrawRoom(Graphics g)
        {
            using (var path = Rounded(.5f, .5f, 279, 283, 18))
            using (var light = new LinearGradientBrush(new Point(0, 0), new Point(172, 248),
                Color.FromArgb(255, 228, 228), Color.FromArgb(255, 244, 223)))
            {
                g.SetClip(path);
                g.FillPath(light, path);
            }
            using (var frame = new GraphicsPath())
            {
                frame.AddArc(59, 29, 162, 162, 180, 180);
                frame.AddLine(221, 110, 221, 157);
                frame.AddLine(221, 157, 59, 157);
                frame.CloseFigure();
                using (var sky = new LinearGradientBrush(new Point(0, 29), new Point(0, 157),
                    Color.FromArgb(165, 206, 229), Color.FromArgb(245, 225, 227))) g.FillPath(sky, frame);
                GraphicsState mask = g.Save();
                g.SetClip(frame, CombineMode.Intersect);
                Oval(g, Color.FromArgb(96,255,250,205), 145, 55, 52, 52);
                Oval(g, Color.FromArgb(255,246,196), 153, 63, 36, 36);
                Color cloud = Color.FromArgb(255, 251, 243);
                Oval(g, cloud, 41, 91, 53, 28);
                Oval(g, cloud, 71, 82, 35, 38);
                Oval(g, cloud, 63, 98, 66, 22);
                Oval(g, cloud, 158, 112, 57, 16);
                Oval(g, cloud, 180, 103, 28, 23);
                Oval(g, cloud, 200, 94, 40, 33);
                Oval(g, Color.FromArgb(192, 197, 184), 25, 135, 155, 66);
                Oval(g, Color.FromArgb(165, 187, 175), 129, 132, 136, 58);
                using (var p = new Pen(Color.FromArgb(255, 252, 243), 5))
                {
                    g.DrawLine(p, 140, 29, 140, 160);
                    g.DrawLine(p, 58, 105, 222, 105);
                }
                g.Restore(mask);
                using (Pen p = new Pen(Color.FromArgb(255, 252, 245), 9)) g.DrawPath(p, frame);
                Box(g, Color.FromArgb(230,181,161), 46, 157, 188, 9, 4);
                Box(g, Color.FromArgb(255,253,245), 44, 153, 192, 9, 4);
            }
            using (var floor = new SolidBrush(Color.FromArgb(243, 207, 181))) g.FillRectangle(floor,0,181,280,66);
            using (var ray = new SolidBrush(Color.FromArgb(104,255,250,215)))
                g.FillPolygon(ray, new[] { new Point(60,166),new Point(218,166),new Point(297,247),new Point(121,247) });
            using (Pen p = new Pen(Color.FromArgb(100,226,172,151)))
            {
                g.DrawLine(p, 0,198,280,198);
                g.DrawLine(p, 0,223,280,223);
                g.DrawLine(p, 22,181,-5,223);
                g.DrawLine(p, 232,181,278,246);
            }
            // A little potted plant and books flank the stage.
            using (Pen p = Stroke(Color.FromArgb(99,143,111), 2))
            {
                g.DrawBezier(p, 31,167, 33,147, 39,144, 29,130);
                g.DrawLine(p, 31,166,19,149);
                g.DrawLine(p, 31,166,46,144);
            }
            Oval(g, Color.FromArgb(110,159,125), 18,118,15,24);
            Oval(g, Color.FromArgb(134,175,126), 8,139,16,16);
            Oval(g, Color.FromArgb(92,150,125), 37,133,18,20);
            Box(g, Color.FromArgb(205,119,92), 18,164,27,26,7);
            Box(g, Color.FromArgb(238,147,106), 15,161,33,8,3);
            Box(g, Color.FromArgb(154,126,160), 239,182,45,9,3);
            Box(g, Color.FromArgb(255,244,226), 242,184,44,4,1);
            Box(g, Color.FromArgb(222,140,126), 234,172,40,10,3);
            Box(g, Color.FromArgb(255,246,231), 237,174,37,5,1);
            Oval(g, Color.FromArgb(56,175,110,96), 33,192,216,46);
            Oval(g, Color.FromArgb(217,125,134), 34,187,212,46);
            Oval(g, Color.FromArgb(245,160,160), 34,183,212,46);
            using (var p = new Pen(Color.FromArgb(255,222,190), 2) { DashPattern = new float[] { 3, 2 } })
                g.DrawEllipse(p, 41,187,198,38);
            using (var strip = new SolidBrush(Color.FromArgb(255,242,237))) g.FillRectangle(strip,0,246,280,39);
        }
    }
}
