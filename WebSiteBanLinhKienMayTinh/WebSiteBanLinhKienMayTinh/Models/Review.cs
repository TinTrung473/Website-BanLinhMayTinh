namespace WebSiteBanLinhKienMayTinh.Models;

public class Review
{
    public int MaReview { get; set; }
    public int MaProduct { get; set; }
    public int MaUser { get; set; }
    public int DiemDanhGia { get; set; }
    public string NoiDung { get; set; } = string.Empty;
    public DateTime NgayDanhGia { get; set; }
    public string? TenNguoiDanhGia { get; set; }
}