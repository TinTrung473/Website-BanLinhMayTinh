using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebSiteBanLinhKienMayTinh.Helpers;
using WebSiteBanLinhKienMayTinh.Models.Admin;
namespace WebSiteBanLinhKienMayTinh.Areas.Admin.Controllers;

public class OrdersController : AdminControllerBase
{
    public OrdersController(IConfiguration configuration, ILogger<OrdersController> logger)
        : base(configuration, logger) { }

    public IActionResult Index(string? status, string? q)
    {
        var list = new List<AdminOrderListItem>();
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            var sql = @"
                SELECT o.MaOrder, u.HoTen, u.Email, o.NgayDat, o.TongTien, o.TrangThai,
                       ISNULL(o.PhuongThucThanhToan,'COD'),
                       (SELECT COUNT(*) FROM OrderDetails od WHERE od.MaOrder = o.MaOrder)
                FROM Orders o INNER JOIN Users u ON o.MaUser = u.MaUser WHERE 1=1";
            if (!string.IsNullOrWhiteSpace(status)) sql += " AND o.TrangThai = @status";
            if (!string.IsNullOrWhiteSpace(q)) sql += " AND (CAST(o.MaOrder AS NVARCHAR) LIKE @q OR u.HoTen LIKE @q OR u.Email LIKE @q)";
            sql += " ORDER BY o.NgayDat DESC";

            using var cmd = new SqlCommand(sql, conn);
            if (!string.IsNullOrWhiteSpace(status)) cmd.Parameters.AddWithValue("@status", status);
            if (!string.IsNullOrWhiteSpace(q)) cmd.Parameters.AddWithValue("@q", $"%{q}%");

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new AdminOrderListItem
                {
                    MaOrder = reader.GetInt32(0),
                    CustomerName = reader.GetString(1),
                    CustomerEmail = reader.GetString(2),
                    NgayDat = reader.GetDateTime(3),
                    TongTien = reader.GetDecimal(4),
                    TrangThai = reader.GetString(5),
                    PhuongThucThanhToan = reader.GetString(6),
                    SoSanPham = reader.GetInt32(7)
                });
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Admin orders");
            TempData["AdminError"] = "Không thể tải đơn hàng.";
        }

        ViewBag.Status = status;
        ViewBag.Query = q;
        ViewData["Title"] = "Đơn hàng";
        return View(list);
    }

    public IActionResult Detail(int id)
    {
        var vm = new AdminOrderDetailViewModel();
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();

            using (var cmd = new SqlCommand(@"
                SELECT o.MaOrder, u.HoTen, u.Email, o.NgayDat, o.TongTien, o.TrangThai,
                       o.PhuongThucThanhToan, o.MaGiaoDich, o.DiaChiGiao, o.SoDienThoai, o.GhiChu
                FROM Orders o INNER JOIN Users u ON o.MaUser = u.MaUser
                WHERE o.MaOrder = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read()) return RedirectToAction(nameof(Index));
                vm.MaOrder = reader.GetInt32(0);
                vm.CustomerName = reader.GetString(1);
                vm.CustomerEmail = reader.GetString(2);
                vm.NgayDat = reader.GetDateTime(3);
                vm.TongTien = reader.GetDecimal(4);
                vm.TrangThai = reader.GetString(5);
                vm.PhuongThucThanhToan = reader.IsDBNull(6) ? "COD" : reader.GetString(6);
                vm.MaGiaoDich = reader.IsDBNull(7) ? null : reader.GetString(7);
                vm.DiaChiGiao = reader.IsDBNull(8) ? null : reader.GetString(8);
                vm.SoDienThoai = reader.IsDBNull(9) ? null : reader.GetString(9);
                vm.GhiChu = reader.IsDBNull(10) ? null : reader.GetString(10);
            }

            using (var cmd = new SqlCommand(@"
                SELECT p.TenProduct,
                       (SELECT TOP 1 DuongDan FROM Images i WHERE i.MaProduct = p.MaProduct AND i.IsMain = 1),
                       od.SoLuong, od.DonGia
                FROM OrderDetails od INNER JOIN Products p ON od.MaProduct = p.MaProduct
                WHERE od.MaOrder = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    vm.Items.Add(new AdminOrderLineItem
                    {
                        TenProduct = reader.GetString(0),
                        ImageUrl = reader.IsDBNull(1) ? "img/1.jpg" : reader.GetString(1),
                        SoLuong = reader.GetInt32(2),
                        DonGia = reader.GetDecimal(3)
                    });
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Admin order detail");
            TempData["AdminError"] = "Không thể tải chi tiết đơn.";
            return RedirectToAction(nameof(Index));
        }

        ViewData["Title"] = $"Đơn #{id}";
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult UpdateStatus(int id, string trangThai)
    {
        var allowed = new[] { "ChoThanhToan", "ChoXacNhan", "DaGiao", "DaHuy" };
        if (!allowed.Contains(trangThai))
        {
            TempData["AdminError"] = "Trạng thái không hợp lệ.";
            return RedirectToAction(nameof(Detail), new { id });
        }

        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("UPDATE Orders SET TrangThai = @status WHERE MaOrder = @id", conn);
            cmd.Parameters.AddWithValue("@status", trangThai);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            TempData["AdminSuccess"] = $"Đã cập nhật trạng thái: {AdminOrderHelper.FormatStatus(trangThai)}";
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Update order status");
            TempData["AdminError"] = "Không thể cập nhật trạng thái.";
        }
        return RedirectToAction(nameof(Detail), new { id });
    }

}