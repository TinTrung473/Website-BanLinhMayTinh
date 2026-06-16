using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebSiteBanLinhKienMayTinh.Models.Admin;
namespace WebSiteBanLinhKienMayTinh.Areas.Admin.Controllers;

public class UsersController : AdminControllerBase
{
    public UsersController(IConfiguration configuration, ILogger<UsersController> logger)
        : base(configuration, logger) { }

    public IActionResult Index(string? q)
    {
        var list = new List<AdminUserListItem>();
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            var sql = @"
                SELECT u.MaUser, u.HoTen, u.Email, u.SoDienThoai, u.VaiTro, u.NgayTao,
                       (SELECT COUNT(*) FROM Orders o WHERE o.MaUser = u.MaUser)
                FROM Users u WHERE 1=1";
            if (!string.IsNullOrWhiteSpace(q)) sql += " AND (u.HoTen LIKE @q OR u.Email LIKE @q)";
            sql += " ORDER BY u.MaUser";

            using var cmd = new SqlCommand(sql, conn);
            if (!string.IsNullOrWhiteSpace(q)) cmd.Parameters.AddWithValue("@q", $"%{q}%");

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(new AdminUserListItem
                {
                    MaUser = reader.GetInt32(0),
                    HoTen = reader.GetString(1),
                    Email = reader.GetString(2),
                    SoDienThoai = reader.IsDBNull(3) ? null : reader.GetString(3),
                    VaiTro = reader.GetString(4),
                    NgayTao = reader.GetDateTime(5),
                    SoDonHang = reader.GetInt32(6)
                });
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Admin users");
            TempData["AdminError"] = "Không thể tải người dùng.";
        }

        ViewBag.Query = q;
        ViewData["Title"] = "Người dùng";
        return View(list);
    }

    public IActionResult Edit(int id)
    {
        var model = Load(id);
        if (model == null) return RedirectToAction(nameof(Index));
        ViewData["Title"] = "Sửa người dùng";
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit(AdminUserFormViewModel model)
    {
        if (!ModelState.IsValid) { ViewData["Title"] = "Sửa người dùng"; return View(model); }

        var currentUserId = Helpers.AuthHelper.GetUserId(HttpContext.Session);
        if (model.MaUser == currentUserId && model.VaiTro != "Admin")
        {
            TempData["AdminError"] = "Không thể tự hạ quyền Admin của chính mình.";
            return RedirectToAction(nameof(Edit), new { id = model.MaUser });
        }

        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand(@"
                UPDATE Users SET HoTen=@name, Email=@email, SoDienThoai=@phone, DiaChi=@addr, VaiTro=@role
                WHERE MaUser=@id", conn);
            cmd.Parameters.AddWithValue("@name", model.HoTen);
            cmd.Parameters.AddWithValue("@email", model.Email);
            cmd.Parameters.AddWithValue("@phone", (object?)model.SoDienThoai ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@addr", (object?)model.DiaChi ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@role", model.VaiTro);
            cmd.Parameters.AddWithValue("@id", model.MaUser);
            cmd.ExecuteNonQuery();
            TempData["AdminSuccess"] = "Đã cập nhật người dùng.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Edit user");
            TempData["AdminError"] = "Không thể cập nhật (email có thể trùng).";
            ViewData["Title"] = "Sửa người dùng";
            return View(model);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        var currentUserId = Helpers.AuthHelper.GetUserId(HttpContext.Session);
        if (id == currentUserId)
        {
            TempData["AdminError"] = "Không thể xóa tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using (var check = new SqlCommand("SELECT COUNT(*) FROM Orders WHERE MaUser=@id", conn))
            {
                check.Parameters.AddWithValue("@id", id);
                if ((int)check.ExecuteScalar()! > 0)
                {
                    TempData["AdminError"] = "Không thể xóa — người dùng có đơn hàng.";
                    return RedirectToAction(nameof(Index));
                }
            }
            using var cmd = new SqlCommand("DELETE FROM Users WHERE MaUser=@id AND VaiTro <> N'Admin'", conn);
            cmd.Parameters.AddWithValue("@id", id);
            if (cmd.ExecuteNonQuery() == 0)
                TempData["AdminError"] = "Không thể xóa tài khoản Admin.";
            else
                TempData["AdminSuccess"] = "Đã xóa người dùng.";
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Delete user");
            TempData["AdminError"] = "Không thể xóa người dùng.";
        }
        return RedirectToAction(nameof(Index));
    }

    private AdminUserFormViewModel? Load(int id)
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand("SELECT HoTen, Email, SoDienThoai, DiaChi, VaiTro FROM Users WHERE MaUser=@id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;
        return new AdminUserFormViewModel
        {
            MaUser = id,
            HoTen = reader.GetString(0),
            Email = reader.GetString(1),
            SoDienThoai = reader.IsDBNull(2) ? null : reader.GetString(2),
            DiaChi = reader.IsDBNull(3) ? null : reader.GetString(3),
            VaiTro = reader.GetString(4)
        };
    }
}