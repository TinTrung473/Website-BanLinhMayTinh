namespace WebSiteBanLinhKienMayTinh.Models;

public class CartItem
{
    public int ProductId { get; set; }
    public string TenProduct { get; set; } = string.Empty;
    public decimal Gia { get; set; }
    public int SoLuong { get; set; }
    public string? ImageUrl { get; set; }
}