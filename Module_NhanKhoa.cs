#nullable enable
using System;
using System.Buffers.Text;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;   // Lưu ý: Timer luôn viết đầy đủ System.Threading.Timer (tránh trùng System.Windows.Forms.Timer)
using System.Threading.Tasks;
namespace ServiceData
{
    /// <summary>
    /// Nhận và GIỮ khóa do phần mềm mẹ trao (qua stdin lúc khởi chạy), rồi XÓA khỏi RAM khi xong việc.
    ///
    /// Vòng đời khóa:
    ///   nhận (Nhan)  ->  mỗi lần mã hóa/giải mã chỉ "mượn" 1 BẢN SAO ngắn hạn (bị ghi đè 0 ngay khi dùng xong)
    ///   -> Xoa() được gọi: (1) ngay khi PHẦN MỀM MẸ CHẠY LẠI (dịch vụ tự mở mẹ, hoặc người dùng mở mẹ — phát hiện
    ///      tiến trình PhanMemThiDua2026 khởi động SAU lúc nhận khóa), (2) khi form/chương trình đóng / tiến trình thoát,
    ///      (3) ngay khi khôi phục thành công.
    ///   Muốn sao lưu/khôi phục lại sau đó: mở lại chức năng từ phần mềm mẹ (mẹ trao khóa mới).
    ///
    /// Giảm tối đa dấu vết khóa trong RAM:
    ///   - Gói khóa được phân tích bằng byte/Span, KHÔNG tạo chuỗi (string bất biến không xóa được).
    ///   - Mảng khóa cấp phát trên Pinned Object Heap để GC không di chuyển/sao chép rải rác.
    ///   - Bộ đệm đọc stdin được ghi đè 0 ngay sau khi phân tích.
    /// Gói tin (1 dòng ASCII): PMTDKEY2|base64(KhoaSaoLuu)|base64(KhoaCu hoặc rỗng)|16 hex kiểm tra
    /// </summary>
    internal static class Module_NhanKhoa
    {
        private const int GIOI_HAN_BYTE = 512;
        private const int CHO_STDIN_MS = 5000;
        private const int DO_DAI_B64_32 = 44;               // base64 của 32 byte
        private static readonly byte[] TIEN_TO = Encoding.ASCII.GetBytes("PMTDKEY2");
        private static readonly object _khoa = new();
        private static byte[]? _khoaSaoLuu;
        private static byte[]? _khoaCu;
        private static DateTime _thoiDiemNhan;              // giờ máy lúc nhận khóa: mẹ khởi động SAU mốc này => mẹ đã chạy lại
        private static System.Threading.Timer? _hen;
        private static int _dangKiemTra;
        private static bool _daGanThoat;
        private const int CHU_KY_CANH_ME_MS = 1000;
        internal static bool DaCoKhoa { get { lock (_khoa) return _khoaSaoLuu != null; } }
        /// <summary>Mượn BẢN SAO khóa sao lưu. Bên gọi PHẢI CryptographicOperations.ZeroMemory() bản sao sau khi dùng.</summary>
        internal static byte[]? MuonKhoaSaoLuu() => Muon(ref _khoaSaoLuu);
        /// <summary>Mượn BẢN SAO khóa định dạng cũ (v1), null nếu mẹ không trao.</summary>
        internal static byte[]? MuonKhoaCu() => Muon(ref _khoaCu);
        private static byte[]? Muon(ref byte[]? nguon)
        {
            lock (_khoa)
            {
                if (nguon == null) return null;
                byte[] ban = GC.AllocateArray<byte>(nguon.Length, pinned: true);
                Buffer.BlockCopy(nguon, 0, ban, 0, nguon.Length);
                return ban;
            }
        }
        // ------------------------------------------------------------------
        // NHẬN
        // ------------------------------------------------------------------
        /// <summary>Đọc gói khóa từ stdin. Trả về false + thông báo (tiếng Việt) nếu không có / sai.</summary>
        internal static bool Nhan(out string loi)
        {
            loi = "";
            byte[]? dem = null;
            try
            {
#if DEBUG
                // Chỉ build Debug: cho phép chạy thử trong Visual Studio bằng biến môi trường
                string? dev = Environment.GetEnvironmentVariable("PMTD_DEV_PACKET");
                if (!string.IsNullOrEmpty(dev)) return PhanTich(Encoding.ASCII.GetBytes(dev), out loi);
#endif
                if (!Console.IsInputRedirected)
                {
                    loi = "Chưa nhận được khóa từ phần mềm mẹ. Hãy mở chức năng này từ phần mềm chính PhanMemThiDua2026.";
                    return false;
                }
                dem = GC.AllocateArray<byte>(GIOI_HAN_BYTE, pinned: true);
                int n = DocDong(Console.OpenStandardInput(), dem);
                if (n <= 0)
                {
                    loi = "Chưa nhận được khóa từ phần mềm mẹ. Hãy mở chức năng này từ phần mềm chính PhanMemThiDua2026.";
                    return false;
                }
                return PhanTich(dem.AsSpan(0, n), out loi);
            }
            catch (Exception ex)
            {
                loi = "Không đọc được khóa từ phần mềm mẹ: " + ex.Message;
                return false;
            }
            finally
            {
                if (dem != null) CryptographicOperations.ZeroMemory(dem);
            }
        }
        // Đọc nền có giới hạn thời gian: chạy trực tiếp (không qua mẹ) sẽ không treo. Ghi thẳng vào bộ đệm, không tạo bản sao.
        private static int DocDong(Stream s, byte[] dem)
        {
            var tac = Task.Run(() =>
            {
                int dai = 0;
                byte[] mot = new byte[1];
                while (dai < dem.Length)
                {
                    int n = s.Read(mot, 0, 1);
                    if (n <= 0 || mot[0] == (byte)'\n') break;
                    if (mot[0] != (byte)'\r') dem[dai++] = mot[0];
                }
                return dai;
            });
            return tac.Wait(CHO_STDIN_MS) ? tac.Result : -1;
        }
        internal static bool PhanTich(byte[] goi, out string loi) => PhanTich(goi.AsSpan(), out loi);
        /// <summary>Phân tích gói bằng Span: không tạo string nào chứa khóa.</summary>
        internal static bool PhanTich(ReadOnlySpan<byte> goi, out string loi)
        {
            loi = "";
            const string LOI_DINH_DANG = "Gói khóa không đúng định dạng (phần mềm mẹ và dịch vụ khác phiên bản?).";
            const string LOI_HONG = "Gói khóa bị lỗi hoặc bị cắt cụt.";
            while (goi.Length > 0 && (goi[^1] == (byte)'\n' || goi[^1] == (byte)'\r')) goi = goi.Slice(0, goi.Length - 1);
            int a = goi.IndexOf((byte)'|'); if (a < 0) { loi = LOI_DINH_DANG; return false; }
            var r1 = goi.Slice(a + 1);
            int b = r1.IndexOf((byte)'|'); if (b < 0) { loi = LOI_DINH_DANG; return false; }
            var r2 = r1.Slice(b + 1);
            int c = r2.IndexOf((byte)'|'); if (c < 0) { loi = LOI_DINH_DANG; return false; }
            var tienTo = goi.Slice(0, a);
            var k1 = r1.Slice(0, b);
            var k2 = r2.Slice(0, c);
            var bam = r2.Slice(c + 1);
            int dauDen = a + 1 + b + 1 + c;                   // độ dài phần được băm: "PMTDKEY2|k1|k2"
            if (!tienTo.SequenceEqual(TIEN_TO)) { loi = LOI_DINH_DANG; return false; }
            if (k1.Length != DO_DAI_B64_32 || (k2.Length != 0 && k2.Length != DO_DAI_B64_32) || bam.Length != 16)
            { loi = LOI_HONG; return false; }
            Span<byte> h = stackalloc byte[32];
            SHA256.HashData(goi.Slice(0, dauDen), h);
            Span<byte> hex = stackalloc byte[16];
            const string HEX = "0123456789abcdef";
            for (int i = 0; i < 8; i++) { hex[2 * i] = (byte)HEX[h[i] >> 4]; hex[2 * i + 1] = (byte)HEX[h[i] & 15]; }
            bool khop = true;
            for (int i = 0; i < 16; i++) khop &= (bam[i] | 0x20) == hex[i];   // không phân biệt hoa/thường
            if (!khop) { loi = LOI_HONG; return false; }
            byte[] khoa = GC.AllocateArray<byte>(32, pinned: true);
            byte[]? cu = null;
            Span<byte> tam = stackalloc byte[48];
            try
            {
                if (Base64.DecodeFromUtf8(k1, tam, out _, out int w1) != System.Buffers.OperationStatus.Done || w1 != 32) { loi = LOI_HONG; return false; }
                tam.Slice(0, 32).CopyTo(khoa);
                if (k2.Length != 0)
                {
                    if (Base64.DecodeFromUtf8(k2, tam, out _, out int w2) != System.Buffers.OperationStatus.Done || w2 != 32) { loi = LOI_HONG; return false; }
                    cu = GC.AllocateArray<byte>(32, pinned: true);
                    tam.Slice(0, 32).CopyTo(cu);
                }
                lock (_khoa)
                {
                    XoaTrongKhoa();
                    _khoaSaoLuu = khoa; _khoaCu = cu;
                    khoa = null!; cu = null;                   // đã chuyển quyền giữ; finally dưới đây không xóa nhầm
                    DatHen();
                }
                return true;
            }
            finally
            {
                tam.Clear(); h.Clear();
                if (khoa != null) CryptographicOperations.ZeroMemory(khoa);
                if (cu != null) CryptographicOperations.ZeroMemory(cu);
            }
        }
        // ------------------------------------------------------------------
        // XÓA
        // ------------------------------------------------------------------
        private static void DatHen()
        {
            if (!_daGanThoat)
            {
                _daGanThoat = true;
                AppDomain.CurrentDomain.ProcessExit += (_, _) => Xoa();
            }
            _hen?.Dispose();
            _thoiDiemNhan = DateTime.Now;
            // Canh phần mềm mẹ: phiên mẹ đã trao khóa khởi động TRƯỚC mốc nhận nên không tính; phiên mẹ mới mở => xóa khóa.
            _hen = new System.Threading.Timer(_ =>
            {
                if (Interlocked.Exchange(ref _dangKiemTra, 1) == 1) return;   // lần quét trước chưa xong thì bỏ qua lượt này
                try { if (PhanMemMeDaChayLai()) Xoa(); }
                catch { }
                finally { Volatile.Write(ref _dangKiemTra, 0); }
            }, null, CHU_KY_CANH_ME_MS, CHU_KY_CANH_ME_MS);
        }
        private static bool PhanMemMeDaChayLai()
        {
            System.Diagnostics.Process[] ds = System.Diagnostics.Process.GetProcessesByName("PhanMemThiDua2026");
            try
            {
                foreach (var p in ds)
                {
                    try { if (p.StartTime > _thoiDiemNhan) return true; }
                    catch { }   // không đọc được giờ khởi động (tiến trình vừa thoát...) -> bỏ qua
                }
                return false;
            }
            finally { foreach (var p in ds) p.Dispose(); }
        }
        private static void XoaTrongKhoa()
        {
            if (_khoaSaoLuu != null) CryptographicOperations.ZeroMemory(_khoaSaoLuu);
            if (_khoaCu != null) CryptographicOperations.ZeroMemory(_khoaCu);
            _khoaSaoLuu = null; _khoaCu = null;
        }
        /// <summary>Ghi đè 0 lên mọi khóa trong RAM và dừng bộ hẹn giờ. An toàn khi gọi nhiều lần.</summary>
        internal static void Xoa()
        {
            lock (_khoa)
            {
                XoaTrongKhoa();
                _hen?.Dispose(); _hen = null;
            }
        }
        /// <summary>
        /// CHỈ CHO MÔI TRƯỜNG PHÁT TRIỂN: khi chạy thẳng từ Visual Studio (không qua mẹ) thì dùng 1 khóa thử nghiệm riêng.
        /// Mã được biên dịch vào CHỈ ở cấu hình Debug; bản Release không chứa dòng nào của khóa này.
        /// </summary>
        internal static void DungKhoaPhatTrien()
        {
#if DEBUG
            if (DaCoKhoa) return;
            byte[] k = SHA256.HashData(Encoding.UTF8.GetBytes("PMTD-DEV-ONLY/khong-dung-cho-ban-that"));
            lock (_khoa)
            {
                _khoaSaoLuu = GC.AllocateArray<byte>(32, pinned: true);
                Buffer.BlockCopy(k, 0, _khoaSaoLuu, 0, 32);
                _khoaCu = null;
                DatHen();
            }
            CryptographicOperations.ZeroMemory(k);
#endif
        }
    }
}