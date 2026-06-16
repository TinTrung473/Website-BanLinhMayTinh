namespace WebSiteBanLinhKienMayTinh.Models;

public class ProductDetailViewModel
{
    public Product Product { get; set; } = new();
    public List<Review> Reviews { get; set; } = new();
    public double DiemTrungBinh { get; set; }
    public int SoDanhGia { get; set; }
    public bool IsLoggedIn { get; set; }
    public ReviewViewModel NewReview { get; set; } = new();
}