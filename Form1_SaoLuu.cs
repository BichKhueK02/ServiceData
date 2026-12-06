//using ServiceRestore;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
namespace ServiceData
{
    public partial class Form1_Saoluu : Form
    {
        // ===== THƯ MỤC HỆ THỐNG =====
        private readonly string thuMucPhanMem = AppContext.BaseDirectory;
        // ===== UI STATE =====
        private string _btnTextGoc = "";
        private Color _btnBackColorGoc;
        private bool _btnEnabledGoc;
        private string _lastLabel = "";
        private string _lastPath = "";
        private string _lastNodeOverPath = "";
        private bool _suppressUI = false;
        private DateTime _lastClickTime = DateTime.MinValue;
        private readonly Dictionary<string, long> _sizeCache = new();
        private TreeNode? _lastNodeOver = null;
        private int _freezeCount = 0;
        // ===== WIN32 =====
        private const int WM_SETREDRAW = 0x0B;
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        // ===== CONSTRUCTOR INIT =====
        public Form1_Saoluu()
        {
            InitializeComponent();
            // ===== VỊ TRÍ MỞ =====
            Module_GiaoDienForm1SaoLuuWeb.ApDung(this);
            this.StartPosition = FormStartPosition.CenterScreen;
            // ===== KÍCH THƯỚC BAN ĐẦU =====
            //this.Size = new Size(1280, 720);
            //// ===== GIỚI HẠN TỐI THIỂU =====
            //this.MinimumSize = new Size(1280, 720);
            // ===== CHO PHÉP FULL SCREEN =====
            this.WindowState = FormWindowState.Normal;
            // ===== CHO PHÉP PHÓNG TO / THU NHỎ =====
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.MinimizeBox = true;
            // ===== KHÔNG ĐƯỢC SET LẠI LẦN 2 =====         
            this.Load += Form1_Saoluu_Load;
            this.FormClosing += Form1_Saoluu_FormClosing;
        }
        private void Form1_Saoluu_Load(object? sender, EventArgs e)
        {
            Module_NhatKy.NhoNguoiThucHien();
            Directory.CreateDirectory(Module_KennelServiceCrypto.DuongdanGPSThuMucBansaoluu);
            treeView1.ImageList = TaoImageList();
            treeView1.AfterSelect += TreeView1_AfterSelect;
            treeView1.MouseMove += TreeView1_MouseMove;
            CauHinhStatusStrip();
            TaiCayThuMuc();
            InitToolTips();
            CapNhatTongSoStatus(); // 👈 THÊM DÒNG NÀY
            treeView1.HideSelection = false;
            treeView1.FullRowSelect = true;
            treeView1.HotTracking = true;
            treeView1.BorderStyle = BorderStyle.None;
        }
        private void Form1_Saoluu_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true; // chặn tiếng "beep" Enter
                kryptonButton2_TaoBanSaoLuu.PerformClick();
            }
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter)
            {
                // tránh TextBox nhập liệu
                if (ActiveControl is TextBoxBase)
                    return base.ProcessCmdKey(ref msg, keyData);
                kryptonButton2_TaoBanSaoLuu.PerformClick();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
        private void InitToolTips()
        {
            if (toolTip1 == null) return;
            toolTip1.IsBalloon = true;
            toolTip1.ToolTipTitle = "Gợi ý thao tác";
            toolTip1.ToolTipIcon = ToolTipIcon.Info;
            SetTip(kryptonButton1_XoaBanSaoLuu, "Xóa bản sao lưu");
            SetTip(kryptonButton2_TaoBanSaoLuu, "Tạo bản sao lưu");
        }
        private void SetTip(Control? control, string text)
        {
            if (control != null) toolTip1.SetToolTip(control, text);
        }
        private void TreeFreeze()
        {
            if (_freezeCount++ > 0) return;
            SendMessage(treeView1.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
        }
        private void TreeUnfreeze()
        {
            if (--_freezeCount > 0) return;
            SendMessage(treeView1.Handle, WM_SETREDRAW, new IntPtr(1), IntPtr.Zero);
            treeView1.BeginUpdate();
            treeView1.EndUpdate();
            treeView1.Invalidate();
        }
        private void TreeView1_MouseMove(object? sender, MouseEventArgs e)
        {
            // Xác định node đang nằm dưới con trỏ chuột
            TreeNode? node = treeView1.GetNodeAt(e.Location);
            // Nếu di chuột ra ngoài hoặc đổi node, cập nhật tooltip
            if (node != _lastNodeOver)
            {
                _lastNodeOver = node;
                if (node != null && node.Tag is string path && File.Exists(path))
                {
                    FileInfo fi = new FileInfo(path);
                    // Xây dựng chuỗi thông tin
                    string info = $"Loại tệp: Mã hóa\n" +
                                  $"Thuật toán: PMTD Secure Container\n" +
                                  $"Encryption v4 (PSCE-v4)\n" +
                                  $"Dung lượng: {FormatSize(fi.Length)}\n" +
                                  $"Ngày tạo: {fi.CreationTime:dd/MM/yyyy HH:mm}\n" +
                                  $"Dành cho: PhanMemThiDua2026\n" +
                                  $"Admin: TrungKien (0975.2879.73)";
                    toolTip1.SetToolTip(treeView1, info);
                }
                else
                {
                    // Nếu không phải là file hoặc là node gốc, không hiện hoặc hiện trống
                    toolTip1.SetToolTip(treeView1, null);
                }
            }
        }
        private void DatTrangThaiDangXuLy()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(DatTrangThaiDangXuLy));
                return;
            }
            // 1. Lưu lại trạng thái
            _btnTextGoc = kryptonButton2_TaoBanSaoLuu.Text;
            _btnBackColorGoc = kryptonButton2_TaoBanSaoLuu.BackColor;
            _btnEnabledGoc = kryptonButton2_TaoBanSaoLuu.Enabled;
            // 2. NGẮT KẾT NỐI DATA BINDING (Ngăn lỗi Masking)
            kryptonButton2_TaoBanSaoLuu.DataBindings.Clear();
            // 3. Cập nhật trạng thái thủ công
            kryptonButton2_TaoBanSaoLuu.Text = "Đang xử lý...";
            kryptonButton2_TaoBanSaoLuu.BackColor = Color.FromArgb(144, 238, 144);
            kryptonButton2_TaoBanSaoLuu.Enabled = false;
            // 4. Ép buộc render lại ngay lập tức
            kryptonButton2_TaoBanSaoLuu.Refresh();
        }
        private void KhoiPhucTrangThaiNut()
        {
            kryptonButton2_TaoBanSaoLuu.Text = _btnTextGoc ?? "Tạo bản sao";
            kryptonButton2_TaoBanSaoLuu.BackColor = _btnBackColorGoc;
            kryptonButton2_TaoBanSaoLuu.Enabled = _btnEnabledGoc;
        }
        private void TaiCayThuMuc()
        {
            TreeFreeze();
            try
            {
                treeView1.BeginUpdate();
                treeView1.Nodes.Clear();
                var root = new TreeNode("DANH SÁCH BẢN SAO LƯU")
                {
                    Tag = Module_KennelServiceCrypto.DuongdanGPSThuMucBansaoluu,
                    ImageIndex = 0,
                    SelectedImageIndex = 0
                };
                var files = Directory.Exists(Module_KennelServiceCrypto.DuongdanGPSThuMucBansaoluu)
                            ? Module_KennelServiceCrypto.LietKeBanSaoLuu(Module_KennelServiceCrypto.DuongdanGPSThuMucBansaoluu)
                                .OrderByDescending(File.GetCreationTime)
                                .ToList()
                            : new List<string>();
                int stt = 1;
                foreach (var file in files)
                {
                    try
                    {
                        FileInfo fi = new FileInfo(file);
                        // Định dạng an toàn
                        string sizeText = FormatSize(fi.Length);
                        TreeNode node = new TreeNode($"{stt}. {fi.Name} ({sizeText})")
                        {
                            Tag = file,
                            ImageIndex = 1,
                            SelectedImageIndex = 1
                        };
                        root.Nodes.Add(node);
                        stt++;
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Lỗi xử lý file {file}: {ex.Message}");
                    }
                }
                treeView1.Nodes.Add(root);
                root.Expand();
            }
            finally
            {
                treeView1.EndUpdate();
                TreeUnfreeze();
            }
        }
        private void TreeView1_AfterSelect(object? sender, TreeViewEventArgs e)
        {
            if (_suppressUI) return;
            if (e.Node?.Tag == null) return;
            string path = e.Node.Tag.ToString();
            if (string.IsNullOrWhiteSpace(path)) return;
            // chỉ xử lý file .pmtd thật
            if (!File.Exists(path)) return; // Đã sửa IOFile thành File
            if ((DateTime.Now - _lastClickTime).TotalMilliseconds < 80 &&
                _lastPath == path)
                return;
            _lastClickTime = DateTime.Now;
            _lastPath = path;
            long bytes = new FileInfo(path).Length;
            string text = Path.GetFileName(path);
            BeginInvoke(new Action(() =>
            {
                CapNhatLabelThuMuc(text, FormatSize(bytes));
            }));
        }
        private static string FormatSize(long bytes)
        {
            if (bytes <= 0) return "0 B";
            double size = (double)bytes;
            // KB, MB, GB hằng số
            if (size < 1024) return $"{size:F0} B";
            size /= 1024;
            if (size < 1024) return $"{size:F1} KB";
            size /= 1024;
            if (size < 1024) return $"{size:F1} MB";
            size /= 1024;
            return $"{size:F2} GB";
        }
        private ImageList TaoImageList()
        {
            var list = new ImageList
            {
                ImageSize = new Size(18, 18),
                ColorDepth = ColorDepth.Depth32Bit
            };
            list.Images.Add(VeEmoji("📁", Color.DodgerBlue)); // 0
            list.Images.Add(VeEmoji("📄", Color.Firebrick));  // 1
            return list;
        }
        private Bitmap VeEmoji(string emoji, Color mau)
        {
            Bitmap bmp = new Bitmap(18, 18);
            using Graphics g = Graphics.FromImage(bmp);
            using Font f = new Font("Segoe UI Emoji", 12, FontStyle.Regular, GraphicsUnit.Pixel);
            using Brush b = new SolidBrush(mau);
            g.Clear(Color.Transparent);
            g.DrawString(emoji, f, b, -1, -1);
            return bmp;
        }
        private void CauHinhStatusStrip()
        {
            statusStrip1.SizingGrip = false;
            statusStrip1.LayoutStyle = ToolStripLayoutStyle.HorizontalStackWithOverflow;
            // LEFT
            toolStripStatusLabel1.Text = "TrungKien | Version 11 - Updated 30/5/2026";
            toolStripStatusLabel1.Alignment = ToolStripItemAlignment.Left;
            toolStripStatusLabel1.Spring = false;
            // RIGHT
            toolStripStatusLabel2.Alignment = ToolStripItemAlignment.Right;
            toolStripStatusLabel2.Spring = false;
            toolStripStatusLabel2.AutoSize = true;
            int tongSo = 0;
            try
            {
                tongSo = Module_KennelServiceCrypto.LietKeBanSaoLuu(Module_KennelServiceCrypto.DuongdanGPSThuMucBansaoluu).Length;
            }
            catch { }
            toolStripStatusLabel2.Text = $"Tổng số: {tongSo} bản sao lưu";
        }
        private void GoiLaiMeYeu()
        {
            var ketQua = MessageBox.Show(
                "Việc sao lưu đã hoàn tất thành công.\nBạn có muốn mở lại phần mềm PhanMemThiDua2026 không?",
                "Thông báo",
                MessageBoxButtons.OKCancel,
                MessageBoxIcon.Question);
            if (ketQua == DialogResult.OK)
            {
                MoLaiPhanMemMe();
                Application.Exit();   // FormClosing không mở mẹ lần 2 (đã đánh dấu _daMoPhanMemMe)
            }
        }
        // Mở lại phần mềm mẹ ĐÚNG 1 lần (trước đây GoiLaiMeYeu và FormClosing cùng mở => 2 tiến trình mẹ chạy đua)
        private bool _daMoPhanMemMe;
        private void MoLaiPhanMemMe()
        {
            if (_daMoPhanMemMe) return;
            _daMoPhanMemMe = true;
            if (!Module_NhatKy.DaGhi) Module_NhatKy.GhiNhatKy("Đóng ServiceBackup", "Không tạo bản sao lưu nào");   // ghi TRƯỚC khi mở mẹ
            Module_NhanKhoa.Xoa();   // mẹ chạy lại => khóa của phiên này hết tác dụng, xóa ngay khỏi RAM
            try
            {
                string exe = Path.Combine(thuMucPhanMem, "PhanMemThiDua2026.exe");
                if (File.Exists(exe))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = exe,
                        WorkingDirectory = thuMucPhanMem,
                        UseShellExecute = true
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Không thể mở lại phần mềm mẹ: " + ex.Message);
            }
        }
        private void Form1_Saoluu_FormClosing(object? sender, FormClosingEventArgs e)
        {
            // Đang mã hóa dở mà đóng thì tệp tạm bị bỏ dở: chặn đóng cho tới khi xong
            if (_dangSaoLuu && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                MessageBox.Show("Đang sao lưu, vui lòng chờ hoàn tất rồi mới đóng.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            MoLaiPhanMemMe();
        }
        private void CapNhatLabelThuMuc(string ten, string dungLuong)
        {
            if (label1_TenThuMucVuaTao == null || label1_TenThuMucVuaTao.IsDisposed) return;
            // Đảm bảo đầu vào không null
            string displayTen = string.IsNullOrEmpty(ten) ? "Không xác định" : ten;
            string displayDungLuong = string.IsNullOrEmpty(dungLuong) ? "0 B" : dungLuong;
            string text = string.Format("Tệp: {0} ({1})", displayTen, displayDungLuong);
            if (_lastLabel == text) return;
            _lastLabel = text;
            if (label1_TenThuMucVuaTao.InvokeRequired)
            {
                label1_TenThuMucVuaTao.BeginInvoke(new Action(() => {
                    label1_TenThuMucVuaTao.Text = text;
                }));
            }
            else
            {
                label1_TenThuMucVuaTao.Text = text;
            }
        }
        private void CapNhatTongSoStatus()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(CapNhatTongSoStatus));
                return;
            }
            try
            {
                int tongSo = 0;
                string path = Module_KennelServiceCrypto.DuongdanGPSThuMucBansaoluu;
                if (Directory.Exists(path))
                {
                    // Đếm file .bak/.pmtd
                    tongSo = Module_KennelServiceCrypto.LietKeBanSaoLuu(path).Length;
                }
                // ĐỊNH DẠNG AN TOÀN: Đảm bảo không sử dụng Mask gây lỗi
                toolStripStatusLabel2.Text = string.Format("Tổng số: {0} bản sao lưu", tongSo);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Lỗi status: " + ex.Message);
                toolStripStatusLabel2.Text = "Tổng số: 0 bản sao lưu";
            }
        }
        private void kryptonButton1_XoaBanSaoLuu_Click(object sender, EventArgs e)
        {
            try
            {
                // 1. Kiểm tra chọn node
                if (treeView1.SelectedNode == null)
                {
                    MessageBox.Show("Vui lòng chọn bản sao cần xóa trong danh sách.", "Chưa chọn", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                // 2. Lấy đường dẫn từ Tag của Node
                string duongDan = treeView1.SelectedNode.Tag as string ?? "";
                if (string.IsNullOrWhiteSpace(duongDan) || !File.Exists(duongDan))
                {
                    MessageBox.Show("Node này không phải là tệp sao lưu hợp lệ!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                // 3. Xác nhận xóa
                var kq = MessageBox.Show($"Bạn có chắc muốn xóa bản sao:\n\n{Path.GetFileName(duongDan)} ?",
                                         "Xác nhận xóa", MessageBoxButtons.OKCancel, MessageBoxIcon.Question);
                if (kq != DialogResult.OK) return;
                // 4. XÓA TỆP
                File.Delete(duongDan);
                Module_NhatKy.GhiNhatKy("Xóa bản sao lưu", "Đã xóa tệp: " + Path.GetFileName(duongDan));
                // 5. Cập nhật lại giao diện
                TaiCayThuMuc();        // Refresh lại cây tệp
                CapNhatTongSoStatus(); // Đếm lại tổng số tệp sao lưu
                label1_TenThuMucVuaTao.Text = "Đã xóa bản sao thành công.";
            }
            catch (Exception ex)
            {
                // Ghi log lỗi để debug nếu cần
                Debug.WriteLine("Lỗi khi xóa: " + ex.Message);
            }
        }
        private void toolStripStatusLabel1_Click(object sender, EventArgs e)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("      SERVICE BACKUP SYSTEM");
            sb.AppendLine();
            sb.AppendLine("1. Thông tin phần mềm");
            sb.AppendLine("Tên hệ thống : ServiceBackup");
            sb.AppendLine("Phiên bản    : v11.0 (30/05/2026)");
            sb.AppendLine("Mục đích     : Dịch vụ sao lưu & phục hồi dữ liệu");
            sb.AppendLine("Hệ thống     : Phần mềm thi đua 2026");
            sb.AppendLine();
            sb.AppendLine("2. Kiến trúc và công nghệ");
            sb.AppendLine("• Container Engine : PMTD Secure Container v4");
            sb.AppendLine("• Mã hóa dữ liệu    : AES-256 (PSCE-v4)");
            sb.AppendLine("• Băm kiểm tra      : SHA Integrity Check");
            sb.AppendLine("• Định dạng lưu trữ : .bak Secure Archive");
            sb.AppendLine();
            sb.AppendLine("3. Chức năng chính");
            sb.AppendLine("• Tạo bản sao lưu hệ thống");
            sb.AppendLine("• Quản lý danh sách backup");
            sb.AppendLine("• Xóa / phục hồi dữ liệu an toàn");
            sb.AppendLine("• Kiểm tra toàn vẹn dữ liệu sau đóng gói");
            sb.AppendLine();
            sb.AppendLine("4. Thông tin kỹ thuật");
            sb.AppendLine("• Tối ưu hiệu năng TreeView (Double Buffering)");
            sb.AppendLine("• Giảm flicker UI khi xử lý file lớn");
            sb.AppendLine("• Kiểm soát trạng thái xử lý an toàn thread UI");
            sb.AppendLine();
            sb.AppendLine("5. Liên hệ hỗ trợ");
            sb.AppendLine("Tác giả : Trung Kiên");
            sb.AppendLine("liên hệ : 0975.2879.73");
            sb.AppendLine();
            sb.AppendLine("6. Ghi chú bảo mật");
            sb.AppendLine("Dữ liệu được mã hóa và đóng gói dưới định dạng .bak");
            sb.AppendLine("Không hỗ trợ giải nén thủ công để đảm bảo an toàn hệ thống.");
            MessageBox.Show(
                sb.ToString(),
                "ServiceBackup - System Information",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }
        private static void GhiLoiSaoLuu(string lyDo) => Module_NhatKy.GhiNhatKy("Sao lưu dữ liệu thất bại", lyDo);
        private bool _dangSaoLuu;
        private async void kryptonButton2_TaoBanSaoLuu_Click(object sender, EventArgs e)
        {
            if (_dangSaoLuu) return;   // Enter/nhấp đúp không chạy 2 lần song song
            _dangSaoLuu = true;
            DatTrangThaiDangXuLy();
            try
            {
                string database = Module_KennelServiceCrypto.DuongdanGPSThuMucDatabase;
                string backup = Module_KennelServiceCrypto.DuongdanGPSThuMucBansaoluu;
                if (!Directory.Exists(database))
                {
                    GhiLoiSaoLuu("Không tìm thấy Database");
                    MessageBox.Show("Không tìm thấy Database!");
                    return;
                }
                Directory.CreateDirectory(backup);
                kryptonButton2_TaoBanSaoLuu.Enabled = false;
                bool ok;
                // Cờ "đang xử lý" đặt TRƯỚC khi chờ mẹ đóng: phần mềm mẹ mở ra giữa chừng sẽ chờ, không đụng CSDL đang được đọc
                using (Module_KennelServiceCrypto.DatCoDangXuLy())
                {
                    // Phần mềm mẹ phải thoát hẳn: sao lưu lúc mẹ còn ghi CSDL có thể ra bản "thành công" nhưng khôi phục xong CSDL hỏng
                    bool meDaDong = await Task.Run(() => Module_KennelServiceCrypto.ChoPhanMemMeDong());
                    if (!meDaDong)
                    {
                        GhiLoiSaoLuu("Phần mềm chính vẫn đang chạy");
                        MessageBox.Show(
                            "Phần mềm chính (PhanMemThiDua2026) vẫn đang chạy.\nVui lòng đóng phần mềm chính rồi bấm sao lưu lại.",
                            "Chưa thể sao lưu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    Module_KennelServiceCrypto.XoaLoiCu(backup, Module_KennelServiceCrypto.TEP_LOI_SAO_LUU);
                    ok = await Task.Run(() => Module_KennelServiceCrypto.MaHoaCSDL(database, backup));
                }
                if (!ok)
                {
                    string? loi = Module_KennelServiceCrypto.DocVaXoaLoi(backup, Module_KennelServiceCrypto.TEP_LOI_SAO_LUU);
                    GhiLoiSaoLuu(loi ?? "Không thể tạo bản sao lưu");
                    MessageBox.Show(loi ?? "Không thể tạo bản sao lưu! (Vui lòng kiểm tra quyền ghi tệp hoặc tệp đang bị khóa)",
                        "Lỗi sao lưu", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                TaiCayThuMuc();
                CapNhatTongSoStatus();
                string? newest = Module_KennelServiceCrypto.LietKeBanSaoLuu(backup)
                                          .OrderByDescending(File.GetLastWriteTimeUtc)
                                          .FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(newest))
                {
                    FileInfo fi = new FileInfo(newest);
                    CapNhatLabelThuMuc(fi.Name, FormatSize(fi.Length));
                }
                Module_NhatKy.GhiNhatKy("Sao lưu dữ liệu thành công", string.IsNullOrWhiteSpace(newest)
                    ? "" : $"Đã tạo bản sao lưu: {Path.GetFileName(newest)} ({FormatSize(new FileInfo(newest).Length)})");
                GoiLaiMeYeu();
            }
            catch (Exception ex)
            {
                GhiLoiSaoLuu(ex.Message);
                MessageBox.Show(ex.ToString(), "SYSTEM ERROR");
            }
            finally
            {
                _dangSaoLuu = false;
                KhoiPhucTrangThaiNut();
                kryptonButton2_TaoBanSaoLuu.Enabled = true;
            }
        }
    }
}
