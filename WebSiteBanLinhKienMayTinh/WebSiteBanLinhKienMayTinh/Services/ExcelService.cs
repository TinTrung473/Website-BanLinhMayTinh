using ClosedXML.Excel;
using Microsoft.Data.SqlClient;
using WebSiteBanLinhKienMayTinh.Models.Admin;

namespace WebSiteBanLinhKienMayTinh.Services;

public class ExcelService : IExcelService
{
    private readonly string _connectionString;

    public ExcelService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=DESKTOP-U98Q5F2;Database=WebsiteBanLinhKienMayTinh;Trusted_Connection=True;TrustServerCertificate=True;";
    }

    public byte[] ExportProducts()
    {
        using var conn = new SqlConnection(_connectionString);
        conn.Open();
        using var cmd = new SqlCommand(@"
            SELECT p.MaProduct, p.TenProduct, c.TenCategory, b.TenBrand, p.Gia, p.SoLuongTon, p.TrangThai, p.MoTa
            FROM Products p
            INNER JOIN Categories c ON p.MaCategory = c.MaCategory
            INNER JOIN Brands b ON p.MaBrand = b.MaBrand
            ORDER BY p.MaProduct", conn);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("SanPham");
        ws.Cell(1, 1).Value = "MaProduct";
        ws.Cell(1, 2).Value = "TenProduct";
        ws.Cell(1, 3).Value = "TenCategory";
        ws.Cell(1, 4).Value = "TenBrand";
        ws.Cell(1, 5).Value = "Gia";
        ws.Cell(1, 6).Value = "SoLuongTon";
        ws.Cell(1, 7).Value = "TrangThai";
        ws.Cell(1, 8).Value = "MoTa";

        var row = 2;
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            ws.Cell(row, 1).Value = reader.GetInt32(0);
            ws.Cell(row, 2).Value = reader.GetString(1);
            ws.Cell(row, 3).Value = reader.GetString(2);
            ws.Cell(row, 4).Value = reader.GetString(3);
            ws.Cell(row, 5).Value = reader.GetDecimal(4);
            ws.Cell(row, 6).Value = reader.GetInt32(5);
            ws.Cell(row, 7).Value = reader.GetString(6);
            ws.Cell(row, 8).Value = reader.IsDBNull(7) ? "" : reader.GetString(7);
            row++;
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] ExportOrders(DateTime? from, DateTime? to)
    {
        using var conn = new SqlConnection(_connectionString);
        conn.Open();
        var sql = @"
            SELECT o.MaOrder, u.HoTen, u.Email, o.NgayDat, o.TongTien, o.TrangThai,
                   ISNULL(o.PhuongThucThanhToan,'COD'), o.DiaChiGiao, o.SoDienThoai
            FROM Orders o INNER JOIN Users u ON o.MaUser = u.MaUser WHERE 1=1";
        if (from.HasValue) sql += " AND o.NgayDat >= @from";
        if (to.HasValue) sql += " AND o.NgayDat < DATEADD(DAY,1,@to)";
        sql += " ORDER BY o.NgayDat DESC";

        using var cmd = new SqlCommand(sql, conn);
        if (from.HasValue) cmd.Parameters.AddWithValue("@from", from.Value.Date);
        if (to.HasValue) cmd.Parameters.AddWithValue("@to", to.Value.Date);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("DonHang");
        var headers = new[] { "MaOrder", "KhachHang", "Email", "NgayDat", "TongTien", "TrangThai", "ThanhToan", "DiaChi", "SDT" };
        for (var i = 0; i < headers.Length; i++) ws.Cell(1, i + 1).Value = headers[i];

        var row = 2;
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            ws.Cell(row, 1).Value = reader.GetInt32(0);
            ws.Cell(row, 2).Value = reader.GetString(1);
            ws.Cell(row, 3).Value = reader.GetString(2);
            ws.Cell(row, 4).Value = reader.GetDateTime(3);
            ws.Cell(row, 5).Value = reader.GetDecimal(4);
            ws.Cell(row, 6).Value = reader.GetString(5);
            ws.Cell(row, 7).Value = reader.IsDBNull(6) ? "COD" : reader.GetString(6);
            ws.Cell(row, 8).Value = reader.IsDBNull(7) ? "" : reader.GetString(7);
            ws.Cell(row, 9).Value = reader.IsDBNull(8) ? "" : reader.GetString(8);
            row++;
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] ExportUsers()
    {
        using var conn = new SqlConnection(_connectionString);
        conn.Open();
        using var cmd = new SqlCommand(@"
            SELECT MaUser, HoTen, Email, SoDienThoai, DiaChi, VaiTro, NgayTao FROM Users ORDER BY MaUser", conn);

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Users");
        var headers = new[] { "MaUser", "HoTen", "Email", "SoDienThoai", "DiaChi", "VaiTro", "NgayTao" };
        for (var i = 0; i < headers.Length; i++) ws.Cell(1, i + 1).Value = headers[i];

        var row = 2;
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            ws.Cell(row, 1).Value = reader.GetInt32(0);
            ws.Cell(row, 2).Value = reader.GetString(1);
            ws.Cell(row, 3).Value = reader.GetString(2);
            ws.Cell(row, 4).Value = reader.IsDBNull(3) ? "" : reader.GetString(3);
            ws.Cell(row, 5).Value = reader.IsDBNull(4) ? "" : reader.GetString(4);
            ws.Cell(row, 6).Value = reader.GetString(5);
            ws.Cell(row, 7).Value = reader.GetDateTime(6);
            row++;
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public ExcelImportResult ImportProducts(Stream stream)
    {
        var result = new ExcelImportResult();
        using var wb = new XLWorkbook(stream);
        var ws = wb.Worksheet(1);
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 1;

        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        for (var r = 2; r <= lastRow; r++)
        {
            try
            {
                var ten = ws.Cell(r, 1).GetString().Trim();
                if (string.IsNullOrEmpty(ten)) continue;

                var maCat = (int)ws.Cell(r, 2).GetDouble();
                var maBrand = (int)ws.Cell(r, 3).GetDouble();
                var gia = (decimal)ws.Cell(r, 4).GetDouble();
                var ton = (int)ws.Cell(r, 5).GetDouble();
                var moTa = ws.Cell(r, 6).GetString();
                var trangThai = ws.Cell(r, 7).GetString().Trim();
                if (string.IsNullOrEmpty(trangThai)) trangThai = "Active";

                using var cmd = new SqlCommand(@"
                    INSERT INTO Products (TenProduct, MaCategory, MaBrand, Gia, SoLuongTon, MoTa, TrangThai)
                    VALUES (@ten, @cat, @brand, @gia, @ton, @moTa, @status)", conn);
                cmd.Parameters.AddWithValue("@ten", ten);
                cmd.Parameters.AddWithValue("@cat", maCat);
                cmd.Parameters.AddWithValue("@brand", maBrand);
                cmd.Parameters.AddWithValue("@gia", gia);
                cmd.Parameters.AddWithValue("@ton", ton);
                cmd.Parameters.AddWithValue("@moTa", string.IsNullOrEmpty(moTa) ? DBNull.Value : moTa);
                cmd.Parameters.AddWithValue("@status", trangThai);
                cmd.ExecuteNonQuery();
                result.SuccessCount++;
            }
            catch (Exception ex)
            {
                result.ErrorCount++;
                result.Errors.Add($"Dòng {r}: {ex.Message}");
            }
        }

        return result;
    }
}