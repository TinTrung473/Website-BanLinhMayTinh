namespace WebSiteBanLinhKienMayTinh.Helpers;

public static class AdminOrderHelper
{
    public static string FormatStatus(string status) => status switch
    {
        "ChoThanhToan" => "Chờ thanh toán",
        "ChoXacNhan" => "Chờ xác nhận",
        "DaGiao" => "Đã giao",
        "DaHuy" => "Đã hủy",
        _ => status
    };

    public static string StatusBadgeClass(string status) => status switch
    {
        "ChoThanhToan" => "bg-warning text-dark",
        "ChoXacNhan" => "bg-info text-dark",
        "DaGiao" => "bg-success",
        "DaHuy" => "bg-secondary",
        _ => "bg-light text-dark"
    };
}