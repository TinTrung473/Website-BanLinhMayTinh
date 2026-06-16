namespace WebSiteBanLinhKienMayTinh.Models;

public class Banner
{
    public int MaBanner { get; set; }
    public string DuongDan { get; set; } = string.Empty;
    public string? TieuDe { get; set; }
    public string? MoTa { get; set; }
    public string? Link { get; set; }
    public int ThuTu { get; set; }
}