using WebSiteBanLinhKienMayTinh.Models.Admin;

namespace WebSiteBanLinhKienMayTinh.Services;

public interface IExcelService
{
    byte[] ExportProducts();
    byte[] ExportOrders(DateTime? from, DateTime? to);
    byte[] ExportUsers();
    ExcelImportResult ImportProducts(Stream stream);
}