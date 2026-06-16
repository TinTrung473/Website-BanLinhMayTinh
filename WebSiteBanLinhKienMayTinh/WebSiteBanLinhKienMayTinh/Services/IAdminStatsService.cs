using WebSiteBanLinhKienMayTinh.Models.Admin;

namespace WebSiteBanLinhKienMayTinh.Services;

public interface IAdminStatsService
{
    DashboardViewModel GetDashboard();
    ChartDataViewModel GetChartData();
}