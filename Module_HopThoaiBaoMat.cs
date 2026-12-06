#nullable enable
using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace ServiceData
{
    /// <summary>
    /// Hộp thông báo tông xanh lá (thay MessageBox) cho các lần dịch vụ bị TỪ CHỐI khởi động:
    /// "Thông báo bảo mật - Truy cập bị từ chối!", "Không tìm thấy phần mềm chính".
    /// Chỉ trình bày: không đọc/ghi đĩa, không dùng tài nguyên ngoài exe. Kích thước tính theo 96 DPI rồi nhân DeviceDpi.
    /// </summary>
    internal static class Module_HopThoaiBaoMat
    {
        /// <param name="tieuCuaSo">Chữ trên dải xanh (vd "Thông báo bảo mật").</param>
        /// <param name="tieuDe">Dòng lớn nổi bật (vd "Truy cập bị từ chối!").</param>
        /// <param name="lyDo">Lý do cụ thể, hiện trong khung nhấn xanh.</param>
        /// <param name="huongDan">Cách khắc phục.</param>
        public static void Hien(string tieuCuaSo, string tieuDe, string lyDo, string huongDan)
        {
            using var f = new FormHopThoaiBaoMat(tieuCuaSo, tieuDe, lyDo, huongDan);
            f.ShowDialog();
        }
    }

    [DesignerCategory("Code")]
    internal sealed class FormHopThoaiBaoMat : Form
    {
        private static readonly Color Xanh = Color.FromArgb(22, 163, 74);
        private static readonly Color XanhDam = Color.FromArgb(21, 128, 61);
        private static readonly Color XanhSam = Color.FromArgb(20, 83, 45);
        private static readonly Color XanhNhat = Color.FromArgb(240, 253, 244);
        private static readonly Color VienXanh = Color.FromArgb(187, 247, 208);
        private static readonly Color Chu = Color.FromArgb(15, 23, 42);
        private static readonly Color ChuPhu = Color.FromArgb(71, 85, 105);

        private const int Rong = 560, CaoDau = 104, Le = 28;
        private readonly float _k;
        private readonly string _tieuCuaSo, _tieuDe, _lyDo, _huongDan;
        private readonly Font _fTieuDauTrang = new("Segoe UI Semibold", 16F);
        private readonly Font _fDongPhu = new("Segoe UI", 9.5F);
        private readonly Font _fTieuDe = new("Segoe UI Semibold", 14F);
        private readonly Font _fNoiDung = new("Segoe UI", 10.5F);
        private readonly Font _fLyDo = new("Segoe UI Semibold", 10.5F);
        private readonly Font _fNut = new("Segoe UI Semibold", 10.5F);
        private Rectangle _vungTieuDe, _vungLyDo, _vungHuongDan, _vungNut;
        private bool _reNut, _nhanNut, _boGocDwm;

        public FormHopThoaiBaoMat(string tieuCuaSo, string tieuDe, string lyDo, string huongDan)
        {
            _tieuCuaSo = tieuCuaSo; _tieuDe = tieuDe; _lyDo = lyDo; _huongDan = huongDan;
            _k = DeviceDpi / 96f;
            AutoScaleMode = AutoScaleMode.None;
            Text = tieuCuaSo;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;      // chưa có cửa sổ chính: phải thấy hộp trên thanh tác vụ
            TopMost = true;            // thông báo bảo mật không được lạc sau cửa sổ khác
            MaximizeBox = false; MinimizeBox = false;
            KeyPreview = true;
            BackColor = Color.White;
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            BoCuc();
        }

        // Đo chữ xuống dòng theo bề rộng rồi xếp 4 vùng: tiêu đề, lý do, hướng dẫn, nút
        private void BoCuc()
        {
            int le = Px(Le), ngang = Px(Rong) - 2 * le;
            Size Do(string s, Font f, int rongToiDa) => TextRenderer.MeasureText(s, f, new Size(rongToiDa, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.Left);
            int y = Px(CaoDau) + Px(24);
            int caoTieuDe = Do(_tieuDe, _fTieuDe, ngang).Height;
            _vungTieuDe = new Rectangle(le, y, ngang, caoTieuDe);
            y += caoTieuDe + Px(14);
            int trongKhung = ngang - Px(34);
            int caoLyDo = Do(_lyDo, _fLyDo, trongKhung).Height + Px(24);
            _vungLyDo = new Rectangle(le, y, ngang, caoLyDo);
            y += caoLyDo + Px(16);
            int caoHuongDan = Do(_huongDan, _fNoiDung, ngang).Height;
            _vungHuongDan = new Rectangle(le, y, ngang, caoHuongDan);
            y += caoHuongDan + Px(28);
            int rongNut = Px(150), caoNut = Px(42);
            _vungNut = new Rectangle(Px(Rong) - le - rongNut, y, rongNut, caoNut);
            ClientSize = new Size(Px(Rong), y + caoNut + Px(26));
        }

        private int Px(float v) => (int)Math.Round(v * _k);

        // ---------------- cửa sổ ----------------
        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try   // Windows 11: bo góc mịn bằng DWM, tắt viền hệ thống
            {
                int kieu = 2;   // DWMWCP_ROUND
                if (Environment.OSVersion.Version.Build >= 22000 && DwmSetWindowAttribute(Handle, 33, ref kieu, sizeof(int)) == 0)
                {
                    int khongVien = unchecked((int)0xFFFFFFFE);   // DWMWA_COLOR_NONE
                    DwmSetWindowAttribute(Handle, 34, ref khongVien, sizeof(int));
                    _boGocDwm = true;
                }
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_boGocDwm || !IsHandleCreated) return;   // Windows cũ: bo bằng Region (mép hơi răng cưa)
            int d = Px(12) * 2;
            using var duong = new GraphicsPath();
            duong.AddArc(0, 0, d, d, 180, 90);
            duong.AddArc(Width - d, 0, d, d, 270, 90);
            duong.AddArc(Width - d, Height - d, d, d, 0, 90);
            duong.AddArc(0, Height - d, d, d, 90, 90);
            duong.CloseFigure();
            Region?.Dispose();
            Region = new Region(duong);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData is Keys.Escape or Keys.Enter or Keys.Space) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // ---------------- chuột ----------------
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (_vungNut.Contains(e.Location)) { _nhanNut = true; Invalidate(_vungNut); return; }
            if (e.Y < Px(CaoDau)) { ReleaseCapture(); SendMessage(Handle, 0xA1, 0x2, 0); }   // kéo cửa sổ bằng dải đầu
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            bool dangNhan = _nhanNut;
            _nhanNut = false;
            if (dangNhan && _vungNut.Contains(e.Location)) Close(); else Invalidate(_vungNut);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool tren = _vungNut.Contains(e.Location);
            if (tren != _reNut) { _reNut = tren; Cursor = tren ? Cursors.Hand : Cursors.Default; Invalidate(_vungNut); }
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_reNut || _nhanNut) { _reNut = false; _nhanNut = false; Cursor = Cursors.Default; Invalidate(_vungNut); }
        }

        // ---------------- vẽ ----------------
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.White);
            VeDauTrang(g);
            const TextFormatFlags kieu = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.Left;
            TextRenderer.DrawText(g, _tieuDe, _fTieuDe, _vungTieuDe, Chu, kieu);
            // khung lý do: nền xanh nhạt, viền mảnh, thanh nhấn xanh bên trái
            var r = _vungLyDo;
            using (var duong = BoGoc(r, Px(10)))
            using (var to = new SolidBrush(XanhNhat))
            using (var but = new Pen(VienXanh, Math.Max(1f, _k)))
            {
                g.FillPath(to, duong);
                g.DrawPath(but, duong);
                var cu = g.Clip;
                g.SetClip(duong, CombineMode.Intersect);
                using var thanh = new SolidBrush(Xanh);
                g.FillRectangle(thanh, r.X, r.Y, Px(5), r.Height);
                g.Clip = cu;
            }
            var chuLyDo = new Rectangle(r.X + Px(22), r.Y + Px(12), r.Width - Px(34), r.Height - Px(24));
            TextRenderer.DrawText(g, _lyDo, _fLyDo, chuLyDo, XanhSam, kieu);
            TextRenderer.DrawText(g, _huongDan, _fNoiDung, _vungHuongDan, ChuPhu, kieu);
            VeNut(g);
        }

        private void VeDauTrang(Graphics g)
        {
            var dau = new Rectangle(0, 0, Width, Px(CaoDau));
            using (var nen = new LinearGradientBrush(dau, XanhDam, Xanh, 20f))
                g.FillRectangle(nen, dau);
            // vòng tròn trang trí mờ ở góc phải
            var cu = g.Clip;
            g.SetClip(dau);
            using (var mo = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
            {
                g.FillEllipse(mo, Width - Px(130), -Px(60), Px(190), Px(190));
                g.FillEllipse(mo, Width - Px(60), Px(40), Px(120), Px(120));
            }
            g.Clip = cu;
            // huy hiệu tròn + khiên + dấu X (bị từ chối)
            int d = Px(60), cx = Px(Le), cy = (dau.Height - d) / 2;
            using (var vong = new SolidBrush(Color.FromArgb(46, 255, 255, 255)))
                g.FillEllipse(vong, cx, cy, d, d);
            using (var vienVong = new Pen(Color.FromArgb(120, 255, 255, 255), Math.Max(1f, _k * 1.5f)))
                g.DrawEllipse(vienVong, cx, cy, d, d);
            VeKhien(g, new RectangleF(cx + d * 0.27f, cy + d * 0.2f, d * 0.46f, d * 0.58f));
            int x = cx + d + Px(18);
            TextRenderer.DrawText(g, _tieuCuaSo, _fTieuDauTrang, new Point(x, Px(24)), Color.White,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "PhanMemThiDua2026 · Dịch vụ sao lưu / khôi phục", _fDongPhu, new Point(x, Px(58)),
                Color.FromArgb(220, 252, 231), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        private void VeKhien(Graphics g, RectangleF r)
        {
            using var duong = new GraphicsPath();
            float giua = r.X + r.Width / 2;
            duong.AddLine(r.X, r.Y + r.Height * 0.12f, giua, r.Y);
            duong.AddLine(giua, r.Y, r.Right, r.Y + r.Height * 0.12f);
            duong.AddLine(r.Right, r.Y + r.Height * 0.12f, r.Right, r.Y + r.Height * 0.52f);
            duong.AddBezier(r.Right, r.Y + r.Height * 0.52f, r.Right, r.Y + r.Height * 0.8f, giua, r.Bottom, giua, r.Bottom);
            duong.AddBezier(giua, r.Bottom, giua, r.Bottom, r.X, r.Y + r.Height * 0.8f, r.X, r.Y + r.Height * 0.52f);
            duong.CloseFigure();
            using (var to = new SolidBrush(Color.White)) g.FillPath(to, duong);
            float t = r.Width * 0.2f, cxx = giua, cyy = r.Y + r.Height * 0.46f;
            using var x = new Pen(XanhDam, Math.Max(2f, _k * 2.4f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(x, cxx - t, cyy - t, cxx + t, cyy + t);
            g.DrawLine(x, cxx - t, cyy + t, cxx + t, cyy - t);
        }

        private void VeNut(Graphics g)
        {
            Color nen = _nhanNut ? XanhSam : _reNut ? XanhDam : Xanh;
            using (var duong = BoGoc(_vungNut, Px(9)))
            using (var to = new SolidBrush(nen))
                g.FillPath(to, duong);
            TextRenderer.DrawText(g, "Đã hiểu", _fNut, _vungNut, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }

        private static GraphicsPath BoGoc(Rectangle r, int ban)
        {
            int d = ban * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d - 1, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d - 1, r.Bottom - d - 1, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d - 1, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _fTieuDauTrang.Dispose(); _fDongPhu.Dispose(); _fTieuDe.Dispose();
                _fNoiDung.Dispose(); _fLyDo.Dispose(); _fNut.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
