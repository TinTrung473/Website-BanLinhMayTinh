using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebSiteBanLinhKienMayTinh.Models;
using WebSiteBanLinhKienMayTinh.Models.Admin;

namespace WebSiteBanLinhKienMayTinh.Areas.Admin.Controllers;

public class BannersController : AdminControllerBase
{
    public BannersController(IConfiguration configuration, ILogger<BannersController> logger)
        : base(configuration, logger) { }

    public IActionResult Index()
    {
        var list = new List<Banner>();
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("SELECT MaBanner, DuongDan, TieuDe, MoTa, Link, ThuTu FROM Banners ORDER BY ThuTu", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Banner
                {
                    MaBanner = reader.GetInt32(0),
                    DuongDan = reader.GetString(1),
                    TieuDe = reader.IsDBNull(2) ? null : reader.GetString(2),
                    MoTa = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Link = reader.IsDBNull(4) ? null : reader.GetString(4),
                    ThuTu = reader.GetInt32(5)
                });
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Admin banners");
            TempData["AdminError"] = "Không thể tải banner.";
        }

        ViewData["Title"] = "Banner";
        return View(list);
    }

    public IActionResult Create()
    {
        ViewData["Title"] = "Thêm banner";
        return View(new AdminBannerFormViewModel { ThuTu = 0 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminBannerFormViewModel model)
    {
        var path = await SaveImageAsync(model.ImageFile, "img/banner");
        if (path == null && string.IsNullOrEmpty(model.DuongDan))
        {
            ModelState.AddModelError("", "Vui lòng chọn ảnh banner.");
            ViewData["Title"] = "Thêm banner";
            return View(model);
        }

        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand(@"
                INSERT INTO Banners (DuongDan, TieuDe, MoTa, Link, ThuTu)
                VALUES (@path, @title, @desc, @link, @order)", conn);
            cmd.Parameters.AddWithValue("@path", path ?? model.DuongDan);
            cmd.Parameters.AddWithValue("@title", (object?)model.TieuDe ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@desc", (object?)model.MoTa ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@link", (object?)model.Link ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@order", model.ThuTu);
            cmd.ExecuteNonQuery();
            TempData["AdminSuccess"] = "Đã thêm banner.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Create banner");
            TempData["AdminError"] = "Không thể thêm banner.";
            ViewData["Title"] = "Thêm banner";
            return View(model);
        }
    }

    public IActionResult Edit(int id)
    {
        var model = Load(id);
        if (model == null) return RedirectToAction(nameof(Index));
        ViewData["Title"] = "Sửa banner";
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AdminBannerFormViewModel model)
    {
        try
        {
            var path = await SaveImageAsync(model.ImageFile, "img/banner") ?? model.DuongDan;
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand(@"
                UPDATE Banners SET DuongDan=@path, TieuDe=@title, MoTa=@desc, Link=@link, ThuTu=@order
                WHERE MaBanner=@id", conn);
            cmd.Parameters.AddWithValue("@path", path);
            cmd.Parameters.AddWithValue("@title", (object?)model.TieuDe ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@desc", (object?)model.MoTa ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@link", (object?)model.Link ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@order", model.ThuTu);
            cmd.Parameters.AddWithValue("@id", model.MaBanner);
            cmd.ExecuteNonQuery();
            TempData["AdminSuccess"] = "Đã cập nhật banner.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Edit banner");
            TempData["AdminError"] = "Không thể cập nhật banner.";
            ViewData["Title"] = "Sửa banner";
            return View(model);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("DELETE FROM Banners WHERE MaBanner=@id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            TempData["AdminSuccess"] = "Đã xóa banner.";
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Delete banner");
            TempData["AdminError"] = "Không thể xóa banner.";
        }
        return RedirectToAction(nameof(Index));
    }

    private AdminBannerFormViewModel? Load(int id)
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand("SELECT DuongDan, TieuDe, MoTa, Link, ThuTu FROM Banners WHERE MaBanner=@id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;
        return new AdminBannerFormViewModel
        {
            MaBanner = id,
            DuongDan = reader.GetString(0),
            TieuDe = reader.IsDBNull(1) ? null : reader.GetString(1),
            MoTa = reader.IsDBNull(2) ? null : reader.GetString(2),
            Link = reader.IsDBNull(3) ? null : reader.GetString(3),
            ThuTu = reader.GetInt32(4)
        };
    }
}