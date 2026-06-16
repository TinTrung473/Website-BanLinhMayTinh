using Microsoft.AspNetCore.Mvc;
using WebSiteBanLinhKienMayTinh.Services;

namespace WebSiteBanLinhKienMayTinh.Areas.Admin.Controllers;

public class DashboardController : AdminControllerBase
{
    private readonly IAdminStatsService _stats;

    public DashboardController(IConfiguration configuration, ILogger<DashboardController> logger, IAdminStatsService stats)
        : base(configuration, logger) => _stats = stats;

    public IActionResult Index()
    {
        ViewData["Title"] = "Bảng điều khiển";
        return View(_stats.GetDashboard());
    }

    [HttpGet]
    public IActionResult ChartData() => Json(_stats.GetChartData());
}