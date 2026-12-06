#nullable enable
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
namespace ServiceData
{
    /// <summary>
    /// PMTD v2 — đóng gói + mã hóa CSDL (dùng chung cho ServiceBackup và ServiceRestore).
    /// Tệp sao lưu có đuôi ".bak" (đọc được cả ".pmtd" của đời cũ).
    ///
    /// KHÓA: module này KHÔNG chứa khóa nào. Khóa do phần mềm mẹ trao lúc khởi chạy (xem Module_NhanKhoa):
    ///   - KhoaSaoLuu : khóa gốc dành riêng cho sao lưu (mẹ suy ra bằng HKDF từ khóa hệ thống).
    ///   - KhoaCu     : khóa của định dạng v1, chỉ dùng để ĐỌC các bản .pmtd cũ.
    ///   Khóa của TỪNG TỆP = HKDF-SHA256(KhoaSaoLuu, salt ngẫu nhiên 16 byte nằm trong header tệp).
    ///
    /// ĐỊNH DẠNG v2 (little-endian, không phụ thuộc máy / ngôn ngữ / múi giờ):
    ///   Header 32 byte (được xác thực làm AAD cho MỌI khối):
    ///     [0..4)   "PMTD"
    ///     [4..6)   phiên bản = 2
    ///     [6..8)   cờ  (bit0 = nội dung nén Brotli)
    ///     [8..24)  salt 16 byte
    ///     [24..28) tiền tố nonce 4 byte
    ///     [28..32) kích thước khối bản rõ (mặc định 65536)
    ///   Thân: n khối  [uint32 độ dài][mã hóa (độ dài byte)][tag 16 byte]
    ///     nonce khối i = tiền tố(4) || i (uint64 big-endian, 8)
    ///     AAD khối     = header(32) || cờ_khối_cuối(1)   -> chống cắt cụt / xáo trộn / thêm khối
    ///   Nội dung (sau giải mã, sau giải nén):
    ///     "PMDC" | u16 =1 | u16 số_tệp | i64 UTC ticks |
    ///     lặp: u16 độ_dài_tên | tên UTF-8 | i64 độ_dài | dữ liệu | SHA-256 (32 byte) của dữ liệu
    ///   Ngoài 5 tệp chính, bản sao lưu có thể kèm tệp phụ SQLite "csdlN.db-wal" / "csdlN.db-journal" (chỉ khi tệp đó
    ///   tồn tại và khác rỗng): đó là phần dữ liệu chưa gộp vào .db, thiếu nó thì bản khôi phục mất dữ liệu hoặc hỏng.
    ///
    /// ĐỌC ĐƯỢC cả định dạng v1 cũ ("PMTD" + 1). Chỉ GHI v2.
    /// RAM cố định (~vài trăm KB) bất kể dung lượng CSDL.
    /// </summary>
    internal static class Module_KennelServiceCrypto
    {
        // =====================================================
        // PATH (giữ nguyên như trước)
        // =====================================================
        internal static readonly string DuongdanGPSThuMucDatabase =
            Path.Combine(AppContext.BaseDirectory, "Database");
        internal static readonly string DuongdanGPSThuMucBansaoluu =
            Path.Combine(DuongdanGPSThuMucDatabase, "Bansaoluu");
        // =====================================================
        // ĐUÔI TỆP + LIỆT KÊ BẢN SAO LƯU (dùng cho cả form: đừng tự gõ "*.pmtd" nữa)
        // =====================================================
        internal const string DuoiTepSaoLuu = ".bak";     // tệp mới tạo
        internal const string DuoiTepCu = ".pmtd";         // tệp đời cũ vẫn đọc được
        internal static bool LaTepSaoLuu(string path)
        {
            string e = Path.GetExtension(path);
            return string.Equals(e, DuoiTepSaoLuu, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(e, DuoiTepCu, StringComparison.OrdinalIgnoreCase);
        }
        /// <summary>Danh sách Backup_*.bak và Backup_*.pmtd (kiểm đuôi chính xác: mẫu "*.bak" của Windows còn khớp cả ".bakx").</summary>
        internal static string[] LietKeBanSaoLuu(string folder)
        {
            try
            {
                if (!Directory.Exists(folder)) return Array.Empty<string>();
                return Directory.EnumerateFiles(folder, "Backup_*").Where(LaTepSaoLuu).ToArray();
            }
            catch { return Array.Empty<string>(); }
        }
        // =====================================================
        // CẤU HÌNH
        // =====================================================
        private const string MAGIC = "PMTD";
        private const string END_MARK = "END!";          // chỉ dùng cho v1
        private const ushort VERSION_V1 = 1;
        private const ushort VERSION_V2 = 2;
        private const int HEADER_V2_LEN = 32;
        private const int SALT_LEN = 16;
        private const int PREFIX_LEN = 4;
        private const int NONCE_LEN = 12;
        private const int TAG_LEN = 16;
        private const int CHUNK_SIZE = 64 * 1024;
        private const ushort FLAG_BROTLI = 1;
        private const string CONTAINER_MAGIC = "PMDC";
        private const long MAX_FILE_SIZE = 16L * 1024 * 1024 * 1024;
        private static readonly byte[] HKDF_INFO = Encoding.ASCII.GetBytes("PMTD-v2/file-key");
        private static readonly string[] FILES =
        {
            "csdl1.db",
            "csdl2.db",
            "csdl3.db",
            "csdl4.db",
            "csdlex.xlsx"
        };
        // Tệp phụ SQLite được đóng gói kèm (nếu có dữ liệu). "-shm" chỉ là chỉ mục tạm, SQLite tự dựng lại => không cần.
        private static readonly string[] HAU_TO_PHU = { "-wal", "-journal" };
        // Mọi tệp phụ SQLite của CSDL cũ phải dời đi khi khôi phục (tránh SQLite "áp" nhật ký cũ lên CSDL mới)
        private static readonly string[] HAU_TO_DON = { "-wal", "-shm", "-journal" };
        private static readonly string[] TEP_PHU = FILES.Where(f => f.EndsWith(".db", StringComparison.OrdinalIgnoreCase))
            .SelectMany(f => HAU_TO_PHU.Select(h => f + h)).ToArray();
        private static bool LaTenHopLe(string name) => FILES.Contains(name) || TEP_PHU.Contains(name);
        private const string THONG_BAO_THIEU_KHOA =
            "Chưa có khóa (chưa nhận từ phần mềm mẹ, hoặc khóa đã được xóa vì phần mềm chính vừa được mở lại / công việc đã hoàn tất). " +
            "Hãy mở lại chức năng này từ phần mềm chính PhanMemThiDua2026.";
        // =====================================================
        // KHÓA (do mẹ trao, không lưu ở đâu cả)
        // =====================================================
        // Mỗi thao tác chỉ "mượn" bản sao khóa, dùng xong ghi đè 0 ngay (Module_NhanKhoa giữ bản gốc, tự xóa khi xong việc).
        private static byte[] DanXuatKhoaTep(ReadOnlySpan<byte> salt)
        {
            byte[] goc = Module_NhanKhoa.MuonKhoaSaoLuu() ?? throw new InvalidOperationException(THONG_BAO_THIEU_KHOA);
            try { return HKDF.DeriveKey(HashAlgorithmName.SHA256, goc, 32, salt.ToArray(), HKDF_INFO); }
            finally { CryptographicOperations.ZeroMemory(goc); }
        }
        // =====================================================
        // SAO LƯU (MÃ HÓA) — GIỮ NGUYÊN CHỮ KÝ HÀM
        // =====================================================
        // Khóa KHÔNG bị xóa ngay sau 1 lần sao lưu thành công (trước đây bấm sao lưu lần 2 trong cùng phiên là báo "chưa có khóa").
        // Khóa vẫn tự xóa khi đóng chương trình hoặc sau 15 phút không dùng (Module_NhanKhoa).
        public static bool MaHoaCSDL(string inputFolder, string outputFolder) => TaoBanSaoLuu(inputFolder, outputFolder);
        private static bool TaoBanSaoLuu(string inputFolder, string outputFolder)
        {
            string tempFile = "";
            string finalFile = "";
            bool xong = false;
            byte[]? key = null;
            try
            {
                if (!AesGcm.IsSupported)
                    throw new PlatformNotSupportedException("Máy này không hỗ trợ AES-GCM (cần Windows 10 trở lên).");
                if (!Directory.Exists(inputFolder))
                    throw new DirectoryNotFoundException("Không tìm thấy thư mục dữ liệu: " + inputFolder);
                Directory.CreateDirectory(outputFolder);
                // Phải đủ bộ 5 tệp: bản thiếu tệp thì khôi phục sau này cũng không dùng được
                var thieu = new List<string>();
                foreach (string f in FILES)
                {
                    string p = Path.Combine(inputFolder, f);
                    if (!File.Exists(p) || new FileInfo(p).Length <= 0) thieu.Add(f);
                }
                if (thieu.Count > 0)
                    throw new FileNotFoundException("Thiếu hoặc rỗng các tệp dữ liệu: " + string.Join(", ", thieu));
                // Tệp phụ SQLite còn dữ liệu (phần mềm mẹ thoát chưa kịp gộp) -> đóng gói kèm để bản sao lưu đầy đủ, không hỏng
                var dsTep = new List<string>(FILES);
                foreach (string f in TEP_PHU)
                {
                    try { var fi = new FileInfo(Path.Combine(inputFolder, f)); if (fi.Exists && fi.Length > 0) dsTep.Add(f); } catch { }
                }
                KiemTraDungLuong(outputFolder, dsTep.Sum(f => new FileInfo(Path.Combine(inputFolder, f)).Length));
                finalFile = TaoTenTep(outputFolder);
                tempFile = finalFile + ".tmp";
                // ----- header -----
                byte[] header = new byte[HEADER_V2_LEN];
                Encoding.ASCII.GetBytes(MAGIC).CopyTo(header, 0);
                BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(4, 2), VERSION_V2);
                BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(6, 2), FLAG_BROTLI);
                RandomNumberGenerator.Fill(header.AsSpan(8, SALT_LEN));
                RandomNumberGenerator.Fill(header.AsSpan(24, PREFIX_LEN));
                BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(28, 4), (uint)CHUNK_SIZE);
                key = DanXuatKhoaTep(header.AsSpan(8, SALT_LEN));
                using (var fs = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.None, 81920))
                using (var aes = new AesGcm(key, TAG_LEN))
                {
                    fs.Write(header, 0, header.Length);
                    using (var aead = new AeadGhiStream(fs, aes, header, CHUNK_SIZE))
                    {
                        using (var nen = new BrotliStream(aead, CompressionLevel.Optimal, leaveOpen: true))
                        {
                            GhiContainer(nen, inputFolder, dsTep);
                        }
                        aead.KetThuc();
                    }
                    fs.Flush(true);   // ép xuống đĩa (mất điện đột ngột không để lại tệp dở dang đã đổi tên)
                }
                // ----- kiểm tra lại chính tệp vừa ghi (tag từng khối + hash từng tệp) -----
                GiaiMaV2(tempFile, null, new List<string>());
                DiChuyenCoThuLai(tempFile, finalFile);
                xong = File.Exists(finalFile) && new FileInfo(finalFile).Length > 0;
                return xong;
            }
            catch (Exception ex)
            {
                GhiLoi(outputFolder, TEP_LOI_SAO_LUU, MoTaLoi(ex));
                return false;
            }
            finally
            {
                if (key != null) CryptographicOperations.ZeroMemory(key);
                try
                {
                    if (tempFile.Length > 0 && File.Exists(tempFile)) File.Delete(tempFile);
                    if (!xong && finalFile.Length > 0 && File.Exists(finalFile)) File.Delete(finalFile);
                }
                catch { }
            }
        }
        // Bản nén+mã hóa không lớn hơn dữ liệu gốc đáng kể: cần chừa thêm ~8 MB cho tệp tạm. Không đủ -> báo rõ thay vì ghi dở rồi hỏng.
        private static void KiemTraDungLuong(string outputFolder, long canByte)
        {
            long free;
            try
            {
                string? root = Path.GetPathRoot(Path.GetFullPath(outputFolder));
                if (string.IsNullOrEmpty(root)) return;
                var di = new DriveInfo(root);
                if (!di.IsReady) return;
                free = di.AvailableFreeSpace;
            }
            catch { return; }   // ổ mạng/UNC không đo được -> bỏ qua
            if (free < canByte + 8L * 1024 * 1024)
                throw new IOException($"Ổ đĩa không đủ dung lượng trống (cần khoảng {(canByte + 8L * 1024 * 1024) / (1024 * 1024)} MB, còn {free / (1024 * 1024)} MB).");
        }
        private static string TaoTenTep(string outputFolder)
        {
            // InvariantCulture: máy dùng lịch Phật/Hồi giáo/ngôn ngữ khác vẫn ra đúng yyyyMMdd_HHmmss dương lịch
            string time = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            string ten = $"Backup_{time}{DuoiTepSaoLuu}";
            int n = 2;
            while (File.Exists(Path.Combine(outputFolder, ten)) || File.Exists(Path.Combine(outputFolder, ten + ".tmp")))
                ten = $"Backup_{time}_{n++}{DuoiTepSaoLuu}";   // 2 bản trong cùng 1 giây không đè nhau
            return Path.Combine(outputFolder, ten);
        }
        private static void GhiContainer(Stream s, string inputFolder, List<string> dsTep)
        {
            using var bw = new BinaryWriter(s, Encoding.UTF8, leaveOpen: true);
            bw.Write(Encoding.ASCII.GetBytes(CONTAINER_MAGIC));
            bw.Write((ushort)1);
            bw.Write((ushort)dsTep.Count);
            bw.Write(DateTime.UtcNow.Ticks);
            byte[] buf = new byte[81920];
            foreach (string name in dsTep)
            {
                string path = Path.Combine(inputFolder, name);
                // ReadWrite|Delete: vẫn đọc được khi tiến trình khác đang mở tệp (CSDL, antivirus...)
                using var fsIn = new FileStream(path, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete, 81920, FileOptions.SequentialScan);
                long length = fsIn.Length;
                byte[] nameBytes = Encoding.UTF8.GetBytes(name);
                bw.Write((ushort)nameBytes.Length);
                bw.Write(nameBytes);
                bw.Write(length);
                using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                long con = length;
                while (con > 0)
                {
                    int n = fsIn.Read(buf, 0, (int)Math.Min(buf.Length, con));
                    if (n <= 0)
                        throw new IOException($"Tệp '{name}' bị thu nhỏ trong lúc sao lưu (đang được ghi bởi chương trình khác?). Đã hủy để không tạo bản hỏng.");
                    h.AppendData(buf, 0, n);
                    s.Write(buf, 0, n);
                    con -= n;
                }
                bw.Write(h.GetHashAndReset());
            }
            bw.Flush();
            CryptographicOperations.ZeroMemory(buf);
        }
        // =====================================================
        // KHÔI PHỤC (GIẢI MÃ) — GIỮ NGUYÊN CHỮ KÝ HÀM
        // Giải vào thư mục outputFolder (form gốc dùng thư mục tạm), lỗi -> restore_error.txt (tiếng Việt, dễ hiểu)
        // =====================================================
        public static bool GiaiMaCSDL(string pmtdFile, string outputFolder)
        {
            var daGhi = new List<string>();
            bool ok = false;
            try
            {
                if (string.IsNullOrWhiteSpace(pmtdFile) || !File.Exists(pmtdFile))
                    throw new FileNotFoundException("Không tìm thấy tệp sao lưu.");
                Directory.CreateDirectory(outputFolder);
                ushort ver = DocPhienBan(pmtdFile);
                if (ver == VERSION_V2) GiaiMaV2(pmtdFile, outputFolder, daGhi);
                else if (ver == VERSION_V1) GiaiMaV1(pmtdFile, outputFolder, daGhi);
                else
                    throw new InvalidDataException(
                        $"Tệp được tạo bởi phiên bản định dạng {ver} mới hơn phần mềm này. Hãy cập nhật phần mềm lên bản mới nhất.");
                // Bản sao lưu phải đủ 5 tệp chính (tệp phụ -wal/-journal là tùy chọn)
                var thieu = FILES.Where(f => !daGhi.Any(g => string.Equals(Path.GetFileName(g), f, StringComparison.OrdinalIgnoreCase))).ToList();
                if (thieu.Count > 0)
                    throw new InvalidDataException("Bản sao lưu không đủ tệp dữ liệu, thiếu: " + string.Join(", ", thieu));
                ok = true;
                return true;
            }
            catch (Exception ex)
            {
                GhiLoi(outputFolder, TEP_LOI_KHOI_PHUC, MoTaLoi(ex));
                return false;
            }
            finally
            {
                if (!ok)
                {
                    foreach (string f in daGhi)
                    {
                        try { if (File.Exists(f)) File.Delete(f); } catch { }
                    }
                }
            }
        }
        /// <summary>Kiểm tra tệp .pmtd (v1 hoặc v2) mà KHÔNG ghi ra đĩa: tag từng khối + hash từng tệp.</summary>
        internal static bool KiemTraTepSaoLuu(string pmtdFile, out string thongBao)
        {
            try
            {
                if (!File.Exists(pmtdFile)) { thongBao = "Không tìm thấy tệp."; return false; }
                ushort ver = DocPhienBan(pmtdFile);
                var rong = new List<string>();
                if (ver == VERSION_V2) GiaiMaV2(pmtdFile, null, rong);
                else if (ver == VERSION_V1) GiaiMaV1(pmtdFile, null, rong);
                else { thongBao = $"Định dạng phiên bản {ver} mới hơn phần mềm này."; return false; }
                thongBao = "Tệp sao lưu hợp lệ.";
                return true;
            }
            catch (Exception ex)
            {
                thongBao = MoTaLoi(ex);
                return false;
            }
        }
        private static ushort DocPhienBan(string pmtdFile)
        {
            using var fs = new FileStream(pmtdFile, FileMode.Open, FileAccess.Read, FileShare.Read);
            Span<byte> b = stackalloc byte[6];
            if (fs.Length < 6) throw new InvalidDataException("Tệp quá ngắn, không phải tệp .pmtd.");
            fs.ReadExactly(b);
            if (Encoding.ASCII.GetString(b.Slice(0, 4)) != MAGIC)
                throw new InvalidDataException("Không phải tệp sao lưu .pmtd của phần mềm này.");
            return BinaryPrimitives.ReadUInt16LittleEndian(b.Slice(4, 2));
        }
        // -----------------------------------------------------
        // v2
        // -----------------------------------------------------
        private static void GiaiMaV2(string pmtdFile, string? outFolder, List<string> daGhi)
        {
            if (!AesGcm.IsSupported)
                throw new PlatformNotSupportedException("Máy này không hỗ trợ AES-GCM (cần Windows 10 trở lên).");
            using var fs = new FileStream(pmtdFile, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.SequentialScan);
            if (fs.Length < HEADER_V2_LEN + 4 + TAG_LEN)
                throw new InvalidDataException("Tệp quá ngắn hoặc bị cắt cụt.");
            byte[] header = new byte[HEADER_V2_LEN];
            fs.ReadExactly(header);
            if (Encoding.ASCII.GetString(header, 0, 4) != MAGIC)
                throw new InvalidDataException("Không phải tệp sao lưu .pmtd của phần mềm này.");
            if (BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(4, 2)) != VERSION_V2)
                throw new InvalidDataException("Sai phiên bản định dạng.");
            ushort flags = BinaryPrimitives.ReadUInt16LittleEndian(header.AsSpan(6, 2));
            if ((flags & ~FLAG_BROTLI) != 0)
                throw new InvalidDataException("Tệp dùng tính năng định dạng mới chưa được hỗ trợ. Hãy cập nhật phần mềm.");
            uint chunkU = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(28, 4));
            if (chunkU < 1024 || chunkU > (1u << 22))
                throw new InvalidDataException("Header hỏng (kích thước khối không hợp lệ).");
            byte[] key = DanXuatKhoaTep(header.AsSpan(8, SALT_LEN));
            try
            {
                using var aes = new AesGcm(key, TAG_LEN);
                using var dec = new AeadDocStream(fs, aes, header, (int)chunkU);
                Stream payload = dec;
                BrotliStream? nen = null;
                if ((flags & FLAG_BROTLI) != 0)
                {
                    nen = new BrotliStream(dec, CompressionMode.Decompress, leaveOpen: true);
                    payload = nen;
                }
                try
                {
                    DocContainer(payload, outFolder, daGhi);
                    Span<byte> t = stackalloc byte[1];
                    if (payload.Read(t) != 0)
                        throw new InvalidDataException("Có dữ liệu thừa sau tệp cuối cùng (tệp bị sửa đổi).");
                    // Khối cuối phải đã được xác thực và không còn khối nào phía sau
                    if (dec.Read(t) != 0 || !dec.DaKetThuc)
                        throw new InvalidDataException("Tệp bị cắt cụt hoặc có dữ liệu thừa phía sau.");
                }
                finally { nen?.Dispose(); }
            }
            finally { CryptographicOperations.ZeroMemory(key); }
        }
        private static void DocContainer(Stream s, string? outFolder, List<string> daGhi)
        {
            Span<byte> m = stackalloc byte[4];
            s.ReadExactly(m);
            if (Encoding.ASCII.GetString(m) != CONTAINER_MAGIC)
                throw new InvalidDataException("Cấu trúc nội dung không hợp lệ.");
            if (DocU16(s) != 1) throw new InvalidDataException("Phiên bản cấu trúc nội dung không được hỗ trợ.");
            int soTep = DocU16(s);
            if (soTep < 1 || soTep > FILES.Length + TEP_PHU.Length) throw new InvalidDataException("Số lượng tệp trong bản sao lưu không hợp lệ.");
            _ = DocI64(s); // thời điểm tạo (UTC ticks) — chỉ để tham khảo
            var daCo = new HashSet<string>(StringComparer.Ordinal);
            byte[] buf = new byte[81920];
            byte[] hashDoc = new byte[32];
            for (int i = 0; i < soTep; i++)
            {
                int nameLen = DocU16(s);
                if (nameLen < 1 || nameLen > 260) throw new InvalidDataException("Tên tệp trong bản sao lưu không hợp lệ.");
                byte[] nb = new byte[nameLen];
                s.ReadExactly(nb);
                string name = Encoding.UTF8.GetString(nb);
                // Chỉ nhận đúng tên trong danh sách cho phép (chặn đường dẫn lạ / trùng tên)
                if (Path.GetFileName(name) != name || !LaTenHopLe(name) || !daCo.Add(name))
                    throw new InvalidDataException("Bản sao lưu chứa tệp không được phép: " + name);
                long length = DocI64(s);
                if (length <= 0 || length > MAX_FILE_SIZE)
                    throw new InvalidDataException($"Kích thước tệp '{name}' không hợp lệ.");
                FileStream? fo = null;
                if (outFolder != null)
                {
                    string outPath = Path.Combine(outFolder, name);
                    fo = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920);
                    daGhi.Add(outPath);
                }
                try
                {
                    using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                    long con = length;
                    while (con > 0)
                    {
                        int n = s.Read(buf, 0, (int)Math.Min(buf.Length, con));
                        if (n <= 0) throw new InvalidDataException($"Tệp '{name}' bị cắt cụt.");
                        h.AppendData(buf, 0, n);
                        fo?.Write(buf, 0, n);
                        con -= n;
                    }
                    s.ReadExactly(hashDoc);
                    if (!CryptographicOperations.FixedTimeEquals(h.GetHashAndReset(), hashDoc))
                        throw new InvalidDataException($"Tệp '{name}' bị hỏng (sai mã băm SHA-256).");
                    fo?.Flush(true);
                }
                finally { fo?.Dispose(); }
            }
            CryptographicOperations.ZeroMemory(buf);
        }
        private static ushort DocU16(Stream s)
        {
            Span<byte> b = stackalloc byte[2];
            s.ReadExactly(b);
            return BinaryPrimitives.ReadUInt16LittleEndian(b);
        }
        private static long DocI64(Stream s)
        {
            Span<byte> b = stackalloc byte[8];
            s.ReadExactly(b);
            return BinaryPrimitives.ReadInt64LittleEndian(b);
        }
        // -----------------------------------------------------
        // v1 (chỉ đọc) — định dạng cũ, khóa cũ do mẹ trao
        // -----------------------------------------------------
        private static void GiaiMaV1(string pmtdFile, string? outFolder, List<string> daGhi)
        {
            byte[]? rawData = null, cipher = null, originalHash = null, checkHash = null, nonce = null, tag = null;
            try
            {
                using FileStream fs = new FileStream(pmtdFile, FileMode.Open, FileAccess.Read, FileShare.Read);
                using BinaryReader br = new BinaryReader(fs, Encoding.UTF8, true);
                if (Encoding.ASCII.GetString(br.ReadBytes(4)) != MAGIC) throw new InvalidDataException("Sai magic.");
                if (br.ReadUInt16() != VERSION_V1) throw new InvalidDataException("Sai phiên bản.");
                nonce = br.ReadBytes(12);
                if (nonce.Length != 12) throw new InvalidDataException("Header v1 bị cắt cụt.");
                tag = br.ReadBytes(16);
                if (tag.Length != 16) throw new InvalidDataException("Header v1 bị cắt cụt.");
                originalHash = br.ReadBytes(32);
                if (originalHash.Length != 32) throw new InvalidDataException("Header v1 bị cắt cụt.");
                int cipherLength = br.ReadInt32();
                long remain = fs.Length - fs.Position - 4;
                if (cipherLength <= 0 || cipherLength > remain) throw new InvalidDataException("Độ dài dữ liệu v1 không hợp lệ.");
                cipher = br.ReadBytes(cipherLength);
                if (cipher.Length != cipherLength) throw new InvalidDataException("Tệp v1 bị cắt cụt.");
                if (Encoding.ASCII.GetString(br.ReadBytes(4)) != END_MARK) throw new InvalidDataException("Thiếu dấu kết thúc v1.");
                if (fs.Position != fs.Length) throw new InvalidDataException("Có dữ liệu thừa sau dấu kết thúc v1.");
                rawData = new byte[cipher.Length];
                byte[] khoa = Module_NhanKhoa.MuonKhoaCu() ?? throw new InvalidOperationException(
                    "Phần mềm mẹ không cung cấp khóa cho định dạng cũ (v1). Hãy cập nhật phần mềm mẹ.");
                try
                {
                    using var aes = new AesGcm(khoa, TAG_LEN);
                    aes.Decrypt(nonce, cipher, tag, rawData);
                }
                finally { CryptographicOperations.ZeroMemory(khoa); }
                checkHash = SHA256.HashData(rawData);
                if (!CryptographicOperations.FixedTimeEquals(originalHash, checkHash))
                    throw new InvalidDataException("Sai mã băm toàn vẹn (v1).");
                using MemoryStream ms = new MemoryStream(rawData);
                using BinaryReader reader = new BinaryReader(ms, Encoding.UTF8, true);
                int fileCount = reader.ReadInt32();
                if (fileCount <= 0 || fileCount > FILES.Length) throw new InvalidDataException("Số tệp v1 không hợp lệ.");
                var restored = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < fileCount; i++)
                {
                    int nameLen = reader.ReadInt32();
                    if (nameLen <= 0 || nameLen > 1024) throw new InvalidDataException("Tên tệp v1 không hợp lệ.");
                    string fileName = Path.GetFileName(Encoding.UTF8.GetString(reader.ReadBytes(nameLen)));
                    if (!FILES.Contains(fileName) || !restored.Add(fileName))
                        throw new InvalidDataException("Tệp không được phép trong bản v1: " + fileName);
                    int fileSize = reader.ReadInt32();
                    if (fileSize <= 0 || fileSize > rawData.Length) throw new InvalidDataException("Kích thước tệp v1 không hợp lệ.");
                    byte[] fileData = reader.ReadBytes(fileSize);
                    if (fileData.Length != fileSize) throw new InvalidDataException("Tệp v1 bị cắt cụt.");
                    if (outFolder != null)
                    {
                        string outPath = Path.Combine(outFolder, fileName);
                        daGhi.Add(outPath);
                        File.WriteAllBytes(outPath, fileData);
                    }
                    CryptographicOperations.ZeroMemory(fileData);
                }
            }
            finally
            {
                try
                {
                    if (rawData != null) CryptographicOperations.ZeroMemory(rawData);
                    if (cipher != null) CryptographicOperations.ZeroMemory(cipher);
                    if (originalHash != null) CryptographicOperations.ZeroMemory(originalHash);
                    if (checkHash != null) CryptographicOperations.ZeroMemory(checkHash);
                    if (nonce != null) CryptographicOperations.ZeroMemory(nonce);
                    if (tag != null) CryptographicOperations.ZeroMemory(tag);
                }
                catch { }
            }
        }
        // =====================================================
        // HOÁN ĐỔI AN TOÀN (khôi phục vào thư mục Database)
        //   1. kiểm tra đủ 5 tệp trong thư mục tạm
        //   2. dời CSDL cũ + mọi tệp phụ -wal / -shm / -journal sang *.pmtd_old (tránh SQLite "áp" nhật ký cũ lên CSDL mới)
        //   3. đặt tệp mới (kèm -wal / -journal của bản sao lưu nếu có); lỗi giữa chừng -> trả lại toàn bộ bản cũ
        //   4. thành công -> xóa *.pmtd_old. KHÔNG tạo thêm bản sao lưu "_truockhoiphuc" (tốn dung lượng, làm chậm khôi phục).
        // =====================================================
        internal static bool HoanDoiAnToan(string tempFolder, string databaseFolder, out string loi)
        {
            loi = "";
            var daChuyenCu = new List<(string goc, string luu)>();
            var daDatMoi = new List<string>();
            try
            {
                foreach (string f in FILES)
                {
                    string p = Path.Combine(tempFolder, f);
                    if (!File.Exists(p) || new FileInfo(p).Length <= 0)
                    {
                        loi = "Thiếu hoặc lỗi tệp sau khi giải mã: " + f;
                        return false;
                    }
                }
                Directory.CreateDirectory(databaseFolder);
                // Dời toàn bộ bản cũ đi TRƯỚC (không bao giờ để .db mới nằm cạnh -wal/-journal cũ)
                foreach (string f in FILES)
                {
                    string dich = Path.Combine(databaseFolder, f);
                    foreach (string h in HAU_TO_DON.Prepend(""))
                    {
                        string goc = dich + h;
                        if (!File.Exists(goc)) continue;
                        string luu = goc + ".pmtd_old";
                        if (File.Exists(luu)) { BoThuocTinh(luu); File.Delete(luu); }
                        BoThuocTinh(goc);
                        DiChuyenCoThuLai(goc, luu);
                        daChuyenCu.Add((goc, luu));
                    }
                }
                // Đặt bản mới: tệp chính + tệp phụ đi kèm bản sao lưu (nếu có)
                foreach (string f in FILES)
                {
                    foreach (string h in HAU_TO_PHU.Prepend(""))
                    {
                        string tam = Path.Combine(tempFolder, f + h);
                        if (!File.Exists(tam)) continue;
                        string dich = Path.Combine(databaseFolder, f + h);
                        BoThuocTinh(tam);
                        DiChuyenCoThuLai(tam, dich);
                        daDatMoi.Add(dich);
                    }
                }
            }
            catch (Exception ex)
            {
                loi = "Khôi phục thất bại, đã trả lại dữ liệu cũ. Chi tiết: " + ex.Message;
                for (int i = daDatMoi.Count - 1; i >= 0; i--)
                {
                    try { if (File.Exists(daDatMoi[i])) { BoThuocTinh(daDatMoi[i]); File.Delete(daDatMoi[i]); } } catch { }
                }
                for (int i = daChuyenCu.Count - 1; i >= 0; i--)
                {
                    try
                    {
                        var (goc, luu) = daChuyenCu[i];
                        if (File.Exists(luu))
                        {
                            if (File.Exists(goc)) { BoThuocTinh(goc); File.Delete(goc); }
                            DiChuyenCoThuLai(luu, goc);
                        }
                    }
                    catch (Exception e2) { loi += " | Không trả lại được " + daChuyenCu[i].goc + ": " + e2.Message; }
                }
                return false;
            }
            foreach (var (_, luu) in daChuyenCu)
            {
                try { if (File.Exists(luu)) { BoThuocTinh(luu); File.Delete(luu); } } catch { }
            }
            Module_NhanKhoa.Xoa();     // khôi phục xong -> xóa khóa khỏi RAM
            return true;
        }
        private static void BoThuocTinh(string path)
        {
            try { File.SetAttributes(path, FileAttributes.Normal); } catch { }
        }
        // Antivirus quét tệp mới tạo có thể khóa tệp vài trăm ms: thử lại thay vì báo lỗi ngay
        private static void DiChuyenCoThuLai(string nguon, string dich)
        {
            for (int lan = 0; ; lan++)
            {
                try
                {
                    File.Move(nguon, dich);
                    return;
                }
                catch (Exception ex) when ((ex is IOException || ex is UnauthorizedAccessException) && lan < 8)
                {
                    Thread.Sleep(150 * (lan + 1));   // tổng chờ tối đa ~5,4 giây
                }
            }
        }
        // =====================================================
        // GHI LỖI (thông báo dễ hiểu, không đổ nguyên stack trace cho người dùng)
        // =====================================================
        internal const string TEP_LOI_SAO_LUU = "backup_error.txt";
        internal const string TEP_LOI_KHOI_PHUC = "restore_error.txt";
        /// <summary>Đọc rồi xóa tệp lỗi (lần sau không hiện nhầm lỗi cũ). null nếu không có.</summary>
        internal static string? DocVaXoaLoi(string folder, string tenTep)
        {
            string p = Path.Combine(folder, tenTep);
            try
            {
                if (!File.Exists(p)) return null;
                string nd = File.ReadAllText(p);
                try { File.Delete(p); } catch { }
                return nd;
            }
            catch { return null; }
        }
        /// <summary>Xóa tệp lỗi cũ trước khi chạy (không hiện nhầm lỗi của lần trước).</summary>
        internal static void XoaLoiCu(string folder, string tenTep)
        {
            try { string p = Path.Combine(folder, tenTep); if (File.Exists(p)) File.Delete(p); } catch { }
        }
        /// <summary>Xóa thư mục tạm, có thử lại (antivirus hay giữ tệp mới tạo vài trăm ms). Không ném lỗi.</summary>
        internal static bool XoaThuMucTam(string folder)
        {
            for (int lan = 0; lan < 6; lan++)
            {
                try
                {
                    if (!Directory.Exists(folder)) return true;
                    foreach (string f in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)) BoThuocTinh(f);
                    Directory.Delete(folder, true);
                    return true;
                }
                catch { Thread.Sleep(200 * (lan + 1)); }
            }
            return !Directory.Exists(folder);
        }
        /// <summary>
        /// Cờ "dịch vụ đang đọc/ghi CSDL" (đối tượng hệ thống có tên, KHÔNG ghi đĩa). Phần mềm mẹ khi khởi động thấy cờ này
        /// thì chờ, không mở CSDL đang bị sao lưu/ghi đè. Tên PHẢI trùng Module_CapKhoaDichVu.TEN_CO_DICH_VU_DANG_XU_LY của mẹ.
        /// Tiến trình bị tắt ngang thì Windows tự gỡ cờ. Đặt cờ TRƯỚC khi chờ mẹ đóng để không lọt khe thời gian.
        /// </summary>
        internal const string TEN_CO_DANG_XU_LY = @"Local\PhanMemThiDua2026_DichVuDangXuLyCSDL";
        internal static IDisposable? DatCoDangXuLy()
        {
            try { return new EventWaitHandle(false, EventResetMode.ManualReset, TEN_CO_DANG_XU_LY); }
            catch (Exception ex) { Debug.WriteLine("Không đặt được cờ đang xử lý: " + ex.Message); return null; }
        }
        /// <summary>
        /// Chờ phần mềm mẹ (PhanMemThiDua2026) thoát hẳn để nhả tệp CSDL. KHÔNG ép tắt tiến trình
        /// (hành vi "kill" tiến trình khác hay bị phần mềm diệt virus báo nguy hiểm).
        /// Sao lưu lúc mẹ còn ghi CSDL có thể cho ra bản "thành công" nhưng nội dung bị xé (khôi phục xong CSDL hỏng).
        /// </summary>
        internal static bool ChoPhanMemMeDong(int toiDaMs = 15000)
        {
            var sw = Stopwatch.StartNew();
            try
            {
                while (true)
                {
                    Process[] ds = Process.GetProcessesByName("PhanMemThiDua2026");
                    bool conChay = ds.Length > 0;
                    foreach (Process p in ds) p.Dispose();
                    if (!conChay) return true;
                    if (sw.ElapsedMilliseconds >= toiDaMs) return false;
                    Thread.Sleep(250);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Lỗi chờ phần mềm mẹ đóng: " + ex.Message);
                return false;
            }
        }
        private static void GhiLoi(string folder, string tenTep, string noiDung)
        {
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, tenTep), noiDung, new UTF8Encoding(false));
            }
            catch { }
        }
        private static string MoTaLoi(Exception ex)
        {
            Debug.WriteLine("[PMTD] " + ex);
            return ex switch
            {
                InvalidOperationException e when e.Message == THONG_BAO_THIEU_KHOA => e.Message,
                AuthenticationTagMismatchException =>
                    "Xác thực thất bại: tệp sao lưu bị hỏng, bị sửa đổi, hoặc không do phần mềm này tạo ra (sai khóa).",
                CryptographicException e => "Lỗi mật mã: " + e.Message,
                InvalidDataException e => "Tệp sao lưu không hợp lệ: " + e.Message,
                EndOfStreamException => "Tệp sao lưu bị cắt cụt (có thể do sao chép chưa xong).",
                FileNotFoundException e => e.Message,
                DirectoryNotFoundException e => e.Message,
                PlatformNotSupportedException e => e.Message,
                IOException e => "Lỗi đọc/ghi đĩa: " + e.Message,
                UnauthorizedAccessException e => "Không đủ quyền truy cập tệp: " + e.Message,
                _ => ex.GetType().Name + ": " + ex.Message
            };
        }
        // =====================================================
        // LUỒNG MÃ HÓA / GIẢI MÃ THEO KHỐI (STREAM construction: nonce theo chỉ số + cờ khối cuối trong AAD)
        // =====================================================
        private static void GhiNonce(byte[] nonce, ulong idx)
            => BinaryPrimitives.WriteUInt64BigEndian(nonce.AsSpan(PREFIX_LEN), idx);
        private sealed class AeadGhiStream : Stream
        {
            private readonly Stream _out;
            private readonly AesGcm _aes;
            private readonly byte[] _aad = new byte[HEADER_V2_LEN + 1];
            private readonly byte[] _nonce = new byte[NONCE_LEN];
            private readonly byte[] _tag = new byte[TAG_LEN];
            private readonly byte[] _buf;
            private readonly byte[] _cipher;
            private readonly int _chunk;
            private int _n;
            private ulong _idx;
            private bool _xong;
            public AeadGhiStream(Stream output, AesGcm aes, byte[] header, int chunk)
            {
                _out = output; _aes = aes; _chunk = chunk;
                _buf = new byte[chunk];
                _cipher = new byte[chunk];
                Buffer.BlockCopy(header, 0, _aad, 0, HEADER_V2_LEN);
                Buffer.BlockCopy(header, 24, _nonce, 0, PREFIX_LEN);
            }
            public override bool CanRead => false;
            public override bool CanSeek => false;
            public override bool CanWrite => true;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count)
                => Write(new ReadOnlySpan<byte>(buffer, offset, count));
            public override void Write(ReadOnlySpan<byte> src)
            {
                if (_xong) throw new InvalidOperationException("Luồng đã kết thúc.");
                while (!src.IsEmpty)
                {
                    // Chỉ xả khối đầy KHI còn dữ liệu đến thêm => khối cuối luôn được đánh dấu "cuối"
                    if (_n == _chunk) XaKhoi(false);
                    int take = Math.Min(_chunk - _n, src.Length);
                    src.Slice(0, take).CopyTo(_buf.AsSpan(_n));
                    _n += take;
                    src = src.Slice(take);
                }
            }
            public void KetThuc()
            {
                if (_xong) return;
                XaKhoi(true);
                _xong = true;
                CryptographicOperations.ZeroMemory(_buf);
            }
            private void XaKhoi(bool cuoi)
            {
                GhiNonce(_nonce, _idx);
                _aad[HEADER_V2_LEN] = cuoi ? (byte)1 : (byte)0;
                _aes.Encrypt(_nonce, _buf.AsSpan(0, _n), _cipher.AsSpan(0, _n), _tag, _aad);
                Span<byte> len = stackalloc byte[4];
                BinaryPrimitives.WriteUInt32LittleEndian(len, (uint)_n);
                _out.Write(len);
                _out.Write(_cipher, 0, _n);
                _out.Write(_tag, 0, TAG_LEN);
                _idx++;
                _n = 0;
            }
        }
        private sealed class AeadDocStream : Stream
        {
            private readonly Stream _in;
            private readonly AesGcm _aes;
            private readonly byte[] _aad = new byte[HEADER_V2_LEN + 1];
            private readonly byte[] _nonce = new byte[NONCE_LEN];
            private readonly byte[] _tag = new byte[TAG_LEN];
            private readonly byte[] _cipher;
            private readonly byte[] _plain;
            private readonly int _chunk;
            private int _pos, _len;
            private ulong _idx;
            private bool _ended;
            public AeadDocStream(Stream input, AesGcm aes, byte[] header, int chunk)
            {
                _in = input; _aes = aes; _chunk = chunk;
                _cipher = new byte[chunk];
                _plain = new byte[chunk];
                Buffer.BlockCopy(header, 0, _aad, 0, HEADER_V2_LEN);
                Buffer.BlockCopy(header, 24, _nonce, 0, PREFIX_LEN);
            }
            /// <summary>Đã đọc và xác thực xong khối cuối, và đã tiêu thụ hết dữ liệu của nó.</summary>
            public bool DaKetThuc => _ended && _pos == _len;
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            public override int Read(byte[] buffer, int offset, int count)
                => Read(new Span<byte>(buffer, offset, count));
            public override int Read(Span<byte> dest)
            {
                if (dest.IsEmpty) return 0;
                while (_pos == _len)
                {
                    if (_ended) return 0;
                    NapKhoi();
                }
                int n = Math.Min(dest.Length, _len - _pos);
                _plain.AsSpan(_pos, n).CopyTo(dest);
                _pos += n;
                return n;
            }
            private void NapKhoi()
            {
                if (_in.Length - _in.Position < 4 + TAG_LEN)
                    throw new InvalidDataException("Tệp bị cắt cụt (thiếu khối dữ liệu).");
                Span<byte> lb = stackalloc byte[4];
                _in.ReadExactly(lb);
                uint len = BinaryPrimitives.ReadUInt32LittleEndian(lb);
                if (len > (uint)_chunk)
                    throw new InvalidDataException("Khối dữ liệu có độ dài không hợp lệ.");
                if (_in.Length - _in.Position < (long)len + TAG_LEN)
                    throw new InvalidDataException("Tệp bị cắt cụt (khối dữ liệu không đủ byte).");
                _in.ReadExactly(_cipher.AsSpan(0, (int)len));
                _in.ReadExactly(_tag);
                bool cuoi = _in.Position == _in.Length;
                if (!cuoi && len != (uint)_chunk)
                    throw new InvalidDataException("Cấu trúc khối không hợp lệ.");
                GhiNonce(_nonce, _idx);
                _aad[HEADER_V2_LEN] = cuoi ? (byte)1 : (byte)0;
                _aes.Decrypt(_nonce, _cipher.AsSpan(0, (int)len), _tag, _plain.AsSpan(0, (int)len), _aad);
                _pos = 0;
                _len = (int)len;
                _idx++;
                if (cuoi) _ended = true;
            }
            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    CryptographicOperations.ZeroMemory(_plain);
                    CryptographicOperations.ZeroMemory(_cipher);
                }
                base.Dispose(disposing);
            }
        }
    }
}
