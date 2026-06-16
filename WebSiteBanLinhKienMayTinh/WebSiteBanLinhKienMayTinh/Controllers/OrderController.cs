using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebSiteBanLinhKienMayTinh.Helpers;
using WebSiteBanLinhKienMayTinh.Models;

namespace WebSiteBanLinhKienMayTinh.Controllers;

public class OrderController : Controller
{
    private readonly string _connectionString;
    private readonly ILogger<OrderController> _logger;

    public OrderController(IConfiguration configuration, ILogger<OrderController> logger)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=DESKTOP-U98Q5F2;Database=WebsiteBanLinhKienMayTinh;Trusted_Connection=True;TrustServerCertificate=True;";
        _logger = logger;
    }

    private IActionResult? RequireLogin() =>
        AuthHelper.IsLoggedIn(HttpContext.Session)
            ? null
            : RedirectToAction("Login", "Account", new { returnUrl = Url.Action("MyOrders", "Order") });

    private static string FormatStatus(string status) => status switch
    {
        "ChoThanhToan" => "Chờ thanh toán",
        "ChoXacNhan" => "Chờ xác nhận",
        "DaGiao" => "Đã giao",
        "DaHuy" => "Đã hủy",
        _ => status
    };

    public IActionResult MyOrders()
    {
        var loginCheck = RequireLogin();
        if (loginCheck != null) return loginCheck;

        var userId = AuthHelper.GetUserId(HttpContext.Session)!.Value;
        var orders = new List<OrderSummaryViewModel>();

        try
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(@"
                SELECT o.MaOrder, o.NgayDat, o.TongTien, o.TrangThai, o.PhuongThucThanhToan,
                       (SELECT COUNT(*) FROM OrderDetails od WHERE od.MaOrder = o.MaOrder) AS SoSP
                FROM Orders o
                WHERE o.MaUser = @user
                ORDER BY o.NgayDat DESC", conn);
            cmd.Parameters.AddWithValue("@user", userId);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                orders.Add(new OrderSummaryViewModel
                {
                    MaOrder = reader.GetInt32(0),
                    NgayDat = reader.GetDateTime(1),
                    TongTien = reader.GetDecimal(2),
                    TrangThai = reader.GetString(3),
                    PhuongThucThanhToan = reader.IsDBNull(4) ? "COD" : reader.GetString(4),
                    SoSanPham = reader.GetInt32(5)
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Load orders failed");
            TempData["Message"] = "Không thể tải danh sách đơn hàng.";
        }

        ViewBag.CartCount = GetCartCount();
        ViewData["Title"] = "Đơn hàng của tôi";
        return View(orders);
    }

    public IActionResult Detail(int id)
    {
        var loginCheck = RequireLogin();
        if (loginCheck != null) return loginCheck;

        var userId = AuthHelper.GetUserId(HttpContext.Session)!.Value;
        var vm = new OrderDetailViewModel();

        try
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();

            using (var cmd = new SqlCommand(@"
                SELECT MaOrder, NgayDat, TongTien, TrangThai, PhuongThucThanhToan,
                       DiaChiGiao, SoDienThoai, GhiChu, MaGiaoDich
                FROM Orders WHERE MaOrder = @id AND MaUser = @user", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@user", userId);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read())
                {
                    TempData["Message"] = "Đơn hàng không tồn tại.";
                    return RedirectToAction("MyOrders");
                }
                vm.MaOrder = reader.GetInt32(0);
                vm.NgayDat = reader.GetDateTime(1);
                vm.TongTien = reader.GetDecimal(2);
                vm.TrangThai = reader.GetString(3);
                vm.TrangThaiDisplay = FormatStatus(vm.TrangThai);
                vm.PhuongThucThanhToan = reader.IsDBNull(4) ? "COD" : reader.GetString(4);
                vm.DiaChiGiao = reader.IsDBNull(5) ? null : reader.GetString(5);
                vm.SoDienThoai = reader.IsDBNull(6) ? null : reader.GetString(6);
                vm.GhiChu = reader.IsDBNull(7) ? null : reader.GetString(7);
                vm.MaGiaoDich = reader.IsDBNull(8) ? null : reader.GetString(8);
            }

            using (var cmd = new SqlCommand(@"
                SELECT p.TenProduct,
                       (SELECT TOP 1 DuongDan FROM Images i WHERE i.MaProduct = p.MaProduct AND i.IsMain = 1),
                       od.SoLuong, od.DonGia
                FROM OrderDetails od
                INNER JOIN Products p ON od.MaProduct = p.MaProduct
                WHERE od.MaOrder = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    vm.Items.Add(new OrderLineItem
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
            _logger.LogError(ex, "Load order detail failed");
            TempData["Message"] = "Không thể tải chi tiết đơn hàng.";
            return RedirectToAction("MyOrders");
        }

        ViewBag.CartCount = GetCartCount();
        ViewData["Title"] = $"Đơn hàng #{id}";
        return View(vm);
    }

    private int GetCartCount()
    {
        var cartJson = HttpContext.Session.GetString("Cart");
        if (string.IsNullOrEmpty(cartJson)) return 0;
        return System.Text.Json.JsonSerializer.Deserialize<List<CartItem>>(cartJson)?.Sum(x => x.SoLuong) ?? 0;
    }
}