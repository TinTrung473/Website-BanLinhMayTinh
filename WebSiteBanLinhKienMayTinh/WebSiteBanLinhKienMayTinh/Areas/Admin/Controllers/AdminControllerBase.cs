using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using WebSiteBanLinhKienMayTinh.Helpers;

namespace WebSiteBanLinhKienMayTinh.Areas.Admin.Controllers;

[Area("Admin")]
public abstract class AdminControllerBase : Controller
{
    protected readonly string ConnectionString;
    protected readonly ILogger Logger;

    protected AdminControllerBase(IConfiguration configuration, ILogger logger)
    {
        ConnectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=DESKTOP-U98Q5F2;Database=WebsiteBanLinhKienMayTinh;Trusted_Connection=True;TrustServerCertificate=True;";
        Logger = logger;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!AuthHelper.IsAdmin(HttpContext.Session))
        {
            if (AuthHelper.IsLoggedIn(HttpContext.Session))
            {
                TempData["Message"] = "Tài khoản không có quyền Admin.";
                context.Result = RedirectToAction("Index", "Home", new { area = "" });
            }
            else
            {
                context.Result = RedirectToAction("Login", "Account", new { area = "", returnUrl = context.HttpContext.Request.Path });
            }
            return;
        }

        ViewBag.AdminName = AuthHelper.GetUserName(HttpContext.Session);
        ViewBag.PendingOrders = GetPendingOrderCount();
        base.OnActionExecuting(context);
    }

    protected int GetPendingOrderCount()
    {
        try
        {
            using var conn = new Microsoft.Data.SqlClient.SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new Microsoft.Data.SqlClient.SqlCommand(
                "SELECT COUNT(*) FROM Orders WHERE TrangThai IN (N'ChoXacNhan', N'ChoThanhToan')", conn);
            return (int)cmd.ExecuteScalar()!;
        }
        catch { return 0; }
    }

    protected async Task<string?> SaveImageAsync(IFormFile? file, string folder)
    {
        if (file == null || file.Length == 0) return null;
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext is not ".jpg" and not ".jpeg" and not ".png" and not ".webp") return null;

        var dir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", folder);
        Directory.CreateDirectory(dir);
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var path = Path.Combine(dir, fileName);
        await using var stream = new FileStream(path, FileMode.Create);
        await file.CopyToAsync(stream);
        return $"{folder}/{fileName}";
    }
}