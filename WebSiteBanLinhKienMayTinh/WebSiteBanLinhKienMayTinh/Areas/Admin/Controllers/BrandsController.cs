using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebSiteBanLinhKienMayTinh.Models;
using WebSiteBanLinhKienMayTinh.Models.Admin;

namespace WebSiteBanLinhKienMayTinh.Areas.Admin.Controllers;

public class BrandsController : AdminControllerBase
{
    public BrandsController(IConfiguration configuration, ILogger<BrandsController> logger)
        : base(configuration, logger) { }

    public IActionResult Index()
    {
        var list = new List<Brand>();
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("SELECT MaBrand, TenBrand, QuocGia, Website FROM Brands ORDER BY MaBrand", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Brand
                {
                    MaBrand = reader.GetInt32(0),
                    TenBrand = reader.GetString(1),
                    QuocGia = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Website = reader.IsDBNull(3) ? null : reader.GetString(3)
                });
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Admin brands");
            TempData["AdminError"] = "Không thể tải thương hiệu.";
        }

        ViewData["Title"] = "Thương hiệu";
        return View(list);
    }

    public IActionResult Create()
    {
        ViewData["Title"] = "Thêm thương hiệu";
        return View(new AdminBrandFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(AdminBrandFormViewModel model)
    {
        if (!ModelState.IsValid) { ViewData["Title"] = "Thêm thương hiệu"; return View(model); }
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("INSERT INTO Brands (TenBrand, QuocGia, Website) VALUES (@ten, @qg, @web)", conn);
            cmd.Parameters.AddWithValue("@ten", model.TenBrand);
            cmd.Parameters.AddWithValue("@qg", (object?)model.QuocGia ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@web", (object?)model.Website ?? DBNull.Value);
            cmd.ExecuteNonQuery();
            TempData["AdminSuccess"] = "Đã thêm thương hiệu.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Create brand");
            TempData["AdminError"] = "Không thể thêm thương hiệu.";
            ViewData["Title"] = "Thêm thương hiệu";
            return View(model);
        }
    }

    public IActionResult Edit(int id)
    {
        var model = Load(id);
        if (model == null) return RedirectToAction(nameof(Index));
        ViewData["Title"] = "Sửa thương hiệu";
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit(AdminBrandFormViewModel model)
    {
        if (!ModelState.IsValid) { ViewData["Title"] = "Sửa thương hiệu"; return View(model); }
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("UPDATE Brands SET TenBrand=@ten, QuocGia=@qg, Website=@web WHERE MaBrand=@id", conn);
            cmd.Parameters.AddWithValue("@ten", model.TenBrand);
            cmd.Parameters.AddWithValue("@qg", (object?)model.QuocGia ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@web", (object?)model.Website ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@id", model.MaBrand);
            cmd.ExecuteNonQuery();
            TempData["AdminSuccess"] = "Đã cập nhật thương hiệu.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Edit brand");
            TempData["AdminError"] = "Không thể cập nhật.";
            ViewData["Title"] = "Sửa thương hiệu";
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
            using (var check = new SqlCommand("SELECT COUNT(*) FROM Products WHERE MaBrand=@id", conn))
            {
                check.Parameters.AddWithValue("@id", id);
                if ((int)check.ExecuteScalar()! > 0)
                {
                    TempData["AdminError"] = "Không thể xóa — thương hiệu còn sản phẩm.";
                    return RedirectToAction(nameof(Index));
                }
            }
            using var cmd = new SqlCommand("DELETE FROM Brands WHERE MaBrand=@id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            TempData["AdminSuccess"] = "Đã xóa thương hiệu.";
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Delete brand");
            TempData["AdminError"] = "Không thể xóa thương hiệu.";
        }
        return RedirectToAction(nameof(Index));
    }

    private AdminBrandFormViewModel? Load(int id)
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand("SELECT TenBrand, QuocGia, Website FROM Brands WHERE MaBrand=@id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;
        return new AdminBrandFormViewModel
        {
            MaBrand = id,
            TenBrand = reader.GetString(0),
            QuocGia = reader.IsDBNull(1) ? null : reader.GetString(1),
            Website = reader.IsDBNull(2) ? null : reader.GetString(2)
        };
    }
}