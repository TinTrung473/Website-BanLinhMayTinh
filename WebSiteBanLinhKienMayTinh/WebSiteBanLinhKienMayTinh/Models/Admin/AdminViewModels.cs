using System.ComponentModel.DataAnnotations;

namespace WebSiteBanLinhKienMayTinh.Models.Admin;

public class DashboardViewModel
{
    public decimal RevenueToday { get; set; }
    public decimal RevenueMonth { get; set; }
    public int PendingOrders { get; set; }
    public int TotalProducts { get; set; }
    public int LowStockProducts { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalReviews { get; set; }
    public List<RecentOrderRow> RecentOrders { get; set; } = new();
}

public class RecentOrderRow
{
    public int MaOrder { get; set; }
    public string CustomerName { get; set; } = "";
    public DateTime NgayDat { get; set; }
    public decimal TongTien { get; set; }
    public string TrangThai { get; set; } = "";
}

public class ChartDataViewModel
{
    public List<string> Labels { get; set; } = new();
    public List<decimal> RevenueSeries { get; set; } = new();
    public List<string> StatusLabels { get; set; } = new();
    public List<int> StatusCounts { get; set; } = new();
    public List<string> TopProductLabels { get; set; } = new();
    public List<int> TopProductQty { get; set; } = new();
    public List<string> CategoryLabels { get; set; } = new();
    public List<decimal> CategoryRevenue { get; set; } = new();
}

public class AdminProductListItem
{
    public int MaProduct { get; set; }
    public string TenProduct { get; set; } = "";
    public string TenCategory { get; set; } = "";
    public string TenBrand { get; set; } = "";
    public decimal Gia { get; set; }
    public int SoLuongTon { get; set; }
    public string TrangThai { get; set; } = "";
    public string? ImageUrl { get; set; }
}

public class AdminProductFormViewModel
{
    public int MaProduct { get; set; }

    [Required(ErrorMessage = "Tên sản phẩm bắt buộc")]
    [StringLength(250)]
    public string TenProduct { get; set; } = "";

    [Required]
    public int MaCategory { get; set; }

    [Required]
    public int MaBrand { get; set; }

    [Required]
    [Range(0, double.MaxValue)]
    public decimal Gia { get; set; }

    [Required]
    [Range(0, int.MaxValue)]
    public int SoLuongTon { get; set; }

    public string? MoTa { get; set; }

    public string TrangThai { get; set; } = "Active";

    public string? CurrentImageUrl { get; set; }

    public IFormFile? ImageFile { get; set; }
}

public class AdminCategoryFormViewModel
{
    public int MaCategory { get; set; }

    [Required]
    [StringLength(100)]
    public string TenCategory { get; set; } = "";

    public string? MoTa { get; set; }
}

public class AdminBrandFormViewModel
{
    public int MaBrand { get; set; }

    [Required]
    [StringLength(100)]
    public string TenBrand { get; set; } = "";

    public string? QuocGia { get; set; }
    public string? Website { get; set; }
}

public class AdminBannerFormViewModel
{
    public int MaBanner { get; set; }

    [Required]
    public string DuongDan { get; set; } = "";

    public string? TieuDe { get; set; }
    public string? MoTa { get; set; }
    public string? Link { get; set; }
    public int ThuTu { get; set; }
    public IFormFile? ImageFile { get; set; }
}

public class AdminOrderListItem
{
    public int MaOrder { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerEmail { get; set; } = "";
    public DateTime NgayDat { get; set; }
    public decimal TongTien { get; set; }
    public string TrangThai { get; set; } = "";
    public string PhuongThucThanhToan { get; set; } = "";
    public int SoSanPham { get; set; }
}

public class AdminOrderDetailViewModel
{
    public int MaOrder { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerEmail { get; set; } = "";
    public DateTime NgayDat { get; set; }
    public decimal TongTien { get; set; }
    public string TrangThai { get; set; } = "";
    public string? PhuongThucThanhToan { get; set; }
    public string? MaGiaoDich { get; set; }
    public string? DiaChiGiao { get; set; }
    public string? SoDienThoai { get; set; }
    public string? GhiChu { get; set; }
    public List<AdminOrderLineItem> Items { get; set; } = new();
}

public class AdminOrderLineItem
{
    public string TenProduct { get; set; } = "";
    public string? ImageUrl { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
}

public class AdminUserListItem
{
    public int MaUser { get; set; }
    public string HoTen { get; set; } = "";
    public string Email { get; set; } = "";
    public string? SoDienThoai { get; set; }
    public string VaiTro { get; set; } = "";
    public DateTime NgayTao { get; set; }
    public int SoDonHang { get; set; }
}

public class AdminUserFormViewModel
{
    public int MaUser { get; set; }

    [Required]
    public string HoTen { get; set; } = "";

    [Required, EmailAddress]
    public string Email { get; set; } = "";

    public string? SoDienThoai { get; set; }
    public string? DiaChi { get; set; }

    [Required]
    public string VaiTro { get; set; } = "Customer";
}

public class AdminReviewListItem
{
    public int MaReview { get; set; }
    public string TenProduct { get; set; } = "";
    public string TenNguoiDanhGia { get; set; } = "";
    public int DiemDanhGia { get; set; }
    public string NoiDung { get; set; } = "";
    public DateTime NgayDanhGia { get; set; }
}

public class ExcelImportResult
{
    public int SuccessCount { get; set; }
    public int ErrorCount { get; set; }
    public List<string> Errors { get; set; } = new();
}