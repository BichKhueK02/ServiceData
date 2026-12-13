#nullable enable
using Krypton.Toolkit;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
namespace ServiceData
{
    /// <summary>
    /// Giao diện kiểu trang web cho Form1_KhoiPhuc (ServiceRestore).
    ///
    /// CÁCH DÙNG: trong constructor của Form1_KhoiPhuc, ngay sau InitializeComponent():
    ///     Module_GiaoDienForm1KhoiPhucWeb.ApDung(this);
    ///
    /// Nguyên tắc:
    ///  - KHÔNG sửa Designer.cs / .resx. Module tìm control theo Name rồi dựng lại bố cục lúc chạy.
    ///  - KHÔNG đổi tên control / hàm / sự kiện; logic gốc trong Form1.cs giữ nguyên
    ///    (TaiCayThuMuc, treeView1_AfterSelect, HienTienTrinh, 2 nút khôi phục, tooltip...).
    ///  - Thiếu control nào đó -> bỏ qua, giữ nguyên giao diện gốc (không làm sập form).
    /// </summary>
    internal static class Module_GiaoDienForm1KhoiPhucWeb
    {
        // =====================================================
        // BẢNG MÀU (chỉnh ở đây là đổi toàn bộ giao diện)
        // =====================================================
        private static readonly Color MauNenTrang = Color.FromArgb(246, 245, 251);
        private static readonly Color MauThe = Color.White;
        private static readonly Color MauTheDau = Color.FromArgb(244, 241, 255);
        private static readonly Color MauVienThe = Color.FromArgb(226, 221, 244);
        private static readonly Color MauVach = Color.FromArgb(236, 232, 248);
        private static readonly Color MauTim = Color.FromArgb(109, 76, 217);
        private static readonly Color MauTimHover = Color.FromArgb(92, 62, 196);
        private static readonly Color MauTimNhan = Color.FromArgb(74, 48, 160);
        private static readonly Color MauTimDam = Color.FromArgb(76, 50, 160);
        private static readonly Color MauTimNhat = Color.FromArgb(237, 232, 253);
        private static readonly Color MauHang = Color.FromArgb(248, 246, 255);
        private static readonly Color MauChu = Color.FromArgb(45, 42, 66);
        private static readonly Color MauChuMo = Color.FromArgb(125, 120, 150);
        // Nút phụ "Khôi phục mặc định" (ghi đè bằng dữ liệu trắng) dùng tông hổ phách để phân biệt với nút chính
        private static readonly Color MauHoPhach = Color.FromArgb(150, 90, 0);
        private static readonly Color MauHoPhachVien = Color.FromArgb(232, 178, 70);
        private static readonly Color MauHoPhachVienHover = Color.FromArgb(205, 140, 20);
        private static readonly Color MauHoPhachNenHover = Color.FromArgb(255, 246, 226);
        private static readonly Color MauHoPhachNenNhan = Color.FromArgb(252, 236, 200);
        // =====================================================
        // FONT (tạo 1 lần, dùng suốt vòng đời tiến trình)
        // =====================================================
        private static readonly Font FontTieuDeChinh = new("Segoe UI Semibold", 17F, FontStyle.Regular, GraphicsUnit.Point);
        private static readonly Font FontTieuDeThe = new("Segoe UI Semibold", 11.5F, FontStyle.Regular, GraphicsUnit.Point);
        private static readonly Font FontSoThuTu = new("Segoe UI Semibold", 9F, FontStyle.Regular, GraphicsUnit.Point);
        private static readonly Font FontThuong = new("Segoe UI", 10.5F, FontStyle.Regular, GraphicsUnit.Point);
        private static readonly Font FontDam = new("Segoe UI Semibold", 10.5F, FontStyle.Regular, GraphicsUnit.Point);
        private static readonly Font FontNho = new("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        private static readonly Font FontNut = new("Segoe UI Semibold", 10.5F, FontStyle.Regular, GraphicsUnit.Point);
        private static readonly Font FontTrangThai = new("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        private const string TenTheDau = "webTheTieuDe";
        private const string TenTheDanhSach = "webTheDanhSach";
        private const string TenTheKhoiPhuc = "webTheKhoiPhuc";
        // Cờ VẼ chữ 1 dòng (có cắt "…" khi hết chỗ)
        private const TextFormatFlags CoChuDon =
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        // Cờ vẽ chữ KHÔNG cắt
        private const TextFormatFlags CoDo =
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
        // Cờ ĐO chữ: tuyệt đối không có EndEllipsis / VerticalCenter (làm số đo bị rút ngắn hoặc phình)
        private const TextFormatFlags CoDoLuong =
            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
        private static int DoRong(Graphics g, string chu, Font font)
            => TextRenderer.MeasureText(g, chu, font, new Size(int.MaxValue / 4, int.MaxValue / 4), CoDoLuong).Width + 2;
        // "3. Backup_20260530_081530.pmtd"  (hoặc có thêm " (1.2 MB)")  ->  STT | tên | [dung lượng]
        private static readonly Regex ReNode = new(@"^(\d+)\.\s+(.+?)(?:\s+\(([^()]+)\))?\s*$", RegexOptions.Compiled);
        // "1. Chọn bản sao lưu..."  ->  số | chữ
        private static readonly Regex ReTieuDe = new(@"^\s*(\d+)\.\s*(.+)$", RegexOptions.Compiled);
        // Backup_yyyyMMdd_HHmmss.pmtd
        private static readonly Regex ReThoiGian = new(@"(\d{8})_(\d{6})", RegexOptions.Compiled);
        // =====================================================
        // ĐIỂM VÀO
        // =====================================================
        public static void ApDung(Form f)
        {
            if (f == null || f.IsDisposed) return;
            if (f.Controls.Find(TenTheDau, true).Length > 0) return; // đã áp dụng rồi
            var tblChinh = Tim<TableLayoutPanel>(f, "tableLayoutPanel1");
            var tblTieuDe = Tim<TableLayoutPanel>(f, "tableLayoutPanel4");
            var anh = Tim<PictureBox>(f, "pictureBox2_HinhDaiDien");
            var lblTieuDe = Tim<Label>(f, "label1");
            var gbDanhSach = Tim<GroupBox>(f, "groupBox2");   // "1. Chọn bản sao lưu..."
            var gbKhoiPhuc = Tim<GroupBox>(f, "groupBox1");   // "2. Bản khôi phục bạn đã chọn"
            var cay = Tim<TreeView>(f, "treeView1");
            var tblNut = Tim<TableLayoutPanel>(f, "tableLayoutPanel2");
            var lblTen = Tim<Label>(f, "label1_TenThuMuc");
            var lblDungLuong = Tim<Label>(f, "label1_DuongLuongThuMuc");
            var nutMacDinh = Tim<KryptonButton>(f, "krypTon_KhoiPhucMacDinhBanXuatXuong");
            var nutKhoiPhuc = Tim<KryptonButton>(f, "krypTon_KhoiPhucTuBanSaoLuu");
            var thanhTT = Tim<StatusStrip>(f, "statusStrip1");
            if (tblChinh is null || tblTieuDe is null || anh is null || lblTieuDe is null ||
                gbDanhSach is null || gbKhoiPhuc is null || cay is null || tblNut is null ||
                lblTen is null || lblDungLuong is null || nutMacDinh is null || nutKhoiPhuc is null ||
                thanhTT is null)
            {
                Debug.WriteLine("[GiaoDienKhoiPhucWeb] Thiếu control -> giữ giao diện gốc.");
                return;
            }
            f.SuspendLayout();
            tblChinh.SuspendLayout();
            try
            {
                string chuDanhSach = gbDanhSach.Text;
                string chuKhoiPhuc = gbKhoiPhuc.Text;
                // ---------- Nền trang ----------
                f.BackColor = MauNenTrang;
                BatDoubleBuffer(f);
                BatDoubleBuffer(tblChinh);
                BatDoubleBuffer(tblTieuDe);
                BatDoubleBuffer(tblNut);
                tblChinh.BackColor = MauNenTrang;
                tblChinh.Padding = Padding.Empty;
                tblChinh.RowStyles.Clear();
                tblChinh.RowStyles.Add(new RowStyle(SizeType.Absolute, 92F));   // tiêu đề
                tblChinh.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));   // danh sách (co giãn)
                tblChinh.RowStyles.Add(new RowStyle(SizeType.Absolute, 136F));  // thông tin + nút khôi phục
                // Gỡ khỏi bố cục cũ trước khi đặt thẻ mới vào cùng ô
                tblChinh.Controls.Remove(tblTieuDe);
                tblChinh.Controls.Remove(gbDanhSach);
                tblChinh.Controls.Remove(gbKhoiPhuc);
                gbDanhSach.Controls.Remove(cay);
                gbKhoiPhuc.Controls.Remove(tblNut);
                // ---------- Thẻ 1: tiêu đề ----------
                DinhDangTieuDe(tblTieuDe, anh, lblTieuDe);
                var theDau = new TheWeb
                {
                    Name = TenTheDau,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(20, 12, 20, 6),
                    Padding = new Padding(18, 6, 18, 10),
                    MauNen = MauTheDau,
                    BanKinh = 16
                };
                theDau.Controls.Add(tblTieuDe);
                tblChinh.Controls.Add(theDau, 0, 0);
                // ---------- Thẻ 2: danh sách bản sao lưu ----------
                CauHinhCay(cay);
                var theDS = new TheWeb
                {
                    Name = TenTheDanhSach,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(20, 6, 20, 6),
                    Padding = new Padding(14, 46, 14, 12),
                    MauNen = MauThe,
                    TieuDe = chuDanhSach
                };
                theDS.Controls.Add(cay);
                tblChinh.Controls.Add(theDS, 0, 1);
                // ---------- Thẻ 3: bản đã chọn + 2 nút khôi phục ----------
                DinhDangKhuVucThaoTac(tblNut, lblTen, lblDungLuong, nutMacDinh, nutKhoiPhuc);
                var theKP = new TheWeb
                {
                    Name = TenTheKhoiPhuc,
                    Dock = DockStyle.Fill,
                    Margin = new Padding(20, 6, 20, 10),
                    Padding = new Padding(16, 46, 16, 10),
                    MauNen = MauThe,
                    TieuDe = chuKhoiPhuc
                };
                theKP.Controls.Add(tblNut);
                tblChinh.Controls.Add(theKP, 0, 2);
                // ---------- Thanh trạng thái ----------
                DinhDangThanhTrangThai(thanhTT);
                // GroupBox cũ đã rỗng, không còn dùng
                gbDanhSach.Dispose();
                gbKhoiPhuc.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[GiaoDienKhoiPhucWeb] Lỗi áp dụng giao diện: " + ex);
            }
            finally
            {
                tblChinh.ResumeLayout(true);
                f.ResumeLayout(true);
            }
        }
        private static T? Tim<T>(Control goc, string ten) where T : Control
            => goc.Controls.Find(ten, true).OfType<T>().FirstOrDefault();
        private static void BatDoubleBuffer(Control c)
        {
            try
            {
                typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                               ?.SetValue(c, true);
            }
            catch { /* không quan trọng */ }
        }
        // =====================================================
        // TIÊU ĐỀ
        // =====================================================
        private static void DinhDangTieuDe(TableLayoutPanel tbl, PictureBox anh, Label lbl)
        {
            tbl.Dock = DockStyle.Fill;
            tbl.Margin = Padding.Empty;
            tbl.BackColor = MauTheDau;
            tbl.ColumnStyles.Clear();
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            anh.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right;
            anh.Dock = DockStyle.Fill;
            anh.Margin = new Padding(0, 0, 14, 0);
            anh.SizeMode = PictureBoxSizeMode.Zoom; // gốc là StretchImage nên bị méo hình
            anh.BackColor = MauTheDau;
            lbl.AutoSize = false;
            lbl.Dock = DockStyle.Fill;
            lbl.Margin = Padding.Empty;
            lbl.TextAlign = ContentAlignment.MiddleLeft;
            lbl.AutoEllipsis = true;
            lbl.Font = FontTieuDeChinh;
            lbl.ForeColor = MauTimDam;
            lbl.BackColor = MauTheDau;
        }
        // =====================================================
        // KHU VỰC THÔNG TIN + NÚT KHÔI PHỤC
        //   [ thông tin bản đã chọn (hoặc gợi ý) ][ Khôi phục mặc định ][ Khôi phục từ bản lưu ]
        // =====================================================
        private static void DinhDangKhuVucThaoTac(TableLayoutPanel tbl, Label lblTen, Label lblDungLuong,
            KryptonButton nutMacDinh, KryptonButton nutKhoiPhuc)
        {
            tbl.SuspendLayout();
            tbl.Controls.Clear(); // chỉ gỡ khỏi bảng (không Dispose) để dựng lại bố cục 1 hàng
            tbl.Dock = DockStyle.Fill;
            tbl.Margin = Padding.Empty;
            tbl.Padding = Padding.Empty;
            tbl.BackColor = MauThe;
            tbl.ColumnStyles.Clear();
            tbl.RowStyles.Clear();
            tbl.ColumnCount = 3;
            tbl.RowCount = 1;
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 236F));
            tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 236F));
            tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            // --- Ô thông tin: 2 dòng (tên tệp / dung lượng + định dạng), tự xuống dòng khi dài ---
            var inner = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = MauThe
            };
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            inner.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));
            inner.RowStyles.Add(new RowStyle(SizeType.Percent, 60F));
            lblTen.AutoSize = false;
            lblTen.Dock = DockStyle.Fill;
            lblTen.Margin = Padding.Empty;
            lblTen.UseMnemonic = false;
            lblTen.TextAlign = ContentAlignment.BottomLeft;
            lblTen.AutoEllipsis = true;
            lblTen.Font = FontDam;
            lblTen.ForeColor = MauTimDam;
            lblTen.BackColor = MauThe;
            lblDungLuong.AutoSize = false;
            lblDungLuong.Dock = DockStyle.Fill;
            lblDungLuong.Margin = new Padding(0, 4, 0, 0);
            lblDungLuong.UseMnemonic = false;
            lblDungLuong.TextAlign = ContentAlignment.TopLeft;
            lblDungLuong.AutoEllipsis = false; // dài thì xuống dòng, không cắt chữ
            lblDungLuong.Font = FontNho;
            lblDungLuong.ForeColor = MauChuMo;
            lblDungLuong.BackColor = MauThe;
            inner.Controls.Add(lblTen, 0, 0);
            inner.Controls.Add(lblDungLuong, 0, 1);
            // Gợi ý hiện khi form gốc đang ẩn 2 nhãn (chưa chọn bản nào)
            var goiY = new Label
            {
                AutoSize = false,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = FontThuong,
                ForeColor = MauChuMo,
                BackColor = MauThe,
                Text = "Chọn một bản sao lưu ở danh sách phía trên để khôi phục."
            };
            lblTen.VisibleChanged += (s, e) => goiY.Visible = !lblTen.Visible;
            var oThongTin = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = MauThe };
            oThongTin.Controls.Add(inner);
            oThongTin.Controls.Add(goiY);
            goiY.BringToFront();
            tbl.Controls.Add(oThongTin, 0, 0);
            // --- 2 nút ---
            nutMacDinh.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            nutMacDinh.Dock = DockStyle.Fill;
            nutMacDinh.Margin = new Padding(12, 2, 0, 2);
            nutKhoiPhuc.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            nutKhoiPhuc.Dock = DockStyle.Fill;
            nutKhoiPhuc.Margin = new Padding(12, 2, 0, 2);
            tbl.Controls.Add(nutMacDinh, 1, 0);
            tbl.Controls.Add(nutKhoiPhuc, 2, 0);
            // Nút phụ (ghi đè dữ liệu trắng): trắng, viền + chữ hổ phách
            DinhDangNut(nutMacDinh,
                nen: Color.White, nenHover: MauHoPhachNenHover, nenNhan: MauHoPhachNenNhan,
                vien: MauHoPhachVien, vienHover: MauHoPhachVienHover, chu: MauHoPhach,
                nenTat: Color.FromArgb(250, 248, 243), vienTat: Color.FromArgb(238, 226, 200), chuTat: Color.FromArgb(190, 165, 120));
            // Nút chính (khôi phục từ bản lưu): tím đặc, chữ trắng.
            // Trạng thái Disabled (đang khôi phục) phải đọc được -> nền tím nhạt, chữ tím đậm.
            DinhDangNut(nutKhoiPhuc,
                nen: MauTim, nenHover: MauTimHover, nenNhan: MauTimNhan,
                vien: MauTim, vienHover: MauTimHover, chu: Color.White,
                nenTat: Color.FromArgb(226, 219, 250), vienTat: Color.FromArgb(198, 186, 240), chuTat: MauTimDam);
            tbl.ResumeLayout(true);
        }
        private static void DinhDangNut(KryptonButton b,
            Color nen, Color nenHover, Color nenNhan, Color vien, Color vienHover, Color chu,
            Color nenTat, Color vienTat, Color chuTat)
        {
            b.Cursor = Cursors.Hand;
            b.StateCommon.Back.ColorStyle = PaletteColorStyle.Solid;
            b.StateCommon.Border.Rounding = 12F;
            b.StateCommon.Border.Width = 1;
            b.StateCommon.Content.ShortText.Font = FontNut;
            Ap(b.StateNormal, nen, vien, chu);
            Ap(b.StateTracking, nenHover, vienHover, chu);
            Ap(b.StatePressed, nenNhan, vienHover, chu);
            Ap(b.StateDisabled, nenTat, vienTat, chuTat);
            Ap(b.OverrideFocus, nen, vien, chu); // nút đang giữ focus vẫn giữ màu thường
            // Sau khi bấm thì nhả focus khỏi nút để hiệu ứng rê chuột (hover) hoạt động lại bình thường.
            // Đăng ký SAU handler gốc nên không ảnh hưởng logic Click của form.
            b.Click += (s, e) =>
            {
                if (b.FindForm() is Form form && !form.IsDisposed)
                    form.ActiveControl = null;
            };
        }
        // StateNormal/Tracking/Pressed/Disabled là PaletteTriple, còn OverrideFocus là PaletteTripleRedirect
        // (hai kiểu khác nhau) nên cần 2 overload; trình biên dịch tự chọn đúng cái.
        private static void Ap(PaletteTripleRedirect s, Color nen, Color vien, Color chu)
        {
            s.Back.Color1 = nen;
            s.Back.Color2 = nen;
            s.Border.Color1 = vien;
            s.Border.Color2 = vien;
            s.Content.ShortText.Color1 = chu;
            s.Content.ShortText.Color2 = chu;
        }
        private static void Ap(PaletteTriple s, Color nen, Color vien, Color chu)
        {
            s.Back.Color1 = nen;
            s.Back.Color2 = nen;
            s.Border.Color1 = vien;
            s.Border.Color2 = vien;
            s.Content.ShortText.Color1 = chu;
            s.Content.ShortText.Color2 = chu;
        }
        // =====================================================
        // THANH TRẠNG THÁI
        // =====================================================
        private static void DinhDangThanhTrangThai(StatusStrip ss)
        {
            ss.SizingGrip = false;
            ss.BackColor = MauThe;
            ss.Font = FontTrangThai;
            ss.Padding = new Padding(16, 0, 16, 0);
            ss.ImageScalingSize = new Size(16, 16); // icon nhỏ, tránh bị phóng to làm mờ
            ss.Renderer = new ThanhTrangThaiRenderer();
            foreach (ToolStripItem it in ss.Items)
                if (it is ToolStripStatusLabel)
                    it.ForeColor = MauTimDam;
            if (ss.Items["toolStripStatusLabel1"] is ToolStripStatusLabel l1)
                l1.ToolTipText = "Bấm để xem thông tin phần mềm";
        }
        private sealed class ThanhTrangThaiRenderer : ToolStripProfessionalRenderer
        {
            public ThanhTrangThaiRenderer() { RoundedEdges = false; }
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                using var b = new SolidBrush(MauThe);
                e.Graphics.FillRectangle(b, e.AffectedBounds);
            }
            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                using var p = new Pen(MauVienThe);
                e.Graphics.DrawLine(p, 0, 0, e.ToolStrip.Width, 0); // chỉ 1 vạch mảnh phía trên
            }
        }
        // =====================================================
        // DANH SÁCH (TreeView vẽ lại thành các hàng như bảng web)
        // Form gốc nạp node phẳng "N. Backup_....pmtd" (Tag = đường dẫn tệp), không có node gốc.
        // =====================================================
        private sealed class TrangThaiCay
        {
            public TreeNode? Hover;
            public readonly Dictionary<string, string> DungLuong = new(StringComparer.OrdinalIgnoreCase);
        }
        private static readonly ConditionalWeakTable<TreeView, TrangThaiCay> _trangThaiCay = new();
        private static void CauHinhCay(TreeView tv)
        {
            tv.BorderStyle = BorderStyle.None;
            tv.BackColor = MauThe;
            tv.ForeColor = MauChu;
            tv.Font = FontThuong;
            tv.Dock = DockStyle.Fill;
            tv.Margin = Padding.Empty;
            tv.ShowLines = false;
            tv.ShowPlusMinus = false;
            tv.ShowRootLines = false;
            tv.FullRowSelect = true;
            tv.HideSelection = false;
            tv.Indent = 20;
            float k = tv.DeviceDpi / 96f;
            tv.ItemHeight = Math.Max(34, (int)Math.Ceiling(FontThuong.GetHeight(tv.DeviceDpi)) + (int)(16 * k));
            tv.DrawMode = TreeViewDrawMode.OwnerDrawAll;
            tv.DrawNode += VeNutCay;
            tv.MouseMove += (s, e) =>
            {
                var tt = _trangThaiCay.GetOrCreateValue(tv);
                TreeNode? n = NodeTaiY(tv, e.Y);
                if (ReferenceEquals(n, tt.Hover)) return;
                VeLaiHang(tv, tt.Hover);
                tt.Hover = n;
                VeLaiHang(tv, n);
                tv.Cursor = n != null ? Cursors.Hand : Cursors.Default;
            };
            tv.MouseLeave += (s, e) =>
            {
                var tt = _trangThaiCay.GetOrCreateValue(tv);
                if (tt.Hover == null) return;
                var cu = tt.Hover;
                tt.Hover = null;
                VeLaiHang(tv, cu);
                tv.Cursor = Cursors.Default;
            };
            // Chống chớp khi cuộn / đổi kích thước + thanh cuộn mảnh
            tv.HandleCreated += (s, e) => BatDoubleBufferTree(tv);
            if (tv.IsHandleCreated) BatDoubleBufferTree(tv);
        }
        // Tìm hàng theo toạ độ Y (không phụ thuộc GetNodeAt, vì hàng chọn cả dòng rộng hơn chữ)
        private static TreeNode? NodeTaiY(TreeView tv, int y)
        {
            var n = tv.TopNode;
            if (n == null || tv.ItemHeight <= 0) return null;
            int top = n.Bounds.Top;
            if (y < top) return null;
            int buoc = (y - top) / tv.ItemHeight;
            for (int i = 0; i < buoc && n != null; i++) n = n.NextVisibleNode;
            if (n == null) return null;
            return y >= n.Bounds.Top && y < n.Bounds.Top + tv.ItemHeight ? n : null;
        }
        private static void VeLaiHang(TreeView tv, TreeNode? n)
        {
            if (n == null || n.TreeView != tv) return;
            tv.Invalidate(new Rectangle(0, n.Bounds.Top, tv.ClientSize.Width, tv.ItemHeight));
        }
        private static string LayDungLuong(TrangThaiCay tt, TreeNode node)
        {
            if (node.Tag is not string path || path.Length == 0) return "";
            if (tt.DungLuong.TryGetValue(path, out var da)) return da;
            string kq = "";
            try
            {
                if (File.Exists(path))
                    kq = DinhDangDungLuong(new FileInfo(path).Length);
            }
            catch { /* tệp đang bị khoá / mất quyền: bỏ trống */ }
            tt.DungLuong[path] = kq; // chỉ đọc đĩa 1 lần cho mỗi tệp
            return kq;
        }
        private static string DinhDangDungLuong(long bytes)
        {
            double s = bytes;
            if (s >= 1024d * 1024 * 1024) return (s / (1024d * 1024 * 1024)).ToString("0.##", CultureInfo.CurrentCulture) + " GB";
            if (s >= 1024d * 1024) return (s / (1024d * 1024)).ToString("0.##", CultureInfo.CurrentCulture) + " MB";
            if (s >= 1024d) return (s / 1024d).ToString("0.##", CultureInfo.CurrentCulture) + " KB";
            return s.ToString("0", CultureInfo.CurrentCulture) + " B";
        }
        private static void VeNutCay(object? sender, DrawTreeNodeEventArgs e)
        {
            if (sender is not TreeView tv || e.Node == null) return;
            var node = e.Node;
            if (node.Bounds.IsEmpty) { e.DrawDefault = false; return; }
            var g = e.Graphics;
            var tt = _trangThaiCay.GetOrCreateValue(tv);
            float k = tv.DeviceDpi / 96f;
            int w = tv.ClientSize.Width;
            int h = tv.ItemHeight;
            int top = node.Bounds.Top;
            var hang = new Rectangle(0, top, w, h);
            bool chon = node.IsSelected;
            bool hover = !chon && ReferenceEquals(tt.Hover, node);
            using (var nen = new SolidBrush(tv.BackColor))
                g.FillRectangle(nen, hang);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (chon || hover)
            {
                var vung = Rectangle.Inflate(hang, -(int)(8 * k), -(int)(2 * k));
                using var path = DuongBoGoc(vung, 8 * k);
                using var br = new SolidBrush(chon ? MauTimNhat : MauHang);
                g.FillPath(br, path);
                if (chon)
                {
                    int cao = (int)(vung.Height * 0.5f);
                    var thanh = new Rectangle(vung.Left + (int)(2 * k), vung.Top + (vung.Height - cao) / 2, Math.Max(3, (int)(3 * k)), cao);
                    using var pth = DuongBoGoc(thanh, thanh.Width / 2f);
                    using var bt = new SolidBrush(MauTim);
                    g.FillPath(bt, pth);
                }
            }
            var m = ReNode.Match(node.Text);
            string stt = m.Success ? m.Groups[1].Value : "";
            string ten = m.Success ? m.Groups[2].Value : node.Text;
            string dungLuong = m.Success && m.Groups[3].Success ? m.Groups[3].Value : LayDungLuong(tt, node);
            int vx = (int)(22 * k);
            int rongStt = (int)(30 * k);
            if (stt.Length > 0)
                TextRenderer.DrawText(g, stt, FontNho, new Rectangle(vx, top, rongStt, h), MauChuMo,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            vx += rongStt + (int)(12 * k);
            int canhIcon = (int)(18 * k);
            VeIconTep(g, new Rectangle(vx, top + (h - canhIcon) / 2, canhIcon, canhIcon), chon);
            vx += canhIcon + (int)(12 * k);
            int phai = w - (int)(24 * k);
            if (dungLuong.Length > 0)
            {
                int rongPill = DoRong(g, dungLuong, FontNho) + (int)(24 * k);
                var pill = new Rectangle(phai - rongPill, top + (int)(7 * k), rongPill, h - (int)(14 * k));
                VeVienThuoc(g, pill, dungLuong, chon ? Color.White : MauTimNhat, MauTimDam);
                phai = pill.Left - (int)(16 * k);
            }
            string thoiGian = LayThoiGian(ten);
            if (thoiGian.Length > 0)
            {
                int rongTg = DoRong(g, thoiGian, FontNho);
                // chỉ hiện ngày giờ khi đủ chỗ, tránh đè lên tên tệp
                if (phai - rongTg - vx > (int)(200 * k))
                {
                    TextRenderer.DrawText(g, thoiGian, FontNho, new Rectangle(phai - rongTg, top, rongTg, h), MauChuMo, CoDo);
                    phai -= rongTg + (int)(16 * k);
                }
            }
            var chuTen = new Rectangle(vx, top, Math.Max(10, phai - vx), h);
            TextRenderer.DrawText(g, ten, chon ? FontDam : FontThuong, chuTen, chon ? MauTimDam : MauChu, CoChuDon);
            e.DrawDefault = false;
        }
        // Biểu tượng tệp vẽ bằng vector (form gốc không dùng ImageList)
        private static void VeIconTep(Graphics g, Rectangle r, bool chon)
        {
            float k = r.Width / 18f;
            float rongThan = r.Width * 0.62f;
            float caoThan = r.Height * 0.9f;
            float x = r.X + (r.Width - rongThan) / 2f;
            float y = r.Y + (r.Height - caoThan) / 2f;
            float gap = rongThan * 0.38f;
            var diem = new[]
            {
                new PointF(x, y),
                new PointF(x + rongThan - gap, y),
                new PointF(x + rongThan, y + gap),
                new PointF(x + rongThan, y + caoThan),
                new PointF(x, y + caoThan)
            };
            using (var fill = new SolidBrush(chon ? Color.White : MauTimNhat))
                g.FillPolygon(fill, diem);
            using (var pen = new Pen(MauTim, Math.Max(1f, 1.2f * k)) { LineJoin = LineJoin.Round })
                g.DrawPolygon(pen, diem);
            // góc gập
            var goc = new[]
            {
                new PointF(x + rongThan - gap, y),
                new PointF(x + rongThan - gap, y + gap),
                new PointF(x + rongThan, y + gap)
            };
            using (var br = new SolidBrush(MauTim))
                g.FillPolygon(br, goc);
            // 2 dòng chữ giả
            using var pl = new Pen(Color.FromArgb(160, MauTim), Math.Max(1f, 1.2f * k));
            float lx1 = x + rongThan * 0.2f, lx2 = x + rongThan * 0.8f;
            g.DrawLine(pl, lx1, y + caoThan * 0.55f, lx2, y + caoThan * 0.55f);
            g.DrawLine(pl, lx1, y + caoThan * 0.75f, lx2 - rongThan * 0.2f, y + caoThan * 0.75f);
        }
        private static string LayThoiGian(string tenTep)
        {
            var m = ReThoiGian.Match(tenTep);
            if (!m.Success) return "";
            return DateTime.TryParseExact(m.Groups[1].Value + m.Groups[2].Value, "yyyyMMddHHmmss",
                       CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)
                ? dt.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture)
                : "";
        }
        private static void VeVienThuoc(Graphics g, Rectangle r, string chu, Color nen, Color mauChu)
        {
            using (var path = DuongBoGoc(r, r.Height / 2f))
            using (var br = new SolidBrush(nen))
                g.FillPath(br, path);
            TextRenderer.DrawText(g, chu, FontNho, r, mauChu,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoClipping);
        }
        // TVM_SETEXTENDEDSTYLE: DOUBLEBUFFER (0x4) + AUTOHSCROLL (0x20); theme "Explorer" cho thanh cuộn mảnh;
        // TVS_NOHSCROLL (0x8000) bỏ thanh cuộn ngang (hàng đã tự co theo chiều rộng).
        private static void BatDoubleBufferTree(TreeView tv)
        {
            try
            {
                SetWindowTheme(tv.Handle, "Explorer", null);
                SendMessage(tv.Handle, 0x112C, (IntPtr)0x0024, (IntPtr)0x0024);
                const int GWL_STYLE = -16;
                long style = IntPtr.Size == 8
                    ? GetWindowLongPtr(tv.Handle, GWL_STYLE).ToInt64()
                    : GetWindowLong32(tv.Handle, GWL_STYLE);
                style |= 0x8000;
                if (IntPtr.Size == 8) SetWindowLongPtr(tv.Handle, GWL_STYLE, new IntPtr(style));
                else SetWindowLong32(tv.Handle, GWL_STYLE, (int)style);
            }
            catch { /* hệ điều hành cũ: bỏ qua */ }
        }
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr hWnd, string? subApp, string? subIdList);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
        private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);
        // =====================================================
        // VẼ BO GÓC
        // =====================================================
        private static GraphicsPath DuongBoGoc(RectangleF r, float banKinh)
        {
            var p = new GraphicsPath();
            float d = Math.Max(1f, Math.Min(banKinh * 2f, Math.Min(r.Width, r.Height)));
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
        /// <summary>
        /// Thẻ (card) kiểu web: nền, viền mảnh, bóng đổ nhẹ, góc bo vẽ khử răng cưa.
        /// Góc ngoài được tô bằng màu nền của cha nên không bị góc vuông / răng cưa như dùng Region.
        /// Control con nằm trong vùng Padding nên không bao giờ đè lên góc bo.
        /// </summary>
        private sealed class TheWeb : Panel
        {
            private string _tieuDe = "";
            private Color _mauNen = Color.White;
            [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Visible)]
            public int BanKinh { get; set; } = 14;
            [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Visible)]
            public string TieuDe
            {
                get => _tieuDe;
                set { _tieuDe = value ?? ""; Invalidate(); }
            }
            [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Visible)]
            public Color MauNen
            {
                get => _mauNen;
                set { _mauNen = value; BackColor = value; Invalidate(); }
            }
            public TheWeb()
            {
                SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                DoubleBuffered = true;
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                float k = DeviceDpi / 96f;
                g.Clear(Parent?.BackColor ?? MauNenTrang);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int bong = Math.Max(2, (int)(3 * k));
                var than = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f - bong);
                float r = BanKinh * k;
                for (int i = bong; i >= 1; i--)
                {
                    using var sp = DuongBoGoc(new RectangleF(than.X, than.Y + i, than.Width, than.Height), r);
                    using var sb = new SolidBrush(Color.FromArgb(9, 70, 50, 130));
                    g.FillPath(sb, sp);
                }
                using (var path = DuongBoGoc(than, r))
                {
                    using var fill = new SolidBrush(_mauNen);
                    g.FillPath(fill, path);
                    using var pen = new Pen(MauVienThe, 1f);
                    g.DrawPath(pen, path);
                }
                if (_tieuDe.Length > 0) VeTieuDe(g, k);
            }
            private void VeTieuDe(Graphics g, float k)
            {
                int trai = Padding.Left;
                int vach = Padding.Top - (int)(6 * k);         // đường kẻ ngăn tiêu đề / nội dung
                int tam = vach / 2;                             // tâm dọc của dòng tiêu đề
                var m = ReTieuDe.Match(_tieuDe);
                string so = m.Success ? m.Groups[1].Value : "";
                string chu = m.Success ? m.Groups[2].Value.Trim() : _tieuDe;
                int cao = (int)Math.Ceiling(FontTieuDeThe.GetHeight(g)); // chiều cao dòng chữ theo DPI hiện tại
                int x = trai;
                if (so.Length > 0)
                {
                    int d = cao + (int)(4 * k);
                    var hinhTron = new Rectangle(x, tam - d / 2, d, d);
                    using (var br = new SolidBrush(MauTim))
                        g.FillEllipse(br, hinhTron);
                    TextRenderer.DrawText(g, so, FontSoThuTu, hinhTron, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                    x += d + (int)(10 * k);
                }
                var khung = new Rectangle(x, tam - cao / 2 - 1, Math.Max(10, Width - x - Padding.Right), cao + 2);
                TextRenderer.DrawText(g, chu, FontTieuDeThe, khung, MauTimDam, CoChuDon);
                using var pen = new Pen(MauVach, 1f);
                g.DrawLine(pen, trai, vach + 0.5f, Width - Padding.Right, vach + 0.5f);
            }
        }
    }
}