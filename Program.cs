using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
// DllImport tới DLL không phải KnownDLL (uxtheme, dwmapi, rstrtmgr, mssign32...) chỉ tìm trong System32, không tìm cạnh exe
// (chống đặt DLL giả cạnh exe / trong thư mục tạm). Giống phần mềm thi đua.
[assembly: System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]
namespace ServiceData
{
    /// <summary>Chế độ làm việc do phần mềm mẹ chọn bằng tham số dòng lệnh.</summary>
    internal enum CheDoDichVu { KhongRo, SaoLuu, KhoiPhuc }

    internal static class Program
    {
        // Một dịch vụ duy nhất: sao lưu và khôi phục cùng ghi/đọc CSDL nên không bao giờ được chạy song song
        private const string MutexName = "PHANMEMTHIDUA_DATASERVICE_SINGLE_INSTANCE";
        private const string MsgMutexName = "PHANMEMTHIDUA_DATASERVICE_ALREADY_RUNNING_MSG";
        private const string TenPhanMemMe = "PhanMemThiDua2026.exe";
        internal const string ThamSoSaoLuu = "--sao-luu";
        internal const string ThamSoKhoiPhuc = "--khoi-phuc";

        [STAThread]
        static void Main(string[] args)
        {
            // Bộ nạp e_sqlite3.dll dự phòng (khớp mã băm) phải đăng ký trước mọi lần dùng SQLite
            Module_NhatKy.DangKyNapSqliteDuPhong();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // BƯỚC 0: phần mềm mẹ gọi dịch vụ nào thì giao diện dịch vụ đó hiện lên
            CheDoDichVu cheDo = DocCheDo(args);
            if (cheDo == CheDoDichVu.KhongRo)
            {
                Module_HopThoaiBaoMat.Hien("Thông báo bảo mật", "Truy cập bị từ chối!",
                    "Chưa biết cần mở chức năng nào (Sao lưu hay Khôi phục).",
                    "Vui lòng khởi động chức năng Sao lưu hoặc Khôi phục (trong Trang Cài đặt) từ phần mềm chính PhanMemThiDua2026.");
                return;
            }
            string tenChucNang = cheDo == CheDoDichVu.SaoLuu ? "Sao lưu" : "Khôi phục";
            // Môi trường phát triển (chạy từ ...\bin\Debug\... hoặc ...\bin\Release\...): mở thẳng được, không cần mẹ
            string thuMucChay = AppContext.BaseDirectory;
            bool laMoiTruongPhatTrien =
                thuMucChay.Contains(@"\bin\", StringComparison.OrdinalIgnoreCase) &&
                (thuMucChay.Contains(@"\Debug\", StringComparison.OrdinalIgnoreCase) ||
                 thuMucChay.Contains(@"\Release\", StringComparison.OrdinalIgnoreCase));
            // BƯỚC 1: phải nằm cạnh phần mềm mẹ (bỏ qua khi đang phát triển)
            string duongDanMe = Path.Combine(AppContext.BaseDirectory, TenPhanMemMe);
            if (!laMoiTruongPhatTrien && !File.Exists(duongDanMe))
            {
                Module_HopThoaiBaoMat.Hien("Lỗi hệ thống", "Không tìm thấy phần mềm chính",
                    TenPhanMemMe,
                    "Dịch vụ này chỉ được phép chạy khi phần mềm chính tồn tại cùng thư mục.");
                return;
            }
            // BƯỚC 2: nhận khóa do phần mềm mẹ trao qua stdin (thay cho giấy phép + khóa cứng).
            // Chạy tay không qua mẹ -> không có khóa -> bị từ chối (trừ môi trường phát triển, xem bên dưới).
            string loiKhoa = "Chưa nhận được khóa từ phần mềm mẹ.";
            bool coKhoa = Console.IsInputRedirected && Module_NhanKhoa.Nhan(out loiKhoa);
            if (!coKhoa)
            {
                if (laMoiTruongPhatTrien)
                {
                    // Đang phát triển: luôn mở được giao diện, không cần mẹ.
                    // Build Debug: dùng khóa thử nghiệm để sao lưu/khôi phục chạy được ngay.
                    // Build Release: giao diện mở nhưng thao tác mã hóa báo "chưa nhận được khóa" (hãy chạy qua phần mềm mẹ).
                    Debug.WriteLine("[DEV] Không có khóa từ mẹ: " + loiKhoa);
                    NapKhoaPhatTrien();
                }
                else
                {
                    Module_HopThoaiBaoMat.Hien("Thông báo bảo mật", "Truy cập bị từ chối!", loiKhoa,
                        $"Vui lòng khởi động chức năng {tenChucNang} (trong Trang Cài đặt) từ phần mềm chính PhanMemThiDua2026.");
                    return;
                }
            }
            try
            {
                // BƯỚC 3: chống chạy trùng
                using Mutex instanceMutex = new Mutex(true, MutexName, out bool createdNew);
                if (!createdNew)
                {
                    BringRunningInstanceToFront();
                    using (new Mutex(true, MsgMutexName, out bool showMsg))
                    {
                        if (showMsg)
                            MessageBox.Show("Phần mềm sao lưu / khôi phục dữ liệu đang hoạt động.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    return;
                }
                // BƯỚC 4: chạy giao diện đúng chế độ
                try
                {
                    if (cheDo == CheDoDichVu.SaoLuu) Application.Run(new Form1_Saoluu());
                    else Application.Run(new Form1_KhoiPhuc());
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[{(cheDo == CheDoDichVu.SaoLuu ? "BACKUP" : "RESTORE")}_APP_CRASH] {ex.Message}");
                    // Bản phát hành: phần mềm chính đã tự đóng khi mở dịch vụ => phải báo, không lặng lẽ biến mất
                    MessageBox.Show($"Chức năng {tenChucNang} gặp lỗi và phải đóng:\n\n{ex.Message}\n\n" +
                        "Hãy mở lại phần mềm chính PhanMemThiDua2026 và thử lại.",
                        "Lỗi hệ thống", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                // Dùng xong là xóa: ghi đè 0 lên khóa trong RAM (dù thoát bình thường hay lỗi)
                Module_NhanKhoa.Xoa();
            }
        }

        /// <summary>Đúng 1 trong 2 tham số mới hợp lệ; thiếu hoặc cả hai cùng lúc => không rõ chế độ.</summary>
        private static CheDoDichVu DocCheDo(string[] args)
        {
            bool saoLuu = args.Any(a => string.Equals(a, ThamSoSaoLuu, StringComparison.OrdinalIgnoreCase));
            bool khoiPhuc = args.Any(a => string.Equals(a, ThamSoKhoiPhuc, StringComparison.OrdinalIgnoreCase));
            if (saoLuu == khoiPhuc) return CheDoDichVu.KhongRo;
            return saoLuu ? CheDoDichVu.SaoLuu : CheDoDichVu.KhoiPhuc;
        }

        /// <summary>
        /// CHỈ build Debug: nạp khóa thử nghiệm (không phải khóa thật) để chạy thử trong Visual Studio.
        /// Bản Release không chứa khóa này. Bản .pmtd tạo bằng khóa thử nghiệm không mở được bằng khóa thật và ngược lại.
        /// </summary>
        [Conditional("DEBUG")]
        private static void NapKhoaPhatTrien()
        {
            byte[] khoa = SHA256.HashData(Encoding.UTF8.GetBytes("PMTD-DEV-ONLY/khong-dung-cho-ban-that"));
            string a = "PMTDKEY2|" + Convert.ToBase64String(khoa) + "|";
            string bam = Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(a))).Substring(0, 16);
            Module_NhanKhoa.PhanTich(Encoding.ASCII.GetBytes(a + "|" + bam), out _);
            CryptographicOperations.ZeroMemory(khoa);
        }

        private static void BringRunningInstanceToFront()
        {
            Process current = Process.GetCurrentProcess();
            Process? existing = Process.GetProcessesByName(current.ProcessName)
                                       .FirstOrDefault(p => p.Id != current.Id);
            if (existing == null) return;
            IntPtr hWnd = existing.MainWindowHandle;
            if (hWnd == IntPtr.Zero) return;
            ShowWindow(hWnd, SW_RESTORE);
            SetForegroundWindow(hWnd);
        }
        private const int SW_RESTORE = 9;
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    }
}
