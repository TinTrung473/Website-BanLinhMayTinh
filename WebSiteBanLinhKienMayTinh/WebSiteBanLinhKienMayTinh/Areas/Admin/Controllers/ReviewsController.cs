using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebSiteBanLinhKienMayTinh.Models.Admin;

namespace WebSiteBanLinhKienMayTinh.Areas.Admin.Controllers;

public class ReviewsController : AdminControllerBase
{
    public ReviewsController(IConfiguration configuration, ILogger<ReviewsController> logger)
        : base(configuration, logger) { }

    public IActionResult Index(int? productId)
    {
        var list = new List<AdminReviewListItem>();
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            var sql = @"
                SELECT r.MaReview, p.TenProduct, u.HoTen, r.DiemDanhGia, r.NoiDung, r.NgayDanhGia
                FROM Reviews r
                INNER JOIN Products p ON r.MaProduct = p.MaProduct
                INNER JOIN Users u ON r.MaUser = u.MaUser
                WHERE 1=1";
            if (productId.HasValue) sql += " AND r.MaProduct = @pid";
            sql += " ORDER BY r.NgayDanhGia DESC";

            using var cmd = new SqlCommand(sql, conn);
            if (productId.HasValue) cmd.Parameters.AddWithValue("@pid", productId.Value);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new AdminReviewListItem
                {
                    MaReview = reader.GetInt32(0),
                    TenProduct = reader.GetString(1),
                    TenNguoiDanhGia = reader.GetString(2),
                    DiemDanhGia = reader.GetInt32(3),
                    NoiDung = reader.GetString(4),
                    NgayDanhGia = reader.GetDateTime(5)
                });
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Admin reviews");
            TempData["AdminError"] = "Không thể tải đánh giá (bảng Reviews có thể chưa tồn tại).";
        }

        ViewBag.ProductId = productId;
        ViewData["Title"] = "Đánh giá";
        return View(list);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("DELETE FROM Reviews WHERE MaReview = @id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            TempData["AdminSuccess"] = "Đã xóa đánh giá.";
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Delete review");
            TempData["AdminError"] = "Không thể xóa đánh giá.";
        }
        return RedirectToAction(nameof(Index));
    }
}