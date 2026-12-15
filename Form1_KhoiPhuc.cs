using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace ServiceData
{
    public partial class Form1_KhoiPhuc : Form
    {
        // === CẤU HÌNH HỆ THỐNG ===
        private readonly string exePath = AppContext.BaseDirectory;
        private TreeNode? _lastNodeOver;
        // === CẤU HÌNH TỆP TIN ===
        private readonly string _prefix = "Backup_";
        private readonly string _extension = Module_KennelServiceCrypto.DuoiTepSaoLuu;
        // === TRẠNG THÁI ===
        private bool _daMoPhanMemMe = false;
        private bool _daLoad = false;
        private string? _tepSaoLuuDangChon;
        public Form1_KhoiPhuc()
        {
            InitializeComponent();
            Module_GiaoDienForm1KhoiPhucWeb.ApDung(this);   // giao diện kiểu trang web (phải gọi ngay sau InitializeComponent)
            this.StartPosition = FormStartPosition.CenterScreen;
            //this.Size = new Size(1280, 720);
            //this.MinimumSize = new Size(1280, 720);
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.Load += Form1_KhoiPhuc_Load;
            this.FormClosing += Form1_KhoiPhuc_FormClosing;
            this.treeView1.MouseMove += new MouseEventHandler(treeView1_MouseMove);
        }
        private void Form1_KhoiPhuc_Load(object? sender, EventArgs e)
        {
            if (_daLoad) return;
            _daLoad = true;
            Module_NhatKy.NhoNguoiThucHien();   // đọc TRƯỚC khi khôi phục thay csdl3.db
            try
            {
                this.SuspendLayout();
                statusStrip1.SuspendLayout();
                // Progress init
                toolStripProgressBar1_TienTrinh.Minimum = 0;
                toolStripProgressBar1_TienTrinh.Maximum = 100;
                toolStripProgressBar1_TienTrinh.Value = 0;
                toolStripProgressBar1_TienTrinh.Visible = false;
                // Status text
                toolStripStatusLabel1.Text = "TrungKien | Version 11 - Updated 21/11/2026";
                toolStripStatusLabel1.Alignment = ToolStripItemAlignment.Left;
                toolStripStatusLabel1.Spring = true;
                toolStripStatusLabel3_TongSoBanSaoLuu.Alignment = ToolStripItemAlignment.Right;
                SetThongTinThuMucVisible(false);
                TaiCayThuMuc();
                InitToolTips();
                this.BeginInvoke(new Action(() =>
                {
                    CapNhatTongSoBanSaoLuu();
                }));
            }
            finally
            {
                statusStrip1.ResumeLayout();
                this.ResumeLayout();
            }
            statusStrip1.SizingGrip = false;
            statusStrip1.GripStyle = ToolStripGripStyle.Hidden;
            statusStrip1.CanOverflow = false;
            statusStrip1.LayoutStyle = ToolStripLayoutStyle.HorizontalStackWithOverflow;
            // (Đã bỏ việc ép tắt phần mềm mẹ khi mở form: phần mềm mẹ tự thoát sau khi mở dịch vụ này.
            //  Lúc bấm khôi phục, ChoPhanMemMeDong() chỉ chờ nó đóng, không "kill" tiến trình.)
        }
        private void SetThongTinThuMucVisible(bool visible)
        {
            label1_TenThuMuc.Visible = visible;
            label1_DuongLuongThuMuc.Visible = visible;
        }
        private void treeView1_MouseMove(object sender, MouseEventArgs e)
        {
            TreeNode? node = treeView1.GetNodeAt(e.Location);
            if (node != _lastNodeOver)
            {
                _lastNodeOver = node;
                if (node != null && node.Tag is string path && File.Exists(path))
                {
                    FileInfo fi = new FileInfo(path);
                    string info = $"Loại tệp: Mã hóa\n" +
                                  $"Thuật toán: PMTD Secure Container\n" +
                                  $"Encryption v4 (PSCE-v4)\n" +
                                  $"Dung lượng: {DinhDangDungLuong(fi.Length)}\n" +
                                  $"Ngày tạo: {fi.CreationTime:dd/MM/yyyy HH:mm}\n" +
                                  $"Dành cho: PhanMemThiDua2026.exe\n" +
                                  $"Admin: TrungKien (0975.2879.73)";
                    toolTip1.SetToolTip(treeView1, info);
                }
                else
                {
                    toolTip1.SetToolTip(treeView1, null);
                }
            }
        }
        private void TaiCayThuMuc()
        {
            treeView1.BeginUpdate();
            treeView1.Nodes.Clear();
            if (!Directory.Exists(Module_KennelServiceCrypto.DuongdanGPSThuMucDatabase))
                Directory.CreateDirectory(Module_KennelServiceCrypto.DuongdanGPSThuMucDatabase);
            var files = Module_KennelServiceCrypto.LietKeBanSaoLuu(Module_KennelServiceCrypto.DuongdanGPSThuMucBansaoluu)
                .Select(f => new FileInfo(f))
                .OrderByDescending(f => f.CreationTime)
                .ToList();
            for (int i = 0; i < files.Count; i++)
            {
                var file = files[i];
                string displayText = $"{i + 1}. {file.Name}";
                TreeNode node = new TreeNode(displayText)
                {
                    Tag = file.FullName
                };
                treeView1.Nodes.Add(node);
            }
            treeView1.EndUpdate();
            toolStripStatusLabel3_TongSoBanSaoLuu.Text = $"Tổng cộng: {files.Count} bản sao lưu";
        }
        private void Form1_KhoiPhuc_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (_dangKhoiPhuc && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                MessageBox.Show("Đang khôi phục dữ liệu, vui lòng chờ hoàn tất rồi mới đóng.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (_daMoPhanMemMe) return;
            KhoiChayPhanMemMeCachLy();
        }
        // Cờ "dịch vụ đang ghi CSDL": phần mềm mẹ mở ra trong lúc này sẽ chờ, không đọc CSDL đang bị thay
        private IDisposable? _coDangXuLy;
        private void DatCoDangXuLy() { _coDangXuLy ??= Module_KennelServiceCrypto.DatCoDangXuLy(); }
        private void BoCoDangXuLy() { _coDangXuLy?.Dispose(); _coDangXuLy = null; }
        private void KhoiChayPhanMemMeCachLy()
        {
            BoCoDangXuLy();
            if (!Module_NhatKy.DaGhi) Module_NhatKy.GhiNhatKy("Đóng ServiceRestore", "Không khôi phục dữ liệu");   // ghi TRƯỚC khi mở mẹ
            Module_NhanKhoa.Xoa();   // mẹ chạy lại => khóa của phiên này hết tác dụng, xóa ngay khỏi RAM
            try
            {
                string exeMe = Path.Combine(exePath, "PhanMemThiDua2026.exe");
                if (File.Exists(exeMe))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = exeMe,
                        WorkingDirectory = exePath,
                        UseShellExecute = true
                    });
                    _daMoPhanMemMe = true;
                }
            }
            catch { }
        }
        private void TextBox_TraMauMacDinh(object? sender, EventArgs e)
        {
            if (sender is Krypton.Toolkit.KryptonTextBox ktb)
            {
                ktb.StateCommon.Back.Color1 = Color.White;
            }
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter)
            {
                if (ActiveControl is TextBoxBase)
                    return base.ProcessCmdKey(ref msg, keyData);
                krypTon_KhoiPhucTuBanSaoLuu.PerformClick();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
        private void treeView1_AfterSelect(object sender, TreeViewEventArgs e)
        {
            if (e.Node?.Tag == null) return;
            _tepSaoLuuDangChon = e.Node.Tag.ToString();
            label1_TenThuMuc.Visible = true;
            label1_TenThuMuc.Text = $"Tệp đã chọn: {e.Node.Text}";
            if (File.Exists(_tepSaoLuuDangChon))
            {
                FileInfo fi = new FileInfo(_tepSaoLuuDangChon);
                label1_DuongLuongThuMuc.Visible = true;
                label1_DuongLuongThuMuc.Text = $"Dung lượng: {DinhDangDungLuong(fi.Length)} | Định dạng: (*.bak) Tệp mã hóa AES-256(PSCE-v4-SHA Integrity Check)";
            }
        }
        private string DinhDangDungLuong(long bytes)
        {
            double size = bytes;
            if (size >= 1024 * 1024 * 1024) return $"{size / (1024 * 1024 * 1024):0.00} GB";
            if (size >= 1024 * 1024) return $"{size / (1024 * 1024):0.00} MB";
            if (size >= 1024) return $"{size / 1024:0.00} KB";
            return $"{size:0} B";
        }
        private void HienTienTrinh(int value = 0)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => HienTienTrinh(value)));
                return;
            }
            if (value < toolStripProgressBar1_TienTrinh.Minimum) value = toolStripProgressBar1_TienTrinh.Minimum;
            if (value > toolStripProgressBar1_TienTrinh.Maximum) value = toolStripProgressBar1_TienTrinh.Maximum;
            toolStripProgressBar1_TienTrinh.Visible = true;
            toolStripProgressBar1_TienTrinh.Value = value;
            statusStrip1.Refresh();
        }
        private void AnTienTrinh()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(AnTienTrinh));
                return;
            }
            toolStripProgressBar1_TienTrinh.Value = 0;
            toolStripProgressBar1_TienTrinh.Visible = false;
        }
        private void CapNhatTongSoBanSaoLuu()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(CapNhatTongSoBanSaoLuu));
                return;
            }
            try
            {
                string backupDir = Module_KennelServiceCrypto.DuongdanGPSThuMucBansaoluu;
                if (!Directory.Exists(backupDir))
                {
                    toolStripStatusLabel3_TongSoBanSaoLuu.Visible = false;
                    return;
                }
                int count = Module_KennelServiceCrypto.LietKeBanSaoLuu(backupDir).Length;
                if (count <= 0)
                {
                    toolStripStatusLabel3_TongSoBanSaoLuu.Visible = false;
                    toolStripStatusLabel3_TongSoBanSaoLuu.Text = "";
                }
                else
                {
                    toolStripStatusLabel3_TongSoBanSaoLuu.Visible = true;
                    toolStripStatusLabel3_TongSoBanSaoLuu.Text = $"Tổng cộng: {count} bản sao lưu";
                }
            }
            catch
            {
                toolStripStatusLabel3_TongSoBanSaoLuu.Visible = false;
            }
        }
        // Phần mềm mẹ tự thoát ngay sau khi mở dịch vụ này. Chỉ CHỜ nó kết thúc, KHÔNG ép tắt (dùng chung với ServiceBackup).
        private static bool ChoPhanMemMeDong() => Module_KennelServiceCrypto.ChoPhanMemMeDong();
        // Đang khôi phục: chặn đóng cửa sổ / bấm lần 2 (đóng giữa chừng có thể để CSDL ở trạng thái dở dang)
        private bool _dangKhoiPhuc;
        private void InitToolTips()
        {
            if (toolTip1 == null) return;
            toolTip1.IsBalloon = true;
            toolTip1.ToolTipTitle = "Gợi ý thao tác";
            toolTip1.ToolTipIcon = ToolTipIcon.Info;
            SetTip(krypTon_KhoiPhucMacDinhBanXuatXuong, "Khôi phục cơ sở dữ liệu từ bản xuất xưởng");
            SetTip(krypTon_KhoiPhucTuBanSaoLuu, "Khôi phục cơ sở dữ liệu từ bản sao lưu");
        }
        private void SetTip(Control? control, string text)
        {
            if (control != null) toolTip1.SetToolTip(control, text);
        }
        private void toolStripStatusLabel1_Click(object sender, EventArgs e)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("      SERVICE RESTORE SYSTEM");
            sb.AppendLine();
            sb.AppendLine("1. Thông tin phần mềm");
            sb.AppendLine("Tên hệ thống : ServiceRestore");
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
            sb.AppendLine("• Khôi phục CSDL hệ thống");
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
            sb.AppendLine("Tác giả : TrungKien");
            sb.AppendLine("Liên hệ : 0975.2879.73");
            sb.AppendLine();
            sb.AppendLine("6. Ghi chú bảo mật");
            sb.AppendLine("Dữ liệu được mã hóa và đóng gói dưới định dạng .bak");
            sb.AppendLine("Không hỗ trợ giải nén thủ công để đảm bảo an toàn hệ thống.");
            MessageBox.Show(sb.ToString(), "ServiceRestore - System Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        private async void krypTon_KhoiPhucTuBanSaoLuu_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_tepSaoLuuDangChon))
            {
                MessageBox.Show("Vui lòng chọn bản sao lưu!");
                return;
            }
            if (!File.Exists(_tepSaoLuuDangChon))
            {
                MessageBox.Show("Không tìm thấy tệp backup!");
                return;
            }
            if (_dangKhoiPhuc) return;
            string tepChon = _tepSaoLuuDangChon;   // chụp lại: người dùng bấm chọn tệp khác trong lúc chạy cũng không đổi tệp đang khôi phục
            // Phím Enter cũng gọi tới đây => luôn hỏi lại trước khi ghi đè dữ liệu đang dùng
            var xacNhan = MessageBox.Show(
                $"Khôi phục dữ liệu từ bản sao lưu:\n\n{Path.GetFileName(tepChon)}\n\n" +
                "Toàn bộ dữ liệu hiện tại sẽ được thay bằng dữ liệu của bản sao lưu này.\nTiếp tục?",
                "Xác nhận khôi phục", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
            if (xacNhan != DialogResult.OK) return;
            _dangKhoiPhuc = true;
            krypTon_KhoiPhucTuBanSaoLuu.Enabled = false;
            Environment.CurrentDirectory = AppContext.BaseDirectory;
            string database = Module_KennelServiceCrypto.DuongdanGPSThuMucDatabase;
            string tempDatabase = database + "_Temp";
            HienTienTrinh(5);
            try
            {
                DatCoDangXuLy();   // đặt TRƯỚC khi chờ mẹ đóng để không lọt khe thời gian
                bool meDaDong = await Task.Run(ChoPhanMemMeDong);
                if (!meDaDong)
                {
                    GhiLoiKhoiPhuc(tepChon, "Phần mềm chính vẫn đang chạy");
                    MessageBox.Show(
                        "Phần mềm chính (PhanMemThiDua2026) vẫn đang chạy.\nVui lòng đóng phần mềm chính rồi thử lại.",
                        "LỖI HỆ THỐNG", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                if (!await Task.Run(() => Module_KennelServiceCrypto.XoaThuMucTam(tempDatabase)))
                {
                    GhiLoiKhoiPhuc(tepChon, "Không dọn được thư mục tạm của lần khôi phục trước");
                    MessageBox.Show("Không dọn được thư mục tạm của lần khôi phục trước:\n" + tempDatabase +
                        "\n\nVui lòng đóng các chương trình đang mở thư mục này rồi thử lại.", "LỖI IO", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                Directory.CreateDirectory(tempDatabase);
                HienTienTrinh(20);
                bool ok = await Task.Run(() => Module_KennelServiceCrypto.GiaiMaCSDL(tepChon, tempDatabase));
                HienTienTrinh(70);
                if (!ok)
                {
                    string? loi = Module_KennelServiceCrypto.DocVaXoaLoi(tempDatabase, Module_KennelServiceCrypto.TEP_LOI_KHOI_PHUC);
                    await Task.Run(() => Module_KennelServiceCrypto.XoaThuMucTam(tempDatabase));
                    GhiLoiKhoiPhuc(tepChon, loi ?? "Không giải mã được bản sao lưu");
                    MessageBox.Show(loi ??"Không thể giải mã bản sao lưu (sai khóa, tệp hỏng hoặc cấu trúc sai)!",
                        "LỖI GIẢI MÃ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                // Đổi tệp có đường lùi (lỗi giữa chừng -> trả lại dữ liệu cũ), dọn -wal/-shm/-journal cũ, xóa khóa khỏi RAM.
                // Chạy nền: không treo giao diện ("Not Responding") với CSDL lớn.
                string loiHoanDoi = "";
                bool hoanDoiOk = await Task.Run(() => Module_KennelServiceCrypto.HoanDoiAnToan(tempDatabase, database, out loiHoanDoi));
                await Task.Run(() => Module_KennelServiceCrypto.XoaThuMucTam(tempDatabase));   // lỗi dọn tạm KHÔNG làm hỏng kết quả khôi phục
                BoCoDangXuLy();    // CSDL đã ở trạng thái cuối (mới hoặc đã trả lại bản cũ)
                if (!hoanDoiOk)
                {
                    GhiLoiKhoiPhuc(tepChon, loiHoanDoi);
                    MessageBox.Show(loiHoanDoi, "LỖI KHÔI PHỤC", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                HienTienTrinh(100);
                Module_NhatKy.GhiNhatKy("Khôi phục dữ liệu thành công", "Từ bản sao lưu: " + Path.GetFileName(tepChon));   // ghi vào csdl3 vừa khôi phục
                MessageBox.Show("Khôi phục dữ liệu thành công!","Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await Task.Delay(500);
                KhoiChayPhanMemMeCachLy();
                Application.Exit();
            }
            catch (CryptographicException)
            {
                GhiLoiKhoiPhuc(tepChon, "Sai khóa giải mã hoặc tệp sao lưu bị hỏng");
                MessageBox.Show("Sai khóa giải mã hoặc file backup bị hỏng ở mức độ byte!", "LỖI BẢO MẬT", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (UnauthorizedAccessException ex)
            {
                // Đã gỡ bỏ nội dung yêu cầu quyền Admin
                GhiLoiKhoiPhuc(tepChon, "Truy cập bị từ chối: " + ex.Message);
                MessageBox.Show("Truy cập bị từ chối. File có thể đang bị đặt thuộc tính Chỉ đọc (Read-only) hoặc bị ứng dụng khác khóa cứng!\nChi tiết:\n" + ex.Message, "LỖI TRUY CẬP", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (IOException ex)
            {
                GhiLoiKhoiPhuc(tepChon, "Tệp đang bị khóa: " + ex.Message);
                MessageBox.Show("Tệp đang bị khóa. Vui lòng đảm bảo phần mềm mẹ đã đóng hoàn toàn và không mở tệp bằng ứng dụng khác!\nChi tiết:\n" + ex.Message, "LỖI IO", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                GhiLoiKhoiPhuc(tepChon, ex.Message);
                MessageBox.Show(ex.ToString(), "LỖI HỆ THỐNG", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                BoCoDangXuLy();
                _dangKhoiPhuc = false;
                krypTon_KhoiPhucTuBanSaoLuu.Enabled = true;
                AnTienTrinh();
            }
        }
        private static void GhiLoiKhoiPhuc(string tepSaoLuu, string lyDo)
            => Module_NhatKy.GhiNhatKy("Khôi phục dữ liệu thất bại", $"{Path.GetFileName(tepSaoLuu)} - {lyDo}");
        private static void GhiLoiKhoiPhucGoc(string lyDo) => Module_NhatKy.GhiNhatKy("Khôi phục dữ liệu gốc thất bại", lyDo);
        private void krypTon_KhoiPhucMacDinhBanXuatXuong_Click(object? sender, EventArgs e)
        {
            Control? btn = sender as Control;
            XuLyKhoiPhucMacDinh(btn);
        }
        private async void XuLyKhoiPhucMacDinh(Control? btnTarget)
        {
            var rs = MessageBox.Show(
                "Khôi phục toàn bộ cấu trúc dữ liệu từ kho dự phòng gốc?\n\nLưu ý: Thao tác này sẽ ghi đè toàn bộ dữ liệu hiện tại bằng dữ liệu trắng mặc định của phần mềm.",
                "Cảnh báo hệ thống",
                MessageBoxButtons.OKCancel,
                MessageBoxIcon.Warning);
            if (rs != DialogResult.OK) return;
            if (_dangKhoiPhuc) return;
            _dangKhoiPhuc = true;
            try
            {
                DatCoDangXuLy();
                await XuLyKhoiPhucMacDinhCore(btnTarget);
            }
            finally
            {
                BoCoDangXuLy();
                _dangKhoiPhuc = false;
            }
        }
        private async Task XuLyKhoiPhucMacDinhCore(Control? btnTarget)
        {
            if (btnTarget != null) btnTarget.Enabled = false;
            bool killOk = await Task.Run(ChoPhanMemMeDong);
            if (btnTarget != null) btnTarget.Enabled = true;
            if (!killOk)
            {
                GhiLoiKhoiPhucGoc("Phần mềm chính vẫn đang chạy");
                MessageBox.Show(
                    "Phần mềm chính (PhanMemThiDua2026) vẫn đang chạy.\nVui lòng đóng phần mềm chính rồi thử lại.",
                    "LỖI HỆ THỐNG", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Environment.CurrentDirectory = AppContext.BaseDirectory;
            string baseDir = AppContext.BaseDirectory;
            string backupRoot = Path.Combine(baseDir, @"Database Backup\CongCuQuanLyCSDL\CoreDatabaseRepository");
            string dbRoot = Module_KennelServiceCrypto.DuongdanGPSThuMucDatabase;
            // 15/12/2026: kho lõi dùng tên thật có đuôi (BanGoc_*). Phần mềm chính tự đổi tên cũ data1-5 ở lần mở đầu tiên;
            // máy chưa mở bản mới thì vẫn còn tên cũ => đọc tên mới trước, không có thì đọc tên cũ.
            var tenCu = new Dictionary<string, string>
            {
                { "BanGoc_CSDL1.db", "data1" },
                { "BanGoc_CSDL2.db", "data2" },
                { "BanGoc_CSDL3.db", "data3" },
                { "BanGoc_CSDL4.db", "data4" },
                { "BanGoc_CSDLEx.xlsx", "data5" }
            };
            var fileMap = new Dictionary<string, string>
            {
                { "BanGoc_CSDL1.db", "csdl1.db" },
                { "BanGoc_CSDL2.db", "csdl2.db" },
                { "BanGoc_CSDL3.db", "csdl3.db" },
                { "BanGoc_CSDL4.db", "csdl4.db" },
                { "BanGoc_CSDLEx.xlsx", "csdlex.xlsx" }
            };
            string TepNguon(string tenMoi)
            {
                string p = Path.Combine(backupRoot, tenMoi);
                return File.Exists(p) ? p : Path.Combine(backupRoot, tenCu[tenMoi]);
            }
            if (btnTarget != null) btnTarget.Enabled = false;
            HienTienTrinh(5);
            try
            {
                if (!Directory.Exists(backupRoot))
                {
                    GhiLoiKhoiPhucGoc("Không tìm thấy thư mục dự phòng gốc (Database Backup)");
                    MessageBox.Show("Không tìm thấy thư mục dự phòng gốc (Database Backup)!","Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    if (btnTarget != null) btnTarget.Enabled = true;
                    return;
                }
                List<string> missingSourceFiles = new List<string>();
                foreach (var pair in fileMap)
                {
                    string sourceFile = TepNguon(pair.Key);
                    if (!File.Exists(sourceFile) || new FileInfo(sourceFile).Length <= 0)
                    {
                        missingSourceFiles.Add(pair.Key);
                    }
                }
                if (missingSourceFiles.Count > 0)
                {
                    GhiLoiKhoiPhucGoc("Kho dự phòng thiếu hoặc hỏng tệp: " + string.Join(", ", missingSourceFiles));
                    MessageBox.Show("Kho dự phòng bị thiếu hoặc hỏng các tệp:\n\n" + string.Join("\n", missingSourceFiles), "Lỗi dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    if (btnTarget != null) btnTarget.Enabled = true;
                    return;
                }
                if (!Directory.Exists(dbRoot))
                {
                    Directory.CreateDirectory(dbRoot);
                }
                HienTienTrinh(20);
                GC.Collect();
                GC.WaitForPendingFinalizers();
                // Chép bản gốc ra thư mục tạm rồi hoán đổi bằng HoanDoiAnToan (giống khôi phục từ bản sao lưu):
                //  - dời cả -wal/-shm/-journal của CSDL cũ (trước đây để sót: SQLite áp nhật ký cũ lên CSDL gốc => hỏng);
                //  - lỗi giữa chừng thì trả lại toàn bộ dữ liệu cũ (trước đây có thể dừng ở trạng thái nửa cũ nửa mới).
                string tempGoc = dbRoot.TrimEnd('\\', '/') + "_TempGoc";
                string loiHoanDoi = "";
                bool hoanDoiOk = false;
                try
                {
                    await Task.Run(() =>
                    {
                        if (!Module_KennelServiceCrypto.XoaThuMucTam(tempGoc))
                            throw new IOException("Không dọn được thư mục tạm: " + tempGoc);
                        Directory.CreateDirectory(tempGoc);
                        foreach (var pair in fileMap)
                        {
                            string tam = Path.Combine(tempGoc, pair.Value);
                            File.Copy(TepNguon(pair.Key), tam, true);
                            File.SetAttributes(tam, FileAttributes.Normal);
                        }
                    });
                    HienTienTrinh(80);
                    hoanDoiOk = await Task.Run(() =>
                        Module_KennelServiceCrypto.HoanDoiAnToan(tempGoc, dbRoot, out loiHoanDoi));
                }
                finally
                {
                    await Task.Run(() => Module_KennelServiceCrypto.XoaThuMucTam(tempGoc));
                }
                BoCoDangXuLy();
                if (!hoanDoiOk)
                {
                    GhiLoiKhoiPhucGoc(loiHoanDoi);
                    MessageBox.Show(loiHoanDoi, "LỖI KHÔI PHỤC", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    if (btnTarget != null) btnTarget.Enabled = true;
                    return;
                }
                HienTienTrinh(100);
                Module_NhatKy.GhiNhatKy("Khôi phục dữ liệu gốc thành công", "Dữ liệu được thay bằng bản xuất xưởng");
                MessageBox.Show("Quá trình khôi phục dữ liệu gốc đã hoàn tất thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await Task.Delay(500);
                KhoiChayPhanMemMeCachLy();
                Application.Exit();
            }
            catch (UnauthorizedAccessException ex)
            {
                // Đã gỡ bỏ thông báo quyền Admin
                GhiLoiKhoiPhucGoc("Truy cập bị từ chối: " + ex.Message);
                MessageBox.Show("Truy cập bị từ chối. File CSDL có thể đang bị đặt thuộc tính Chỉ đọc (Read-only) hoặc bị ứng dụng khác khóa!\nChi tiết:\n" + ex.Message, "LỖI TRUY CẬP", MessageBoxButtons.OK, MessageBoxIcon.Error);
                CleanupTempFilesMacDinh(dbRoot, fileMap);
                if (btnTarget != null) btnTarget.Enabled = true;
            }
            catch (IOException ex)
            {
                GhiLoiKhoiPhucGoc("Tệp CSDL đang bị khóa: " + ex.Message);
                MessageBox.Show("Tệp CSDL đang bị khóa nặng. Vui lòng đảm bảo phần mềm mẹ đã tắt hoàn toàn!\nChi tiết:\n" + ex.Message, "LỖI IO", MessageBoxButtons.OK, MessageBoxIcon.Error);
                CleanupTempFilesMacDinh(dbRoot, fileMap);
                if (btnTarget != null) btnTarget.Enabled = true;
            }
            catch (Exception ex)
            {
                GhiLoiKhoiPhucGoc(ex.Message);
                MessageBox.Show($"Lỗi hệ thống trong quá trình khôi phục: {ex.Message}", "LỖI HỆ THỐNG", MessageBoxButtons.OK, MessageBoxIcon.Error);
                CleanupTempFilesMacDinh(dbRoot, fileMap);
                if (btnTarget != null) btnTarget.Enabled = true;
            }
            finally
            {
                AnTienTrinh();
            }
        }
        private void CleanupTempFilesMacDinh(string targetDir, Dictionary<string, string> map)
        {
            try
            {
                foreach (var val in map.Values)
                {
                    string tmp = Path.Combine(targetDir, val + ".tmp");
                    if (File.Exists(tmp))
                    {
                        File.SetAttributes(tmp, FileAttributes.Normal);
                        File.Delete(tmp);
                    }
                }
            }
            catch { }
        }
    }
}
//using System;
//using System.Diagnostics;
//using System.Drawing;
//using System.IO;
//using System.Linq;
//using System.Net;
//using System.Security.Cryptography;
//using System.Text;
//using System.Threading.Tasks;
//using System.Windows.Forms;
//using static System.Windows.Forms.VisualStyles.VisualStyleElement;
//namespace ServiceRestore
//{
//    public partial class Form1_KhoiPhuc : Form
//    {
//        // === CẤU HÌNH HỆ THỐNG ===
//        private readonly string exePath = AppContext.BaseDirectory;
//        // Thêm vào vùng khai báo biến toàn cục
//        private TreeNode? _lastNodeOver;
//        // === CẤU HÌNH TỆP TIN ===
//        private readonly string _prefix = "Backup_";
//        private readonly string _extension = Module_KennelServiceCrypto.DuoiTepSaoLuu;
//        // === TRẠNG THÁI ===
//        private bool _daMoPhanMemMe = false;
//        private bool _daLoad = false;
//        private string? _tepSaoLuuDangChon; // Đã đổi tên từ _thuMucDangChon
//        private string? _btnText;
//        private bool _btnEnabled;
//        private Color _btnBackColorGoc;
//        private Color _btnForeColor;
//        public Form1_KhoiPhuc()
//        {
//            InitializeComponent();
//            this.StartPosition = FormStartPosition.CenterScreen;
//            this.Size = new Size(1280, 720);
//            this.MinimumSize = new Size(1280, 720);
//            this.FormBorderStyle = FormBorderStyle.Sizable;
//            this.Load += Form1_KhoiPhuc_Load;
//            this.FormClosing += Form1_KhoiPhuc_FormClosing;
//            // THÊM DÒNG NÀY ĐỂ GẮN SỰ KIỆN:
//            this.treeView1.MouseMove += new MouseEventHandler(treeView1_MouseMove);
//        }
//        private void Form1_KhoiPhuc_Load(object? sender, EventArgs e)
//        {
//            if (_daLoad) return;
//            _daLoad = true;
//            try
//            {
//                this.SuspendLayout();
//                statusStrip1.SuspendLayout();
//                // Progress init
//                toolStripProgressBar1_TienTrinh.Minimum = 0;
//                toolStripProgressBar1_TienTrinh.Maximum = 100;
//                toolStripProgressBar1_TienTrinh.Value = 0;
//                toolStripProgressBar1_TienTrinh.Visible = false;
//                // Status text
//                toolStripStatusLabel1.Text = "TrungKien | Version 11 - Updated 30/5/2026";
//                toolStripStatusLabel1.Alignment = ToolStripItemAlignment.Left;
//                toolStripStatusLabel1.Spring = true;
//                // IMPORTANT: set alignment ONCE
//                toolStripStatusLabel3_TongSoBanSaoLuu.Alignment = ToolStripItemAlignment.Right;
//                SetThongTinThuMucVisible(false);
//                TaiCayThuMuc();
//                InitToolTips();
//                // 🔥 CHỈ GỌI 1 LẦN SAU KHI LOAD XONG UI
//                this.BeginInvoke(new Action(() =>
//                {
//                    CapNhatTongSoBanSaoLuu();
//                }));
//            }
//            finally
//            {
//                statusStrip1.ResumeLayout();
//                this.ResumeLayout();
//            }
//            // KHÓA kéo giãn + overflow
//            statusStrip1.SizingGrip = false;
//            statusStrip1.GripStyle = ToolStripGripStyle.Hidden;
//            statusStrip1.CanOverflow = false;
//            statusStrip1.LayoutStyle = ToolStripLayoutStyle.HorizontalStackWithOverflow;
//            EpDongPhanMemMe();
//        }
//        private void SetThongTinThuMucVisible(bool visible)
//        {
//            label1_TenThuMuc.Visible = visible;
//            label1_DuongLuongThuMuc.Visible = visible;
//        }
//        private string _lastNodeOverPath = "";
//        private void treeView1_MouseMove(object sender, MouseEventArgs e)
//        {
//            TreeNode? node = treeView1.GetNodeAt(e.Location);
//            // Kiểm tra nếu node thay đổi thì mới cập nhật tooltip để tránh giật lag
//            if (node != _lastNodeOver)
//            {
//                _lastNodeOver = node;
//                if (node != null && node.Tag is string path && File.Exists(path))
//                {
//                    FileInfo fi = new FileInfo(path);
//                    // Dùng DinhDangDungLuong (hàm đã có) thay cho FormatSize
//                    string info = $"Loại tệp: Mã hóa\n" +
//                                  $"Thuật toán: PMTD Secure Container\n" +
//                                  $"Encryption v4 (PSCE-v4)\n" +
//                                  $"Dung lượng: {DinhDangDungLuong(fi.Length)}\n" +
//                                  $"Ngày tạo: {fi.CreationTime:dd/MM/yyyy HH:mm}\n" +
//                                  $"Dành cho: PhanMemThiDua2026.exe\n" +
//                                  $"Admin: TrungKien (0975.2879.73)";
//                    toolTip1.SetToolTip(treeView1, info);
//                }
//                else
//                {
//                    toolTip1.SetToolTip(treeView1, null);
//                }
//            }
//        }
//        private void TaiCayThuMuc()
//        {
//            treeView1.BeginUpdate();
//            treeView1.Nodes.Clear();
//            if (!Directory.Exists(Module_KennelServiceCrypto.DuongdanGPSThuMucDatabase)) Directory.CreateDirectory(Module_KennelServiceCrypto.DuongdanGPSThuMucDatabase);
//            // Lấy danh sách tệp .pmtd
//            var files = Module_KennelServiceCrypto.LietKeBanSaoLuu(Module_KennelServiceCrypto.DuongdanGPSThuMucBansaoluu)
//                .Select(f => new FileInfo(f))
//                .OrderByDescending(f => f.CreationTime)
//                .ToList();
//            // Duyệt danh sách và thêm số thứ tự vào Node Text
//            for (int i = 0; i < files.Count; i++)
//            {
//                var file = files[i];
//                // Định dạng hiển thị: 1. Backup_...
//                string displayText = $"{i + 1}. {file.Name}";
//                TreeNode node = new TreeNode(displayText)
//                {
//                    Tag = file.FullName // Tag vẫn lưu đường dẫn file gốc để xử lý
//                };
//                treeView1.Nodes.Add(node);
//            }
//            treeView1.EndUpdate();
//            toolStripStatusLabel3_TongSoBanSaoLuu.Text = $"Tổng cộng: {files.Count} bản sao lưu";
//        }
//        private void Form1_KhoiPhuc_FormClosing(object? sender, FormClosingEventArgs e)
//        {
//            if (_daMoPhanMemMe) return;
//            KhoiChayPhanMemMeCachLy();
//        }
//        private void KhoiChayPhanMemMeCachLy()
//        {
//            try
//            {
//                string exeMe = Path.Combine(exePath, "PhanMemThiDua2026.exe");
//                if (File.Exists(exeMe))
//                {
//                    Process.Start(new ProcessStartInfo
//                    {
//                        FileName = exeMe,
//                        WorkingDirectory = exePath,
//                        UseShellExecute = true
//                    });
//                    _daMoPhanMemMe = true;
//                }
//            }
//            catch { }
//        }
//        private void TextBox_TraMauMacDinh(object? sender, EventArgs e)
//        {
//            if (sender is Krypton.Toolkit.KryptonTextBox ktb)
//            {
//                ktb.StateCommon.Back.Color1 = Color.White;
//            }
//        }
//        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
//        {
//            if (keyData == Keys.Enter)
//            {
//                // tránh TextBox nhập liệu
//                if (ActiveControl is TextBoxBase)
//                    return base.ProcessCmdKey(ref msg, keyData);
//                krypTon_KhoiPhucTuBanSaoLuu.PerformClick();
//                return true;
//            }
//            return base.ProcessCmdKey(ref msg, keyData);
//        }
//        private async void treeView1_AfterSelect(object sender, TreeViewEventArgs e)
//        {
//            if (e.Node?.Tag == null) return;
//            _tepSaoLuuDangChon = e.Node.Tag.ToString();
//            label1_TenThuMuc.Visible = true;
//            label1_TenThuMuc.Text = $"Tệp đã chọn: {e.Node.Text}";
//            if (File.Exists(_tepSaoLuuDangChon))
//            {
//                FileInfo fi = new FileInfo(_tepSaoLuuDangChon);
//                label1_DuongLuongThuMuc.Visible = true;
//                label1_DuongLuongThuMuc.Text = $"Dung lượng: {DinhDangDungLuong(fi.Length)} | Định dạng: (*.bak) Tệp mã hóa AES-256(PSCE-v4-SHA Integrity Check)";
//            }
//        }
//        // Hàm bổ trợ tháo khóa đĩa cứng gỡ cài đặt an toàn
//        private string DinhDangDungLuong(long bytes)
//        {
//            double size = bytes;
//            if (size >= 1024 * 1024 * 1024)
//            {
//                return $"{size / (1024 * 1024 * 1024):0.00} GB";
//            }
//            if (size >= 1024 * 1024)
//            {
//                return $"{size / (1024 * 1024):0.00} MB";
//            }
//            if (size >= 1024)
//            {
//                return $"{size / 1024:0.00} KB";
//            }
//            return $"{size:0} B";
//        }
//        private void HienTienTrinh(int value = 0)
//        {
//            if (InvokeRequired)
//            {
//                //Invoke(new Action(() => HienTienTrinh(value)));
//                BeginInvoke(new Action(() => HienTienTrinh(value)));
//                return;
//            }
//            if (value < toolStripProgressBar1_TienTrinh.Minimum)
//                value = toolStripProgressBar1_TienTrinh.Minimum;
//            if (value > toolStripProgressBar1_TienTrinh.Maximum)
//                value = toolStripProgressBar1_TienTrinh.Maximum;
//            toolStripProgressBar1_TienTrinh.Visible = true;
//            toolStripProgressBar1_TienTrinh.Value = value;
//            statusStrip1.Refresh();
//        }
//        private void AnTienTrinh()
//        {
//            if (InvokeRequired)
//            {
//                BeginInvoke(new Action(AnTienTrinh));
//                return;
//            }
//            toolStripProgressBar1_TienTrinh.Value = 0;
//            toolStripProgressBar1_TienTrinh.Visible = false;
//        }
//        private void CapNhatTongSoBanSaoLuu()
//        {
//            // Đảm bảo cập nhật giao diện an toàn nếu gọi từ thread khác
//            if (InvokeRequired)
//            {
//                BeginInvoke(new Action(CapNhatTongSoBanSaoLuu));
//                return;
//            }
//            try
//            {
//                // Sử dụng đường dẫn thư mục Bansaoluu (đúng vị trí lưu file)
//                string backupDir = Module_KennelServiceCrypto.DuongdanGPSThuMucBansaoluu;
//                if (!Directory.Exists(backupDir))
//                {
//                    toolStripStatusLabel3_TongSoBanSaoLuu.Visible = false;
//                    return;
//                }
//                // Đếm chính xác số tệp có đuôi .pmtd (dùng _prefix và _extension đã khai báo)
//                int count = Module_KennelServiceCrypto.LietKeBanSaoLuu(backupDir).Length;
//                if (count <= 0)
//                {
//                    toolStripStatusLabel3_TongSoBanSaoLuu.Visible = false;
//                    toolStripStatusLabel3_TongSoBanSaoLuu.Text = "";
//                }
//                else
//                {
//                    toolStripStatusLabel3_TongSoBanSaoLuu.Visible = true;
//                    toolStripStatusLabel3_TongSoBanSaoLuu.Text = $"Tổng cộng: {count} bản sao lưu";
//                }
//            }
//            catch
//            {
//                // Nếu có lỗi truy cập ổ đĩa, ẩn thông báo đi cho an toàn
//                toolStripStatusLabel3_TongSoBanSaoLuu.Visible = false;
//            }
//        }
//        private bool EpDongPhanMemMe()
//        {
//            try
//            {
//                // Tìm tất cả các tiến trình có tên là "PhanMemThiDua2026" (không kèm đuôi .exe)
//                Process[] processes = Process.GetProcessesByName("PhanMemThiDua2026");
//                if (processes.Length == 0)
//                    return true; // Không có tiến trình nào đang chạy ngầm, an toàn!
//                foreach (Process p in processes)
//                {
//                    try
//                    {
//                        p.Kill(); // Ép đóng ngay lập tức
//                        p.WaitForExit(3000); // Chờ tối đa 3 giây để Windows giải phóng tài nguyên
//                    }
//                    catch { }
//                }
//                // Kiểm tra lại một lần nữa cho chắc chắn
//                Process[] checkAgain = Process.GetProcessesByName("PhanMemThiDua2026");
//                return checkAgain.Length == 0;
//            }
//            catch (Exception ex)
//            {
//                Debug.WriteLine("Lỗi ép đóng tiến trình mẹ: " + ex.Message);
//                return false;
//            }
//        }
//        private void InitToolTips()
//        {
//            if (toolTip1 == null) return;
//            toolTip1.IsBalloon = true;
//            toolTip1.ToolTipTitle = "Gợi ý thao tác";
//            toolTip1.ToolTipIcon = ToolTipIcon.Info;
//            SetTip(krypTon_KhoiPhucMacDinhBanXuatXuong, "Khôi phục cơ sở dữ liệu từ bản xuất xưởng");
//            SetTip(krypTon_KhoiPhucTuBanSaoLuu, "Khôi phục cơ sở dữ liệu từ bản sao lưu");
//        }
//        private void SetTip(Control? control, string text)
//        {
//            if (control != null) toolTip1.SetToolTip(control, text);
//        }
//        private void toolStripStatusLabel1_Click(object sender, EventArgs e)
//        {
//            var sb = new System.Text.StringBuilder();
//            sb.AppendLine("      SERVICE RESTORE SYSTEM");
//            sb.AppendLine();
//            sb.AppendLine("1. Thông tin phần mềm");
//            sb.AppendLine("Tên hệ thống : ServiceRestore");
//            sb.AppendLine("Phiên bản    : v11.0 (30/05/2026)");
//            sb.AppendLine("Mục đích     : Dịch vụ sao lưu & phục hồi dữ liệu");
//            sb.AppendLine("Hệ thống     : Phần mềm thi đua 2026");
//            sb.AppendLine();
//            sb.AppendLine("2. Kiến trúc và công nghệ");
//            sb.AppendLine("• Container Engine : PMTD Secure Container v4");
//            sb.AppendLine("• Mã hóa dữ liệu    : AES-256 (PSCE-v4)");
//            sb.AppendLine("• Băm kiểm tra      : SHA Integrity Check");
//            sb.AppendLine("• Định dạng lưu trữ : .bak Secure Archive");
//            sb.AppendLine();
//            sb.AppendLine("3. Chức năng chính");
//            sb.AppendLine("• Khôi phục CSDL hệ thống");
//            sb.AppendLine("• Quản lý danh sách backup");
//            sb.AppendLine("• Xóa / phục hồi dữ liệu an toàn");
//            sb.AppendLine("• Kiểm tra toàn vẹn dữ liệu sau đóng gói");
//            sb.AppendLine();
//            sb.AppendLine("4. Thông tin kỹ thuật");
//            sb.AppendLine("• Tối ưu hiệu năng TreeView (Double Buffering)");
//            sb.AppendLine("• Giảm flicker UI khi xử lý file lớn");
//            sb.AppendLine("• Kiểm soát trạng thái xử lý an toàn thread UI");
//            sb.AppendLine();
//            sb.AppendLine("5. Liên hệ hỗ trợ");
//            sb.AppendLine("Tác giả : TrungKien");
//            sb.AppendLine("liên hệ : 0975.2879.73");
//            sb.AppendLine();
//            sb.AppendLine("6. Ghi chú bảo mật");
//            sb.AppendLine("Dữ liệu được mã hóa và đóng gói dưới định dạng .bak");
//            sb.AppendLine("Không hỗ trợ giải nén thủ công để đảm bảo an toàn hệ thống.");
//            MessageBox.Show(
//                sb.ToString(),
//                "ServiceRestore - System Information",
//                MessageBoxButtons.OK,
//                MessageBoxIcon.Information
//            );
//        }
//        private async void krypTon_KhoiPhucTuBanSaoLuu_Click(object sender, EventArgs e)
//        {
//            if (string.IsNullOrWhiteSpace(_tepSaoLuuDangChon))
//            {
//                MessageBox.Show("Vui lòng chọn bản sao lưu!");
//                return;
//            }
//            if (!File.Exists(_tepSaoLuuDangChon))
//            {
//                MessageBox.Show("Không tìm thấy tệp backup!");
//                return;
//            }
//            // =====================================================
//            // 🔥 CHỐT CHẶN CHỦ ĐỘNG: ÉP ĐÓNG PHẦN MỀM MẸ ĐANG CHẠY NGẦM
//            // =====================================================
//            bool killOk = false;
//            await Task.Run(() => { killOk = ChoPhanMemMeDong(); });
//            if (!killOk)
//            {
//                MessageBox.Show(
//                    "Phần mềm chính (PhanMemThiDua2026) vẫn đang chạy.\nVui lòng đóng phần mềm chính rồi thử lại.",
//                    "LỖI HỆ THỐNG", MessageBoxButtons.OK, MessageBoxIcon.Error);
//                krypTon_KhoiPhucTuBanSaoLuu.Enabled = true;
//                AnTienTrinh();
//                return;
//            }
//            // Sau khi đã dọn sạch tiến trình mẹ, bẻ lại Current Directory an toàn
//            Environment.CurrentDirectory = AppContext.BaseDirectory;
//            string database = Module_KennelServiceCrypto.DuongdanGPSThuMucDatabase;
//            string tempDatabase = database + "_Temp";
//            krypTon_KhoiPhucTuBanSaoLuu.Enabled = false;
//            HienTienTrinh(5);
//            try
//            {
//                // Xóa rác Temp (nếu có từ lần fail trước)
//                if (Directory.Exists(tempDatabase))
//                    Directory.Delete(tempDatabase, true);
//                Directory.CreateDirectory(tempDatabase);
//                HienTienTrinh(20);
//                bool ok = false;
//                // =====================================================
//                // 1. GIẢI MÃ VÀO THƯ MỤC TẠM (TRÁNH CHẠM VÀO DB THẬT)
//                // =====================================================
//                await Task.Run(() =>
//                {
//                    ok = Module_KennelServiceCrypto.GiaiMaCSDL(_tepSaoLuuDangChon, tempDatabase);
//                });
//                HienTienTrinh(80);
//                if (!ok)
//                {
//                    string log = Path.Combine(tempDatabase, "restore_error.txt");
//                    if (File.Exists(log))
//                        MessageBox.Show(File.ReadAllText(log), "RESTORE ERROR");
//                    else
//                        MessageBox.Show("Không thể giải mã backup (Sai khóa, file hỏng, hoặc cấu trúc sai)!");
//                    if (Directory.Exists(tempDatabase)) Directory.Delete(tempDatabase, true);
//                    return;
//                }
//                // =====================================================
//                // 2. VERIFY SỐ LƯỢNG VÀ KÍCH THƯỚC FILE TRONG TEMP
//                // =====================================================
//                string[] requiredFiles = { "csdl1.db", "csdl2.db", "csdl3.db", "csdl4.db", "csdlex.xlsx" };
//                List<string> missing = new List<string>();
//                foreach (string file in requiredFiles)
//                {
//                    string path = Path.Combine(tempDatabase, file);
//                    if (!File.Exists(path) || new FileInfo(path).Length <= 0)
//                    {
//                        missing.Add(file);
//                    }
//                }
//                if (missing.Count > 0)
//                {
//                    MessageBox.Show("Thiếu hoặc lỗi file sau khi restore:\n\n" + string.Join("\n", missing), "RESTORE ERROR");
//                    if (Directory.Exists(tempDatabase)) Directory.Delete(tempDatabase, true);
//                    return;
//                }
//                // =====================================================
//                // 3. HOÁN ĐỔI TỪNG TỆP TIN (FILE-LEVEL ATOMIC SWAP)
//                // Khắc phục triệt để lỗi Access Denied cấp thư mục
//                // Không làm mất thư mục Bansaoluu
//                // =====================================================
//                foreach (string file in requiredFiles)
//                {
//                    string targetPath = Path.Combine(database, file);
//                    string tempPath = Path.Combine(tempDatabase, file);
//                    // Xóa file cũ (Chỉ xóa file, không xóa Folder)
//                    if (File.Exists(targetPath))
//                    {
//                        File.Delete(targetPath);
//                    }
//                    // Di chuyển file từ Temp sang Database thật
//                    File.Move(tempPath, targetPath);
//                }
//                // Thành công, dọn dẹp thư mục Temp
//                if (Directory.Exists(tempDatabase))
//                    Directory.Delete(tempDatabase, true);
//                HienTienTrinh(100);
//                MessageBox.Show("Khôi phục dữ liệu thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
//                await Task.Delay(500);
//                KhoiChayPhanMemMeCachLy();
//                Application.Exit();
//            }
//            catch (CryptographicException)
//            {
//                MessageBox.Show("Sai khóa giải mã hoặc file backup bị hỏng ở mức độ byte!", "SECURITY ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
//            }
//            catch (UnauthorizedAccessException ex)
//            {
//                MessageBox.Show("Không có quyền ghi/xóa tệp CSDL. Hãy chạy phần mềm bằng quyền Administrator (Run as Admin)!\nChi tiết:\n" + ex.Message, "PERMISSION ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
//            }
//            catch (IOException ex)
//            {
//                MessageBox.Show("Tệp đang bị khóa. Vui lòng đảm bảo phần mềm đã ngắt mọi kết nối đến Database!\nChi tiết:\n" + ex.Message, "IO ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
//            }
//            catch (Exception ex)
//            {
//                MessageBox.Show(ex.ToString(), "SYSTEM ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
//            }
//            finally
//            {
//                krypTon_KhoiPhucTuBanSaoLuu.Enabled = true;
//                AnTienTrinh();
//            }
//        }
//        private void krypTon_KhoiPhucMacDinhBanXuatXuong_Click(object? sender, EventArgs e)
//        {
//            XuLyKhoiPhucMacDinh();
//        }
//        private async void XuLyKhoiPhucMacDinh()
//        {
//            var rs = MessageBox.Show(
//                "Khôi phục toàn bộ cấu trúc dữ liệu từ kho dự phòng gốc?\n\nLưu ý: Thao tác này sẽ ghi đè toàn bộ dữ liệu hiện tại bằng dữ liệu trắng mặc định của phần mềm.",
//                "Cảnh báo hệ thống",
//                MessageBoxButtons.OKCancel,
//                MessageBoxIcon.Warning);
//            if (rs != DialogResult.OK) return;
//            // Reset thư mục làm việc để chống Directory Lock
//            Environment.CurrentDirectory = AppContext.BaseDirectory;
//            // =====================================================
//            // PATH & MAP (ĐÃ SỬA LẠI ĐÚNG ĐÍCH ĐẾN)
//            // =====================================================
//            string baseDir = AppContext.BaseDirectory;
//            // Nơi chứa các file data1... data5 gốc
//            string backupRoot = Path.Combine(baseDir, @"Database Backup\CongCuQuanLyCSDL\CoreDatabaseRepository");
//            // Đích đến phải là thư mục Database bên ngoài (dùng luôn biến bạn đã khai báo ở Module trước)
//            string dbRoot = Module_KennelServiceCrypto.DuongdanGPSThuMucDatabase;
//            // (Hoặc: Path.Combine(baseDir, "Database");)
//            var fileMap = new Dictionary<string, string>
//        {
//            { "data1", "csdl1.db" },
//            { "data2", "csdl2.db" },
//            { "data3", "csdl3.db" },
//            { "data4", "csdl4.db" },
//            { "data5", "csdlex.xlsx" }
//        };
//            HienTienTrinh(5);
//            try
//            {
//                // =====================================================
//                // 1. KIỂM TRA THƯ MỤC VÀ TỆP NGUỒN
//                // =====================================================
//                if (!Directory.Exists(backupRoot))
//                {
//                    MessageBox.Show("Không tìm thấy thư mục dự phòng gốc (Database Backup)!", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
//                    return;
//                }
//                List<string> missingSourceFiles = new List<string>();
//                foreach (var pair in fileMap)
//                {
//                    string sourceFile = Path.Combine(backupRoot, pair.Key);
//                    if (!File.Exists(sourceFile) || new FileInfo(sourceFile).Length <= 0)
//                    {
//                        missingSourceFiles.Add(pair.Key);
//                    }
//                }
//                if (missingSourceFiles.Count > 0)
//                {
//                    MessageBox.Show("Kho dự phòng bị thiếu hoặc hỏng các tệp:\n\n" + string.Join("\n", missingSourceFiles), "Lỗi dữ liệu nguồn", MessageBoxButtons.OK, MessageBoxIcon.Error);
//                    return;
//                }
//                // =====================================================
//                // 2. CHUẨN BỊ THƯ MỤC ĐÍCH
//                // =====================================================
//                if (!Directory.Exists(dbRoot))
//                {
//                    Directory.CreateDirectory(dbRoot);
//                }
//                HienTienTrinh(20);
//                // Đảm bảo ngắt các kết nối hoặc tham chiếu rác đang khóa file
//                GC.Collect();
//                GC.WaitForPendingFinalizers();
//                // =====================================================
//                // 3. COPY SANG TỆP TẠM Ở THƯ MỤC ĐÍCH (Thư mục Database gốc)
//                // =====================================================
//                await Task.Run(() =>
//                {
//                    foreach (var pair in fileMap)
//                    {
//                        string sourcePath = Path.Combine(backupRoot, pair.Key);
//                        string tempTarget = Path.Combine(dbRoot, pair.Value + ".tmp");
//                        File.Copy(sourcePath, tempTarget, true);
//                    }
//                });
//                HienTienTrinh(80);
//                // =====================================================
//                // 4. HOÁN ĐỔI TỆP TIN CHÍNH THỨC (FILE-LEVEL ATOMIC SWAP)
//                // =====================================================
//                foreach (var pair in fileMap)
//                {
//                    string finalTarget = Path.Combine(dbRoot, pair.Value);
//                    string tempTarget = Path.Combine(dbRoot, pair.Value + ".tmp");
//                    if (File.Exists(finalTarget))
//                    {
//                        File.Delete(finalTarget);
//                    }
//                    File.Move(tempTarget, finalTarget);
//                }
//                HienTienTrinh(100);
//                MessageBox.Show(
//                    "Quá trình khôi phục dữ liệu gốc đã hoàn tất thành công!",
//                    "Thông báo hệ thống",
//                    MessageBoxButtons.OK,
//                    MessageBoxIcon.Information);
//                await Task.Delay(500);
//                KhoiChayPhanMemMeCachLy();
//                Application.Exit();
//            }
//            catch (UnauthorizedAccessException ex)
//            {
//                MessageBox.Show("Không có quyền ghi tệp. Hãy chạy phần mềm bằng quyền Administrator (Run as Admin)!\nChi tiết:\n" + ex.Message, "PERMISSION ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
//                CleanupTempFilesMacDinh(dbRoot, fileMap);
//            }
//            catch (IOException ex)
//            {
//                MessageBox.Show("Tệp CSDL đang bị khóa. Vui lòng đảm bảo phần mềm đã ngắt mọi kết nối đến Database trước khi khôi phục!\nChi tiết:\n" + ex.Message, "IO ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
//                CleanupTempFilesMacDinh(dbRoot, fileMap);
//            }
//            catch (Exception ex)
//            {
//                MessageBox.Show($"Lỗi hệ thống trong quá trình khôi phục: {ex.Message}", "SYSTEM ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
//                CleanupTempFilesMacDinh(dbRoot, fileMap);
//            }
//            finally
//            {
//                AnTienTrinh();
//            }
//        }
//        // Hàm phụ trợ dùng để dọn rác tệp tạm nếu có lỗi xảy ra giữa chừng
//        private void CleanupTempFilesMacDinh(string targetDir, Dictionary<string, string> map)
//        {
//            try
//            {
//                foreach (var val in map.Values)
//                {
//                    string tmp = Path.Combine(targetDir, val + ".tmp");
//                    if (File.Exists(tmp)) File.Delete(tmp);
//                }
//            }
//            catch { }
//        }
//    }
//}