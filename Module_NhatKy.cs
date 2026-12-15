#nullable enable
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
namespace ServiceData
{
    /// <summary>
    /// Ghi thẳng vào nhật ký của phần mềm chính: bảng NhatKyUngDung trong Database\csdl3.db.
    /// Dịch vụ không có khóa mã hóa nhật ký nên:
    ///  - Tên máy / mã máy / tài khoản: chép nguyên giá trị (đã mã hóa) từ dòng mới nhất, chính là dòng "Khởi chạy ..."
    ///    phần mềm chính vừa ghi trước khi mở dịch vụ;
    ///  - Hành động / ghi chú: ghi chữ thường (Form10 hiển thị được ngay), lần mở phần mềm kế tiếp sẽ mã hóa lại tại chỗ.
    /// Không bao giờ ném lỗi: ghi nhật ký hỏng không được làm hỏng việc sao lưu / khôi phục.
    /// </summary>
    internal static class Module_NhatKy
    {
        private static (string TenMay, string IdMay, string TaiKhoan)? _nguoiThucHien;
        /// <summary>true khi phiên này đã ghi (hoặc đã thử ghi) ít nhất 1 dòng.</summary>
        internal static bool DaGhi { get; private set; }
        private static string DuongDanCSDL3 => Path.Combine(AppContext.BaseDirectory, "Database", "csdl3.db");
        // ===== e_sqlite3.dll dự phòng (15/12/2026, giống phần mềm chính Module_KhoiTaoCSDL.DangKyNapThuVienDuPhong) =====
        // Bản chính dùng chung với phần mềm chính (cạnh exe). Thiếu/hỏng thì nạp THẲNG bản dự phòng trong kho lõi của phần mềm
        // chính (không chép, không đổi tên), chỉ khi khớp mã băm SHA-256 ghi vào exe lúc build (AssemblyMetadata "MaBamSqlite").
        [ThreadStatic] private static bool _dangNapSqlite;
        /// <summary>Gọi đầu Program.Main, trước mọi lần dùng SQLite.</summary>
        internal static void DangKyNapSqliteDuPhong()
        {
            try
            {
                System.Runtime.InteropServices.NativeLibrary.SetDllImportResolver(
                    typeof(SQLitePCL.SQLite3Provider_e_sqlite3).Assembly, NapSqlite);
            }
            catch (Exception ex) { Debug.WriteLine("[NhatKy] Đăng ký bộ nạp SQLite: " + ex.Message); }
        }
        private static IntPtr NapSqlite(string ten, System.Reflection.Assembly asm, System.Runtime.InteropServices.DllImportSearchPath? duongTim)
        {
            if (_dangNapSqlite || !ten.StartsWith("e_sqlite3", StringComparison.OrdinalIgnoreCase)) return IntPtr.Zero;
            _dangNapSqlite = true;
            try
            {
                if (System.Runtime.InteropServices.NativeLibrary.TryLoad(ten, asm, duongTim, out IntPtr h)) return h;
                string maBam = "";
                foreach (var a in typeof(Module_NhatKy).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false))
                    if (a is System.Reflection.AssemblyMetadataAttribute m && m.Key == "MaBamSqlite") maBam = m.Value ?? "";
                if (maBam.Length == 0) return IntPtr.Zero;
                string goc = AppContext.BaseDirectory;
                foreach (string p in new[]
                {
                    Path.Combine(goc, "Database", "CongCuQuanLyCSDL", "CoreDatabaseRepository", "e_sqlite3.dll"),
                    Path.Combine(goc, "Database Backup", "CongCuQuanLyCSDL", "CoreDatabaseRepository", "e_sqlite3.dll")
                })
                {
                    try
                    {
                        if (!File.Exists(p)) continue;
                        string bam;
                        using (var fs = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.Read))
                            bam = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(fs));
                        if (string.Equals(bam, maBam, StringComparison.OrdinalIgnoreCase) &&
                            System.Runtime.InteropServices.NativeLibrary.TryLoad(p, out h))
                            return h;
                    }
                    catch (Exception ex) { Debug.WriteLine("[NhatKy] Bản dự phòng SQLite: " + ex.Message); }
                }
            }
            catch (Exception ex) { Debug.WriteLine("[NhatKy] Nạp SQLite: " + ex.Message); }
            finally { _dangNapSqlite = false; }
            return IntPtr.Zero;
        }
        private static SqliteConnection MoKetNoi()
        {
            var cn = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = DuongDanCSDL3,
                Mode = SqliteOpenMode.ReadWrite,   // không tự tạo tệp rỗng
                Pooling = false,                    // đóng là nhả hẳn tệp (sao lưu / khôi phục cần)
                DefaultTimeout = 5
            }.ToString());
            cn.Open();
            return cn;
        }
        /// <summary>Gọi lúc mở form, TRƯỚC mọi thao tác: khôi phục thay csdl3.db nên phải đọc người thực hiện từ trước.</summary>
        internal static void NhoNguoiThucHien()
        {
            if (_nguoiThucHien != null) return;
            try
            {
                using var cn = MoKetNoi();
                using var cmd = cn.CreateCommand();
                cmd.CommandText = "SELECT TenMay, ID_CPU, TaiKhoan FROM NhatKyUngDung ORDER BY ID DESC LIMIT 1;";
                using var rd = cmd.ExecuteReader();
                if (rd.Read())
                    _nguoiThucHien = (Convert.ToString(rd.GetValue(0)) ?? "", Convert.ToString(rd.GetValue(1)) ?? "",
                                      Convert.ToString(rd.GetValue(2)) ?? "");
            }
            catch (Exception ex) { Debug.WriteLine("[NhatKy] Đọc người thực hiện: " + ex.Message); }
        }
        internal static void GhiNhatKy(string hanhDong, string ghiChu = "")
        {
            DaGhi = true;
            try
            {
                NhoNguoiThucHien();
                var nguoi = _nguoiThucHien ?? ("", "", "");
                using var cn = MoKetNoi();
                using var cmd = cn.CreateCommand();
                cmd.CommandText =
                    "INSERT INTO NhatKyUngDung (ThoiGian, TenMay, ID_CPU, TaiKhoan, HanhDong, GhiChu) " +
                    "VALUES ($ThoiGian, $TenMay, $ID_CPU, $TaiKhoan, $HanhDong, $GhiChu);";
                cmd.Parameters.AddWithValue("$ThoiGian", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                cmd.Parameters.AddWithValue("$TenMay", nguoi.Item1);
                cmd.Parameters.AddWithValue("$ID_CPU", nguoi.Item2);
                cmd.Parameters.AddWithValue("$TaiKhoan", nguoi.Item3);
                cmd.Parameters.AddWithValue("$HanhDong", hanhDong);
                cmd.Parameters.AddWithValue("$GhiChu", ghiChu);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex) { Debug.WriteLine("[NhatKy] Không ghi được: " + ex.Message); }
        }
    }
}
