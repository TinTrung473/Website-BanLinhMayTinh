using Microsoft.Data.SqlClient;
using WebSiteBanLinhKienMayTinh.Helpers;
using WebSiteBanLinhKienMayTinh.Models.Admin;

namespace WebSiteBanLinhKienMayTinh.Services;

public class AdminStatsService : IAdminStatsService
{
    private readonly string _connectionString;

    public AdminStatsService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=DESKTOP-U98Q5F2;Database=WebsiteBanLinhKienMayTinh;Trusted_Connection=True;TrustServerCertificate=True;";
    }

    public DashboardViewModel GetDashboard()
    {
        var vm = new DashboardViewModel();
        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        vm.RevenueToday = ScalarDecimal(conn,
            "SELECT ISNULL(SUM(TongTien),0) FROM Orders WHERE CAST(NgayDat AS DATE) = CAST(GETDATE() AS DATE) AND TrangThai = N'DaGiao'");
        vm.RevenueMonth = ScalarDecimal(conn,
            "SELECT ISNULL(SUM(TongTien),0) FROM Orders WHERE MONTH(NgayDat)=MONTH(GETDATE()) AND YEAR(NgayDat)=YEAR(GETDATE()) AND TrangThai = N'DaGiao'");
        vm.PendingOrders = ScalarInt(conn,
            "SELECT COUNT(*) FROM Orders WHERE TrangThai IN (N'ChoXacNhan', N'ChoThanhToan')");
        vm.TotalProducts = ScalarInt(conn, "SELECT COUNT(*) FROM Products WHERE TrangThai = N'Active'");
        vm.LowStockProducts = ScalarInt(conn, "SELECT COUNT(*) FROM Products WHERE SoLuongTon < 10 AND TrangThai = N'Active'");
        vm.TotalCustomers = ScalarInt(conn, "SELECT COUNT(*) FROM Users WHERE VaiTro = N'Customer'");
        vm.TotalReviews = ScalarInt(conn, "SELECT COUNT(*) FROM Reviews");

        using var cmd = new SqlCommand(@"
            SELECT TOP 8 o.MaOrder, u.HoTen, o.NgayDat, o.TongTien, o.TrangThai
            FROM Orders o INNER JOIN Users u ON o.MaUser = u.MaUser
            ORDER BY o.NgayDat DESC", conn);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            vm.RecentOrders.Add(new RecentOrderRow
            {
                MaOrder = reader.GetInt32(0),
                CustomerName = reader.GetString(1),
                NgayDat = reader.GetDateTime(2),
                TongTien = reader.GetDecimal(3),
                TrangThai = reader.GetString(4)
            });
        }

        return vm;
    }

    public ChartDataViewModel GetChartData()
    {
        var vm = new ChartDataViewModel();
        using var conn = new SqlConnection(_connectionString);
        conn.Open();

        using (var cmd = new SqlCommand(@"
            SELECT CAST(NgayDat AS DATE) AS Ngay, ISNULL(SUM(TongTien),0)
            FROM Orders WHERE NgayDat >= DATEADD(DAY,-30,GETDATE()) AND TrangThai = N'DaGiao'
            GROUP BY CAST(NgayDat AS DATE) ORDER BY Ngay", conn))
        using (var reader = cmd.ExecuteReader())
        {
            while (reader.Read())
            {
                vm.Labels.Add(reader.GetDateTime(0).ToString("dd/MM"));
                vm.RevenueSeries.Add(reader.GetDecimal(1));
            }
        }

        using (var cmd = new SqlCommand("SELECT TrangThai, COUNT(*) FROM Orders GROUP BY TrangThai", conn))
        using (var reader = cmd.ExecuteReader())
        {
            while (reader.Read())
            {
                vm.StatusLabels.Add(AdminOrderHelper.FormatStatus(reader.GetString(0)));
                vm.StatusCounts.Add(reader.GetInt32(1));
            }
        }

        using (var cmd = new SqlCommand(@"
            SELECT TOP 8 p.TenProduct, SUM(od.SoLuong)
            FROM OrderDetails od INNER JOIN Products p ON od.MaProduct = p.MaProduct
            GROUP BY p.TenProduct ORDER BY SUM(od.SoLuong) DESC", conn))
        using (var reader = cmd.ExecuteReader())
        {
            while (reader.Read())
            {
                var name = reader.GetString(0);
                vm.TopProductLabels.Add(name.Length > 25 ? name[..25] + "…" : name);
                vm.TopProductQty.Add(reader.GetInt32(1));
            }
        }

        using (var cmd = new SqlCommand(@"
            SELECT c.TenCategory, ISNULL(SUM(od.SoLuong * od.DonGia),0)
            FROM OrderDetails od
            INNER JOIN Products p ON od.MaProduct = p.MaProduct
            INNER JOIN Categories c ON p.MaCategory = c.MaCategory
            GROUP BY c.TenCategory ORDER BY SUM(od.SoLuong * od.DonGia) DESC", conn))
        using (var reader = cmd.ExecuteReader())
        {
            while (reader.Read())
            {
                vm.CategoryLabels.Add(reader.GetString(0));
                vm.CategoryRevenue.Add(reader.GetDecimal(1));
            }
        }

        return vm;
    }

    private static decimal ScalarDecimal(SqlConnection conn, string sql)
    {
        using var cmd = new SqlCommand(sql, conn);
        return Convert.ToDecimal(cmd.ExecuteScalar());
    }

    private static int ScalarInt(SqlConnection conn, string sql)
    {
        using var cmd = new SqlCommand(sql, conn);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }
}