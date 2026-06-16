namespace WebSiteBanLinhKienMayTinh.Models;

public class OrderSummaryViewModel
{
    public int MaOrder { get; set; }
    public DateTime NgayDat { get; set; }
    public decimal TongTien { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public string? PhuongThucThanhToan { get; set; }
    public int SoSanPham { get; set; }
}

public class OrderDetailViewModel
{
    public int MaOrder { get; set; }
    public DateTime NgayDat { get; set; }
    public decimal TongTien { get; set; }
    public string TrangThai { get; set; } = string.Empty;
    public string TrangThaiDisplay { get; set; } = string.Empty;
    public string? PhuongThucThanhToan { get; set; }
    public string? DiaChiGiao { get; set; }
    public string? SoDienThoai { get; set; }
    public string? GhiChu { get; set; }
    public string? MaGiaoDich { get; set; }
    public List<OrderLineItem> Items { get; set; } = new();
}

public class OrderLineItem
{
    public string TenProduct { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal ThanhTien => DonGia * SoLuong;
}