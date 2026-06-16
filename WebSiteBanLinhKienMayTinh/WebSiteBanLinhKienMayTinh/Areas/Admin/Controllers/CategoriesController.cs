using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebSiteBanLinhKienMayTinh.Models;
using WebSiteBanLinhKienMayTinh.Models.Admin;

namespace WebSiteBanLinhKienMayTinh.Areas.Admin.Controllers;

public class CategoriesController : AdminControllerBase
{
    public CategoriesController(IConfiguration configuration, ILogger<CategoriesController> logger)
        : base(configuration, logger) { }

    public IActionResult Index()
    {
        var list = new List<Category>();
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("SELECT MaCategory, TenCategory, MoTa FROM Categories ORDER BY MaCategory", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new Category
                {
                    MaCategory = reader.GetInt32(0),
                    TenCategory = reader.GetString(1),
                    MoTa = reader.IsDBNull(2) ? null : reader.GetString(2)
                });
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Admin categories");
            TempData["AdminError"] = "Không thể tải danh mục.";
        }

        ViewData["Title"] = "Danh mục";
        return View(list);
    }

    public IActionResult Create()
    {
        ViewData["Title"] = "Thêm danh mục";
        return View(new AdminCategoryFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(AdminCategoryFormViewModel model)
    {
        if (!ModelState.IsValid) { ViewData["Title"] = "Thêm danh mục"; return View(model); }
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("INSERT INTO Categories (TenCategory, MoTa) VALUES (@ten, @moTa)", conn);
            cmd.Parameters.AddWithValue("@ten", model.TenCategory);
            cmd.Parameters.AddWithValue("@moTa", (object?)model.MoTa ?? DBNull.Value);
            cmd.ExecuteNonQuery();
            TempData["AdminSuccess"] = "Đã thêm danh mục.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Create category");
            TempData["AdminError"] = "Không thể thêm danh mục.";
            ViewData["Title"] = "Thêm danh mục";
            return View(model);
        }
    }

    public IActionResult Edit(int id)
    {
        var model = Load(id);
        if (model == null) return RedirectToAction(nameof(Index));
        ViewData["Title"] = "Sửa danh mục";
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit(AdminCategoryFormViewModel model)
    {
        if (!ModelState.IsValid) { ViewData["Title"] = "Sửa danh mục"; return View(model); }
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("UPDATE Categories SET TenCategory=@ten, MoTa=@moTa WHERE MaCategory=@id", conn);
            cmd.Parameters.AddWithValue("@ten", model.TenCategory);
            cmd.Parameters.AddWithValue("@moTa", (object?)model.MoTa ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@id", model.MaCategory);
            cmd.ExecuteNonQuery();
            TempData["AdminSuccess"] = "Đã cập nhật danh mục.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Edit category");
            TempData["AdminError"] = "Không thể cập nhật.";
            ViewData["Title"] = "Sửa danh mục";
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
            using (var check = new SqlCommand("SELECT COUNT(*) FROM Products WHERE MaCategory=@id", conn))
            {
                check.Parameters.AddWithValue("@id", id);
                if ((int)check.ExecuteScalar()! > 0)
                {
                    TempData["AdminError"] = "Không thể xóa — danh mục còn sản phẩm.";
                    return RedirectToAction(nameof(Index));
                }
            }
            using var cmd = new SqlCommand("DELETE FROM Categories WHERE MaCategory=@id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            TempData["AdminSuccess"] = "Đã xóa danh mục.";
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Delete category");
            TempData["AdminError"] = "Không thể xóa danh mục.";
        }
        return RedirectToAction(nameof(Index));
    }

    private AdminCategoryFormViewModel? Load(int id)
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand("SELECT TenCategory, MoTa FROM Categories WHERE MaCategory=@id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;
        return new AdminCategoryFormViewModel
        {
            MaCategory = id,
            TenCategory = reader.GetString(0),
            MoTa = reader.IsDBNull(1) ? null : reader.GetString(1)
        };
    }
}