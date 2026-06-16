namespace WebSiteBanLinhKienMayTinh.Models;

public class Brand
{
    public int MaBrand { get; set; }
    public string TenBrand { get; set; } = string.Empty;
    public string? QuocGia { get; set; }
    public string? Website { get; set; }
}