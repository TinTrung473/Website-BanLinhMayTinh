namespace WebSiteBanLinhKienMayTinh.Models;

public class Product
{
    public int MaProduct { get; set; }
    public string TenProduct { get; set; } = string.Empty;
    public int MaCategory { get; set; }
    public int MaBrand { get; set; }
    public decimal Gia { get; set; }
    public int SoLuongTon { get; set; }
    public string? MoTa { get; set; }
    public string? ImageUrl { get; set; }
    public double DiemTrungBinh { get; set; }
    public int SoDanhGia { get; set; }
}