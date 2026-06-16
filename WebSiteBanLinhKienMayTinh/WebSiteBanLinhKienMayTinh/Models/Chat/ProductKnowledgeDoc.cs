namespace WebSiteBanLinhKienMayTinh.Models.Chat;

public class ProductKnowledgeDoc
{
    public int MaProduct { get; set; }
    public string TenProduct { get; set; } = string.Empty;
    public string TenCategory { get; set; } = string.Empty;
    public string TenBrand { get; set; } = string.Empty;
    public decimal Gia { get; set; }
    public int SoLuongTon { get; set; }
    public string MoTa { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public double[] Vector { get; set; } = Array.Empty<double>();
}