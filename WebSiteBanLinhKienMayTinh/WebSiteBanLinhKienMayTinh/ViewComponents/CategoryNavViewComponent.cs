using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebSiteBanLinhKienMayTinh.Models;

namespace WebSiteBanLinhKienMayTinh.ViewComponents;

public class CategoryNavViewComponent : ViewComponent
{
    private readonly string _connectionString;

    public CategoryNavViewComponent(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=DESKTOP-U98Q5F2;Database=WebsiteBanLinhKienMayTinh;Trusted_Connection=True;TrustServerCertificate=True;";
    }

    public IViewComponentResult Invoke()
    {
        var categories = new List<Category>();
        try
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT MaCategory, TenCategory, MoTa FROM Categories ORDER BY MaCategory", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                categories.Add(new Category
                {
                    MaCategory = reader.GetInt32(0),
                    TenCategory = reader.GetString(1),
                    MoTa = reader.IsDBNull(2) ? null : reader.GetString(2)
                });
            }
        }
        catch
        {
            categories = new List<Category>
            {
                new() { MaCategory = 1, TenCategory = "CPU - Bộ xử lý" },
                new() { MaCategory = 2, TenCategory = "Bo mạch chủ" },
                new() { MaCategory = 3, TenCategory = "RAM - Bộ nhớ" },
                new() { MaCategory = 4, TenCategory = "Card đồ họa - VGA" }
            };
        }

        return View(categories);
    }
}