namespace WebSiteBanLinhKienMayTinh.Models;

public class PaymentQrViewModel
{
    public int MaOrder { get; set; }
    public string MaGiaoDich { get; set; } = string.Empty;
    public decimal TongTien { get; set; }
    public string QrImageUrl { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public string AccountNo { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public string NoiDungChuyenKhoan { get; set; } = string.Empty;
}