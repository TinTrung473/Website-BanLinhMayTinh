using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebSiteBanLinhKienMayTinh.Models;
using WebSiteBanLinhKienMayTinh.Models.Admin;
using WebSiteBanLinhKienMayTinh.Services;

namespace WebSiteBanLinhKienMayTinh.Areas.Admin.Controllers;

public class ProductsController : AdminControllerBase
{
    private readonly IExcelService _excel;

    public ProductsController(IConfiguration configuration, ILogger<ProductsController> logger, IExcelService excel)
        : base(configuration, logger) => _excel = excel;

    public IActionResult Index(string? q, int? categoryId, int page = 1)
    {
        const int pageSize = 15;
        page = Math.Max(1, page);
        var items = new List<AdminProductListItem>();
        var total = 0;

        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            var where = "WHERE 1=1";
            if (!string.IsNullOrWhiteSpace(q)) where += " AND p.TenProduct LIKE @q";
            if (categoryId.HasValue) where += " AND p.MaCategory = @cat";

            using (var countCmd = new SqlCommand($"SELECT COUNT(*) FROM Products p {where}", conn))
            {
                if (!string.IsNullOrWhiteSpace(q)) countCmd.Parameters.AddWithValue("@q", $"%{q}%");
                if (categoryId.HasValue) countCmd.Parameters.AddWithValue("@cat", categoryId.Value);
                total = (int)countCmd.ExecuteScalar()!;
            }

            var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            if (page > totalPages) page = totalPages;
            var offset = (page - 1) * pageSize;

            var sql = $@"
                SELECT p.MaProduct, p.TenProduct, c.TenCategory, b.TenBrand, p.Gia, p.SoLuongTon, p.TrangThai,
                       (SELECT TOP 1 DuongDan FROM Images i WHERE i.MaProduct = p.MaProduct AND i.IsMain = 1)
                FROM Products p
                INNER JOIN Categories c ON p.MaCategory = c.MaCategory
                INNER JOIN Brands b ON p.MaBrand = b.MaBrand
                {where}
                ORDER BY p.MaProduct DESC
                OFFSET @offset ROWS FETCH NEXT @size ROWS ONLY";

            using (var cmd = new SqlCommand(sql, conn))
            {
                if (!string.IsNullOrWhiteSpace(q)) cmd.Parameters.AddWithValue("@q", $"%{q}%");
                if (categoryId.HasValue) cmd.Parameters.AddWithValue("@cat", categoryId.Value);
                cmd.Parameters.AddWithValue("@offset", offset);
                cmd.Parameters.AddWithValue("@size", pageSize);

                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    items.Add(new AdminProductListItem
                    {
                        MaProduct = reader.GetInt32(0),
                        TenProduct = reader.GetString(1),
                        TenCategory = reader.GetString(2),
                        TenBrand = reader.GetString(3),
                        Gia = reader.GetDecimal(4),
                        SoLuongTon = reader.GetInt32(5),
                        TrangThai = reader.GetString(6),
                        ImageUrl = reader.IsDBNull(7) ? "img/1.jpg" : reader.GetString(7)
                    });
                }
            }

            ViewBag.Categories = LoadCategories(conn);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Admin products list, retrying simplified query");
            try
            {
                items = LoadAdminProductsFallback(q, categoryId, page, pageSize, out total, out page);
                ViewBag.Categories = LoadCategoriesStandalone();
            }
            catch (Exception retryEx)
            {
                Logger.LogError(retryEx, "Admin products fallback failed");
                TempData["AdminError"] = "Không thể tải danh sách sản phẩm. Kiểm tra kết nối SQL Server.";
            }
        }

        ViewBag.Query = q;
        ViewBag.CategoryId = categoryId;
        ViewBag.Page = page;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(total / 15.0));
        ViewBag.Total = total;
        ViewData["Title"] = "Quản lý sản phẩm";
        return View(items);
    }

    public IActionResult Create()
    {
        ViewData["Title"] = "Thêm sản phẩm";
        LoadLookups();
        return View(new AdminProductFormViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminProductFormViewModel model)
    {
        if (!ModelState.IsValid) { LoadLookups(); ViewData["Title"] = "Thêm sản phẩm"; return View(model); }

        try
        {
            var imagePath = await SaveImageAsync(model.ImageFile, "img/products") ?? "img/1.jpg";
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            int productId;
            using (var cmd = new SqlCommand(@"
                INSERT INTO Products (TenProduct, MaCategory, MaBrand, Gia, SoLuongTon, MoTa, TrangThai)
                VALUES (@ten, @cat, @brand, @gia, @ton, @moTa, @status);
                SELECT SCOPE_IDENTITY();", conn))
            {
                cmd.Parameters.AddWithValue("@ten", model.TenProduct);
                cmd.Parameters.AddWithValue("@cat", model.MaCategory);
                cmd.Parameters.AddWithValue("@brand", model.MaBrand);
                cmd.Parameters.AddWithValue("@gia", model.Gia);
                cmd.Parameters.AddWithValue("@ton", model.SoLuongTon);
                cmd.Parameters.AddWithValue("@moTa", (object?)model.MoTa ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@status", model.TrangThai);
                productId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            using (var imgCmd = new SqlCommand(
                "INSERT INTO Images (MaProduct, DuongDan, IsMain) VALUES (@p, @path, 1)", conn))
            {
                imgCmd.Parameters.AddWithValue("@p", productId);
                imgCmd.Parameters.AddWithValue("@path", imagePath);
                imgCmd.ExecuteNonQuery();
            }

            TempData["AdminSuccess"] = "Đã thêm sản phẩm thành công.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Create product");
            TempData["AdminError"] = "Không thể thêm sản phẩm.";
            LoadLookups();
            ViewData["Title"] = "Thêm sản phẩm";
            return View(model);
        }
    }

    public IActionResult Edit(int id)
    {
        var model = LoadProductForm(id);
        if (model == null) return RedirectToAction(nameof(Index));
        ViewData["Title"] = "Sửa sản phẩm";
        LoadLookups();
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AdminProductFormViewModel model)
    {
        if (!ModelState.IsValid) { LoadLookups(); ViewData["Title"] = "Sửa sản phẩm"; return View(model); }

        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using (var cmd = new SqlCommand(@"
                UPDATE Products SET TenProduct=@ten, MaCategory=@cat, MaBrand=@brand,
                Gia=@gia, SoLuongTon=@ton, MoTa=@moTa, TrangThai=@status
                WHERE MaProduct=@id", conn))
            {
                cmd.Parameters.AddWithValue("@ten", model.TenProduct);
                cmd.Parameters.AddWithValue("@cat", model.MaCategory);
                cmd.Parameters.AddWithValue("@brand", model.MaBrand);
                cmd.Parameters.AddWithValue("@gia", model.Gia);
                cmd.Parameters.AddWithValue("@ton", model.SoLuongTon);
                cmd.Parameters.AddWithValue("@moTa", (object?)model.MoTa ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@status", model.TrangThai);
                cmd.Parameters.AddWithValue("@id", model.MaProduct);
                cmd.ExecuteNonQuery();
            }

            var newImage = await SaveImageAsync(model.ImageFile, "img/products");
            if (newImage != null)
            {
                using var imgCmd = new SqlCommand(@"
                    IF EXISTS (SELECT 1 FROM Images WHERE MaProduct=@p AND IsMain=1)
                        UPDATE Images SET DuongDan=@path WHERE MaProduct=@p AND IsMain=1
                    ELSE INSERT INTO Images (MaProduct, DuongDan, IsMain) VALUES (@p, @path, 1)", conn);
                imgCmd.Parameters.AddWithValue("@p", model.MaProduct);
                imgCmd.Parameters.AddWithValue("@path", newImage);
                imgCmd.ExecuteNonQuery();
            }

            TempData["AdminSuccess"] = "Đã cập nhật sản phẩm.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Edit product");
            TempData["AdminError"] = "Không thể cập nhật sản phẩm.";
            LoadLookups();
            ViewData["Title"] = "Sửa sản phẩm";
            return View(model);
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        try
        {
            using var conn = new SqlConnection(ConnectionString);
            conn.Open();
            using var cmd = new SqlCommand("UPDATE Products SET TrangThai = N'Inactive' WHERE MaProduct = @id", conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            TempData["AdminSuccess"] = "Đã ẩn sản phẩm (chuyển sang ngừng bán).";
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Delete product");
            TempData["AdminError"] = "Không thể xóa sản phẩm.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Import(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            TempData["AdminError"] = "Vui lòng chọn file Excel.";
            return RedirectToAction(nameof(Index));
        }

        var result = _excel.ImportProducts(file.OpenReadStream());
        TempData["AdminSuccess"] = $"Nhập thành công {result.SuccessCount} sản phẩm.";
        if (result.ErrorCount > 0)
            TempData["AdminError"] = $"{result.ErrorCount} dòng lỗi: " + string.Join("; ", result.Errors.Take(5));
        return RedirectToAction(nameof(Index));
    }

    public IActionResult DownloadTemplate()
    {
        using var wb = new ClosedXML.Excel.XLWorkbook();
        var ws = wb.Worksheets.Add("MauNhap");
        ws.Cell(1, 1).Value = "TenProduct";
        ws.Cell(1, 2).Value = "MaCategory";
        ws.Cell(1, 3).Value = "MaBrand";
        ws.Cell(1, 4).Value = "Gia";
        ws.Cell(1, 5).Value = "SoLuongTon";
        ws.Cell(1, 6).Value = "MoTa";
        ws.Cell(1, 7).Value = "TrangThai";
        ws.Cell(2, 1).Value = "CPU Intel Core i5-13400F";
        ws.Cell(2, 2).Value = 1;
        ws.Cell(2, 3).Value = 1;
        ws.Cell(2, 4).Value = 4500000;
        ws.Cell(2, 5).Value = 20;
        ws.Cell(2, 6).Value = "Mô tả mẫu";
        ws.Cell(2, 7).Value = "Active";
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "MauNhapSanPham.xlsx");
    }

    private AdminProductFormViewModel? LoadProductForm(int id)
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand(@"
            SELECT p.TenProduct, p.MaCategory, p.MaBrand, p.Gia, p.SoLuongTon, p.MoTa, p.TrangThai,
                   (SELECT TOP 1 DuongDan FROM Images i WHERE i.MaProduct = p.MaProduct AND i.IsMain = 1)
            FROM Products p WHERE p.MaProduct = @id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;
        return new AdminProductFormViewModel
        {
            MaProduct = id,
            TenProduct = reader.GetString(0),
            MaCategory = reader.GetInt32(1),
            MaBrand = reader.GetInt32(2),
            Gia = reader.GetDecimal(3),
            SoLuongTon = reader.GetInt32(4),
            MoTa = reader.IsDBNull(5) ? null : reader.GetString(5),
            TrangThai = reader.GetString(6),
            CurrentImageUrl = reader.IsDBNull(7) ? "img/1.jpg" : reader.GetString(7)
        };
    }

    private void LoadLookups()
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        ViewBag.Categories = LoadCategories(conn);
        ViewBag.Brands = LoadBrands(conn);
    }

    private static List<Category> LoadCategories(SqlConnection conn)
    {
        var list = new List<Category>();
        using var cmd = new SqlCommand("SELECT MaCategory, TenCategory FROM Categories ORDER BY MaCategory", conn);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            list.Add(new Category { MaCategory = reader.GetInt32(0), TenCategory = reader.GetString(1) });
        return list;
    }

    private static List<Brand> LoadBrands(SqlConnection conn)
    {
        var list = new List<Brand>();
        using var cmd = new SqlCommand("SELECT MaBrand, TenBrand FROM Brands ORDER BY MaBrand", conn);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            list.Add(new Brand { MaBrand = reader.GetInt32(0), TenBrand = reader.GetString(1) });
        return list;
    }

    private List<Category> LoadCategoriesStandalone()
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        return LoadCategories(conn);
    }

    private List<AdminProductListItem> LoadAdminProductsFallback(string? q, int? categoryId, int page, int pageSize, out int total, out int adjustedPage)
    {
        var items = new List<AdminProductListItem>();
        total = 0;
        adjustedPage = Math.Max(1, page);

        using var conn = new SqlConnection(ConnectionString);
        conn.Open();

        var where = "WHERE 1=1";
        if (!string.IsNullOrWhiteSpace(q)) where += " AND p.TenProduct LIKE @q";
        if (categoryId.HasValue) where += " AND p.MaCategory = @cat";

        using (var countCmd = new SqlCommand($"SELECT COUNT(*) FROM Products p {where}", conn))
        {
            if (!string.IsNullOrWhiteSpace(q)) countCmd.Parameters.AddWithValue("@q", $"%{q}%");
            if (categoryId.HasValue) countCmd.Parameters.AddWithValue("@cat", categoryId.Value);
            total = (int)countCmd.ExecuteScalar()!;
        }

        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        if (adjustedPage > totalPages) adjustedPage = totalPages;
        var offset = (adjustedPage - 1) * pageSize;

        var sql = $@"
            SELECT p.MaProduct, p.TenProduct,
                   ISNULL(c.TenCategory, N'-'), ISNULL(b.TenBrand, N'-'),
                   p.Gia, p.SoLuongTon,
                   (SELECT TOP 1 DuongDan FROM Images i WHERE i.MaProduct = p.MaProduct AND i.IsMain = 1)
            FROM Products p
            LEFT JOIN Categories c ON p.MaCategory = c.MaCategory
            LEFT JOIN Brands b ON p.MaBrand = b.MaBrand
            {where}
            ORDER BY p.MaProduct DESC
            OFFSET @offset ROWS FETCH NEXT @size ROWS ONLY";

        using (var cmd = new SqlCommand(sql, conn))
        {
            if (!string.IsNullOrWhiteSpace(q)) cmd.Parameters.AddWithValue("@q", $"%{q}%");
            if (categoryId.HasValue) cmd.Parameters.AddWithValue("@cat", categoryId.Value);
            cmd.Parameters.AddWithValue("@offset", offset);
            cmd.Parameters.AddWithValue("@size", pageSize);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                items.Add(new AdminProductListItem
                {
                    MaProduct = reader.GetInt32(0),
                    TenProduct = reader.GetString(1),
                    TenCategory = reader.GetString(2),
                    TenBrand = reader.GetString(3),
                    Gia = reader.GetDecimal(4),
                    SoLuongTon = reader.GetInt32(5),
                    TrangThai = "Active",
                    ImageUrl = reader.IsDBNull(6) ? "img/1.jpg" : reader.GetString(6)
                });
            }
        }

        return items;
    }
}