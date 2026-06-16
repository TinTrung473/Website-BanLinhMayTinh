using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Text.Json;
using WebSiteBanLinhKienMayTinh.Helpers;
using WebSiteBanLinhKienMayTinh.Models;

namespace WebSiteBanLinhKienMayTinh.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly string _connectionString;
        private readonly IConfiguration _configuration;

        public HomeController(ILogger<HomeController> logger, IConfiguration configuration)
        {
            _logger = logger;
            _configuration = configuration;
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Server=DESKTOP-U98Q5F2;Database=WebsiteBanLinhKienMayTinh;Trusted_Connection=True;TrustServerCertificate=True;";
        }

        private List<CartItem> GetCart()
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson))
                return new List<CartItem>();
            return JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();
        }

        private void SaveCart(List<CartItem> cart) =>
            HttpContext.Session.SetString("Cart", JsonSerializer.Serialize(cart));

        private int GetCartCount() => GetCart().Sum(x => x.SoLuong);

        private void SetCommonViewBag()
        {
            ViewBag.CartCount = GetCartCount();
            ViewBag.IsLoggedIn = AuthHelper.IsLoggedIn(HttpContext.Session);
        }

        private IActionResult? RequireLogin(string? returnUrl = null)
        {
            if (AuthHelper.IsLoggedIn(HttpContext.Session)) return null;
            TempData["Message"] = "Vui lòng đăng nhập để tiếp tục.";
            return RedirectToAction("Login", "Account", new { returnUrl = returnUrl ?? Url.Action("Index", "Home") });
        }

        private string BuildVietQrUrl(decimal amount, string addInfo)
        {
            var bankId = _configuration["Payment:BankId"] ?? "970422";
            var accountNo = _configuration["Payment:AccountNo"] ?? "0123456789";
            var accountName = Uri.EscapeDataString(_configuration["Payment:AccountName"] ?? "LINHKIEN PC");
            var amountInt = (int)Math.Round(amount, 0);
            return $"https://img.vietqr.io/image/{bankId}-{accountNo}-compact2.jpg?amount={amountInt}&addInfo={Uri.EscapeDataString(addInfo)}&accountName={accountName}";
        }

        public IActionResult Index(string? q)
        {
            if (!string.IsNullOrWhiteSpace(q))
                return RedirectToAction("Products", new { q });

            var vm = new HomeIndexViewModel();
            SetCommonViewBag();

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();

                using (var cmd = new SqlCommand("SELECT MaBanner, DuongDan, TieuDe, MoTa, Link FROM Banners ORDER BY ThuTu", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        vm.Banners.Add(new Banner
                        {
                            MaBanner = reader.GetInt32(0),
                            DuongDan = reader.GetString(1),
                            TieuDe = reader.IsDBNull(2) ? null : reader.GetString(2),
                            MoTa = reader.IsDBNull(3) ? null : reader.GetString(3),
                            Link = reader.IsDBNull(4) ? null : reader.GetString(4)
                        });
                    }
                }

                using (var cmd = new SqlCommand("SELECT MaCategory, TenCategory, MoTa FROM Categories", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        vm.Categories.Add(new Category
                        {
                            MaCategory = reader.GetInt32(0),
                            TenCategory = reader.GetString(1),
                            MoTa = reader.IsDBNull(2) ? null : reader.GetString(2)
                        });
                    }
                }

                using (var cmd = new SqlCommand(@"
                    SELECT TOP 12 p.MaProduct, p.TenProduct, p.MaCategory, p.MaBrand, p.Gia, p.SoLuongTon, p.MoTa,
                           (SELECT TOP 1 DuongDan FROM Images i WHERE i.MaProduct = p.MaProduct AND i.IsMain = 1) AS ImageUrl,
                           ISNULL((SELECT AVG(CAST(DiemDanhGia AS FLOAT)) FROM Reviews r WHERE r.MaProduct = p.MaProduct), 0) AS DiemTB,
                           ISNULL((SELECT COUNT(*) FROM Reviews r WHERE r.MaProduct = p.MaProduct), 0) AS SoDG
                    FROM Products p
                    ORDER BY p.MaProduct", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        vm.FeaturedProducts.Add(new Product
                        {
                            MaProduct = reader.GetInt32(0),
                            TenProduct = reader.GetString(1),
                            MaCategory = reader.GetInt32(2),
                            MaBrand = reader.GetInt32(3),
                            Gia = reader.GetDecimal(4),
                            SoLuongTon = reader.GetInt32(5),
                            MoTa = reader.IsDBNull(6) ? null : reader.GetString(6),
                            ImageUrl = reader.IsDBNull(7) ? "img/1.jpg" : reader.GetString(7),
                            DiemTrungBinh = reader.GetDouble(8),
                            SoDanhGia = reader.GetInt32(9)
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading homepage, retrying without reviews");
                try
                {
                    using var conn = new SqlConnection(_connectionString);
                    conn.Open();
                    using var cmd = new SqlCommand(@"
                        SELECT TOP 12 p.MaProduct, p.TenProduct, p.MaCategory, p.MaBrand, p.Gia, p.SoLuongTon, p.MoTa,
                               (SELECT TOP 1 DuongDan FROM Images i WHERE i.MaProduct = p.MaProduct AND i.IsMain = 1)
                        FROM Products p ORDER BY p.MaProduct", conn);
                    using var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        vm.FeaturedProducts.Add(new Product
                        {
                            MaProduct = reader.GetInt32(0),
                            TenProduct = reader.GetString(1),
                            MaCategory = reader.GetInt32(2),
                            MaBrand = reader.GetInt32(3),
                            Gia = reader.GetDecimal(4),
                            SoLuongTon = reader.GetInt32(5),
                            MoTa = reader.IsDBNull(6) ? null : reader.GetString(6),
                            ImageUrl = reader.IsDBNull(7) ? "img/1.jpg" : reader.GetString(7)
                        });
                    }
                }
                catch
                {
                    vm.Banners = new List<Banner> { new() { DuongDan = "img/banner/banner_01.jpg", TieuDe = "Khuyến mãi CPU & VGA" } };
                    vm.Categories = new List<Category> { new() { MaCategory = 1, TenCategory = "CPU" } };
                }
            }

            ViewData["Title"] = "Trang chủ - Linh Kiện Máy Tính";
            return View(vm);
        }

        public IActionResult Products(string? q, int? categoryId, string sort = "newest", int page = 1)
        {
            SetCommonViewBag();
            const int pageSize = 12;
            page = Math.Max(1, page);

            var vm = new ProductListViewModel
            {
                Query = q,
                CategoryId = categoryId,
                Sort = sort,
                Page = page,
                PageSize = pageSize
            };

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();

                using (var catCmd = new SqlCommand("SELECT MaCategory, TenCategory, MoTa FROM Categories ORDER BY MaCategory", conn))
                using (var catReader = catCmd.ExecuteReader())
                {
                    while (catReader.Read())
                    {
                        vm.Categories.Add(new Category
                        {
                            MaCategory = catReader.GetInt32(0),
                            TenCategory = catReader.GetString(1),
                            MoTa = catReader.IsDBNull(2) ? null : catReader.GetString(2)
                        });
                    }
                }

                if (categoryId.HasValue)
                    vm.SelectedCategoryName = vm.Categories.FirstOrDefault(c => c.MaCategory == categoryId)?.TenCategory;

                var where = "WHERE p.TrangThai = N'Active'";
                if (categoryId.HasValue) where += " AND p.MaCategory = @cat";
                if (!string.IsNullOrWhiteSpace(q)) where += " AND (p.TenProduct LIKE @q OR p.MoTa LIKE @q)";

                var orderBy = sort switch
                {
                    "price_asc" => "p.Gia ASC",
                    "price_desc" => "p.Gia DESC",
                    "name" => "p.TenProduct ASC",
                    _ => "p.MaProduct DESC"
                };

                var countSql = $"SELECT COUNT(*) FROM Products p {where}";
                using (var countCmd = new SqlCommand(countSql, conn))
                {
                    if (categoryId.HasValue) countCmd.Parameters.AddWithValue("@cat", categoryId.Value);
                    if (!string.IsNullOrWhiteSpace(q)) countCmd.Parameters.AddWithValue("@q", $"%{q}%");
                    vm.TotalCount = (int)countCmd.ExecuteScalar()!;
                }

                vm.TotalPages = Math.Max(1, (int)Math.Ceiling(vm.TotalCount / (double)pageSize));
                if (page > vm.TotalPages) page = vm.TotalPages;
                vm.Page = page;

                var offset = (page - 1) * pageSize;
                LoadProductPage(conn, vm, where, orderBy, categoryId, q, offset, pageSize, includeReviews: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Products list error, retrying without reviews");
                try
                {
                    using var conn = new SqlConnection(_connectionString);
                    conn.Open();

                    var where = "WHERE p.TrangThai = N'Active'";
                    if (categoryId.HasValue) where += " AND p.MaCategory = @cat";
                    if (!string.IsNullOrWhiteSpace(q)) where += " AND (p.TenProduct LIKE @q OR p.MoTa LIKE @q)";

                    var orderBy = sort switch
                    {
                        "price_asc" => "p.Gia ASC",
                        "price_desc" => "p.Gia DESC",
                        "name" => "p.TenProduct ASC",
                        _ => "p.MaProduct DESC"
                    };

                    var countSql = $"SELECT COUNT(*) FROM Products p {where}";
                    using (var countCmd = new SqlCommand(countSql, conn))
                    {
                        if (categoryId.HasValue) countCmd.Parameters.AddWithValue("@cat", categoryId.Value);
                        if (!string.IsNullOrWhiteSpace(q)) countCmd.Parameters.AddWithValue("@q", $"%{q}%");
                        vm.TotalCount = (int)countCmd.ExecuteScalar()!;
                    }

                    vm.TotalPages = Math.Max(1, (int)Math.Ceiling(vm.TotalCount / (double)pageSize));
                    if (page > vm.TotalPages) page = vm.TotalPages;
                    vm.Page = page;

                    var offset = (page - 1) * pageSize;
                    vm.Products.Clear();
                    LoadProductPage(conn, vm, where, orderBy, categoryId, q, offset, pageSize, includeReviews: false);
                }
                catch (Exception retryEx)
                {
                    _logger.LogError(retryEx, "Products list fallback failed, retrying without TrangThai filter");
                    try
                    {
                        using var conn = new SqlConnection(_connectionString);
                        conn.Open();

                        using (var catCmd = new SqlCommand("SELECT MaCategory, TenCategory, MoTa FROM Categories ORDER BY MaCategory", conn))
                        using (var catReader = catCmd.ExecuteReader())
                        {
                            while (catReader.Read())
                            {
                                vm.Categories.Add(new Category
                                {
                                    MaCategory = catReader.GetInt32(0),
                                    TenCategory = catReader.GetString(1),
                                    MoTa = catReader.IsDBNull(2) ? null : catReader.GetString(2)
                                });
                            }
                        }

                        if (categoryId.HasValue)
                            vm.SelectedCategoryName = vm.Categories.FirstOrDefault(c => c.MaCategory == categoryId)?.TenCategory;

                        var where = "WHERE 1=1";
                        if (categoryId.HasValue) where += " AND p.MaCategory = @cat";
                        if (!string.IsNullOrWhiteSpace(q)) where += " AND (p.TenProduct LIKE @q OR p.MoTa LIKE @q)";

                        var orderBy = sort switch
                        {
                            "price_asc" => "p.Gia ASC",
                            "price_desc" => "p.Gia DESC",
                            "name" => "p.TenProduct ASC",
                            _ => "p.MaProduct DESC"
                        };

                        using (var countCmd = new SqlCommand($"SELECT COUNT(*) FROM Products p {where}", conn))
                        {
                            if (categoryId.HasValue) countCmd.Parameters.AddWithValue("@cat", categoryId.Value);
                            if (!string.IsNullOrWhiteSpace(q)) countCmd.Parameters.AddWithValue("@q", $"%{q}%");
                            vm.TotalCount = (int)countCmd.ExecuteScalar()!;
                        }

                        vm.TotalPages = Math.Max(1, (int)Math.Ceiling(vm.TotalCount / (double)pageSize));
                        if (page > vm.TotalPages) page = vm.TotalPages;
                        vm.Page = page;

                        var offset = (page - 1) * pageSize;
                        vm.Products.Clear();
                        LoadProductPage(conn, vm, where, orderBy, categoryId, q, offset, pageSize, includeReviews: false);
                    }
                    catch (Exception finalEx)
                    {
                        _logger.LogError(finalEx, "Products list final fallback failed");
                        TempData["Message"] = "Không thể tải danh sách sản phẩm. Kiểm tra kết nối database.";
                    }
                }
            }

            ViewData["Title"] = string.IsNullOrWhiteSpace(q)
                ? (vm.SelectedCategoryName ?? "Tất cả sản phẩm")
                : $"Tìm kiếm: {q}";
            return View(vm);
        }

        private static void LoadProductPage(
            SqlConnection conn,
            ProductListViewModel vm,
            string where,
            string orderBy,
            int? categoryId,
            string? q,
            int offset,
            int pageSize,
            bool includeReviews)
        {
            var reviewCols = includeReviews
                ? @", ISNULL((SELECT AVG(CAST(DiemDanhGia AS FLOAT)) FROM Reviews r WHERE r.MaProduct = p.MaProduct), 0),
                      ISNULL((SELECT COUNT(*) FROM Reviews r WHERE r.MaProduct = p.MaProduct), 0)"
                : "";

            var sql = $@"
                SELECT p.MaProduct, p.TenProduct, p.MaCategory, p.MaBrand, p.Gia, p.SoLuongTon, p.MoTa,
                       (SELECT TOP 1 DuongDan FROM Images i WHERE i.MaProduct = p.MaProduct AND i.IsMain = 1) AS ImageUrl
                       {reviewCols}
                FROM Products p {where}
                ORDER BY {orderBy}
                OFFSET @offset ROWS FETCH NEXT @size ROWS ONLY";

            using var cmd = new SqlCommand(sql, conn);
            if (categoryId.HasValue) cmd.Parameters.AddWithValue("@cat", categoryId.Value);
            if (!string.IsNullOrWhiteSpace(q)) cmd.Parameters.AddWithValue("@q", $"%{q}%");
            cmd.Parameters.AddWithValue("@offset", offset);
            cmd.Parameters.AddWithValue("@size", pageSize);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var product = new Product
                {
                    MaProduct = reader.GetInt32(0),
                    TenProduct = reader.GetString(1),
                    MaCategory = reader.GetInt32(2),
                    MaBrand = reader.GetInt32(3),
                    Gia = reader.GetDecimal(4),
                    SoLuongTon = reader.GetInt32(5),
                    MoTa = reader.IsDBNull(6) ? null : reader.GetString(6),
                    ImageUrl = reader.IsDBNull(7) ? "img/1.jpg" : reader.GetString(7)
                };

                if (includeReviews)
                {
                    product.DiemTrungBinh = reader.GetDouble(8);
                    product.SoDanhGia = reader.GetInt32(9);
                }

                vm.Products.Add(product);
            }
        }

        public IActionResult Product(int id)
        {
            SetCommonViewBag();
            var vm = new ProductDetailViewModel { IsLoggedIn = AuthHelper.IsLoggedIn(HttpContext.Session) };
            vm.NewReview.MaProduct = id;

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();

                using (var cmd = new SqlCommand(@"
                    SELECT p.MaProduct, p.TenProduct, p.MaCategory, p.MaBrand, p.Gia, p.SoLuongTon, p.MoTa,
                           (SELECT TOP 1 DuongDan FROM Images i WHERE i.MaProduct = p.MaProduct AND i.IsMain = 1)
                    FROM Products p WHERE p.MaProduct = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    using var reader = cmd.ExecuteReader();
                    if (!reader.Read())
                    {
                        TempData["Message"] = "Sản phẩm không tồn tại.";
                        return RedirectToAction("Index");
                    }
                    vm.Product = new Product
                    {
                        MaProduct = reader.GetInt32(0),
                        TenProduct = reader.GetString(1),
                        MaCategory = reader.GetInt32(2),
                        MaBrand = reader.GetInt32(3),
                        Gia = reader.GetDecimal(4),
                        SoLuongTon = reader.GetInt32(5),
                        MoTa = reader.IsDBNull(6) ? null : reader.GetString(6),
                        ImageUrl = reader.IsDBNull(7) ? "img/1.jpg" : reader.GetString(7)
                    };
                }

                EnsureReviewsTable();
                LoadReviews(conn, id, vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading product {Id}", id);
                TempData["Message"] = "Không thể tải sản phẩm. Vui lòng kiểm tra kết nối database.";
                return RedirectToAction("Index");
            }

            ViewData["Title"] = vm.Product.TenProduct;
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddReview([Bind(Prefix = "NewReview")] ReviewViewModel model)
        {
            if (model.MaProduct <= 0)
            {
                TempData["Message"] = "Không xác định được sản phẩm. Vui lòng thử lại.";
                return RedirectToAction("Index");
            }

            var loginCheck = RequireLogin(Url.Action("Product", "Home", new { id = model.MaProduct }));
            if (loginCheck != null) return loginCheck;

            if (!ModelState.IsValid)
            {
                if (model.DiemDanhGia < 1 || model.DiemDanhGia > 5)
                    TempData["Message"] = "Vui lòng chọn số sao từ 1 đến 5.";
                else
                    TempData["Message"] = "Vui lòng kiểm tra lại bình luận (tối thiểu 10 ký tự).";
                return RedirectToAction("Product", new { id = model.MaProduct });
            }

            try
            {
                EnsureReviewsTable();

                var userId = AuthHelper.GetUserId(HttpContext.Session)!.Value;
                using var conn = new SqlConnection(_connectionString);
                conn.Open();

                using (var checkCmd = new SqlCommand(
                    "SELECT COUNT(*) FROM Reviews WHERE MaProduct = @product AND MaUser = @user", conn))
                {
                    checkCmd.Parameters.AddWithValue("@product", model.MaProduct);
                    checkCmd.Parameters.AddWithValue("@user", userId);
                    if ((int)checkCmd.ExecuteScalar()! > 0)
                    {
                        TempData["Message"] = "Bạn đã đánh giá sản phẩm này rồi.";
                        return RedirectToAction("Product", new { id = model.MaProduct });
                    }
                }

                using var cmd = new SqlCommand(@"
                    INSERT INTO Reviews (MaProduct, MaUser, DiemDanhGia, NoiDung)
                    VALUES (@product, @user, @score, @content)", conn);
                cmd.Parameters.AddWithValue("@product", model.MaProduct);
                cmd.Parameters.AddWithValue("@user", userId);
                cmd.Parameters.AddWithValue("@score", model.DiemDanhGia);
                cmd.Parameters.AddWithValue("@content", model.NoiDung);
                cmd.ExecuteNonQuery();

                TempData["Message"] = "Cảm ơn bạn đã đánh giá sản phẩm!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Add review error");
                TempData["Message"] = "Không thể gửi đánh giá. Vui lòng chạy Database_Update.sql trên SQL Server.";
            }

            return RedirectToAction("Product", new { id = model.MaProduct });
        }

        private void LoadReviews(SqlConnection conn, int productId, ProductDetailViewModel vm)
        {
            try
            {
                using var cmd = new SqlCommand(@"
                    SELECT r.MaReview, r.MaProduct, r.MaUser, r.DiemDanhGia, r.NoiDung, r.NgayDanhGia, u.HoTen
                    FROM Reviews r INNER JOIN Users u ON r.MaUser = u.MaUser
                    WHERE r.MaProduct = @id ORDER BY r.NgayDanhGia DESC", conn);
                cmd.Parameters.AddWithValue("@id", productId);
                using var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    vm.Reviews.Add(new Review
                    {
                        MaReview = reader.GetInt32(0),
                        MaProduct = reader.GetInt32(1),
                        MaUser = reader.GetInt32(2),
                        DiemDanhGia = reader.GetInt32(3),
                        NoiDung = reader.GetString(4),
                        NgayDanhGia = reader.GetDateTime(5),
                        TenNguoiDanhGia = reader.GetString(6)
                    });
                }
                vm.SoDanhGia = vm.Reviews.Count;
                vm.DiemTrungBinh = vm.SoDanhGia > 0 ? vm.Reviews.Average(r => r.DiemDanhGia) : 0;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Reviews table not available for product {Id}", productId);
                vm.Reviews = new List<Review>();
                vm.SoDanhGia = 0;
                vm.DiemTrungBinh = 0;
            }
        }

        private void EnsureReviewsTable()
        {
            using var conn = new SqlConnection(_connectionString);
            conn.Open();
            using var cmd = new SqlCommand(@"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Reviews')
                BEGIN
                    CREATE TABLE Reviews (
                        MaReview INT PRIMARY KEY IDENTITY(1,1),
                        MaProduct INT NOT NULL,
                        MaUser INT NOT NULL,
                        DiemDanhGia INT NOT NULL CHECK (DiemDanhGia BETWEEN 1 AND 5),
                        NoiDung NVARCHAR(1000) NOT NULL,
                        NgayDanhGia DATETIME2 NOT NULL DEFAULT GETDATE(),
                        FOREIGN KEY (MaProduct) REFERENCES Products(MaProduct),
                        FOREIGN KEY (MaUser) REFERENCES Users(MaUser)
                    );
                END", conn);
            cmd.ExecuteNonQuery();
        }

        [HttpPost]
        public IActionResult AddToCart(int id, int quantity = 1)
        {
            var loginCheck = RequireLogin(Url.Action("Product", "Home", new { id }));
            if (loginCheck != null) return loginCheck;

            try
            {
                Product? product = null;
                var soLuongTon = 0;
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    using var cmd = new SqlCommand(@"
                        SELECT p.MaProduct, p.TenProduct, p.Gia, p.SoLuongTon,
                               (SELECT TOP 1 DuongDan FROM Images i WHERE i.MaProduct = p.MaProduct AND i.IsMain = 1)
                        FROM Products p WHERE p.MaProduct = @id", conn);
                    cmd.Parameters.AddWithValue("@id", id);
                    using var reader = cmd.ExecuteReader();
                    if (reader.Read())
                    {
                        soLuongTon = reader.GetInt32(3);
                        product = new Product
                        {
                            MaProduct = reader.GetInt32(0),
                            TenProduct = reader.GetString(1),
                            Gia = reader.GetDecimal(2),
                            SoLuongTon = soLuongTon,
                            ImageUrl = reader.IsDBNull(4) ? "img/1.jpg" : reader.GetString(4)
                        };
                    }
                }

                if (product == null)
                {
                    TempData["Message"] = "Sản phẩm không tồn tại.";
                    return RedirectToAction("Index");
                }

                if (soLuongTon <= 0)
                {
                    TempData["Message"] = "Sản phẩm đã hết hàng.";
                    return Redirect(Request.Headers.Referer.ToString() ?? Url.Action("Product", new { id })!);
                }

                var cart = GetCart();
                var existing = cart.FirstOrDefault(x => x.ProductId == id);
                var newQty = (existing?.SoLuong ?? 0) + quantity;
                if (newQty > soLuongTon)
                {
                    TempData["Message"] = $"Chỉ còn {soLuongTon} sản phẩm trong kho.";
                    return Redirect(Request.Headers.Referer.ToString() ?? Url.Action("Product", new { id })!);
                }

                if (existing != null) existing.SoLuong += quantity;
                else cart.Add(new CartItem
                {
                    ProductId = product.MaProduct,
                    TenProduct = product.TenProduct,
                    Gia = product.Gia,
                    SoLuong = quantity,
                    ImageUrl = product.ImageUrl
                });
                SaveCart(cart);

                TempData["Message"] = $"Đã thêm {product.TenProduct} vào giỏ hàng!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Add to cart error");
                TempData["Message"] = "Lỗi khi thêm vào giỏ hàng.";
            }

            return Redirect(Request.Headers.Referer.ToString() ?? Url.Action("Index")!);
        }

        public IActionResult Cart()
        {
            var loginCheck = RequireLogin(Url.Action("Cart", "Home"));
            if (loginCheck != null) return loginCheck;

            var cart = GetCart();
            ViewBag.CartCount = cart.Sum(x => x.SoLuong);
            ViewBag.Total = cart.Sum(x => x.Gia * x.SoLuong);
            ViewData["Title"] = "Giỏ hàng";
            return View(cart);
        }

        [HttpPost]
        public IActionResult RemoveFromCart(int id)
        {
            var loginCheck = RequireLogin(Url.Action("Cart", "Home"));
            if (loginCheck != null) return loginCheck;

            var cart = GetCart();
            cart.RemoveAll(x => x.ProductId == id);
            SaveCart(cart);
            TempData["Message"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
            return RedirectToAction("Cart");
        }

        [HttpPost]
        public IActionResult UpdateCart(int id, int quantity)
        {
            var loginCheck = RequireLogin(Url.Action("Cart", "Home"));
            if (loginCheck != null) return loginCheck;

            var cart = GetCart();
            var item = cart.FirstOrDefault(x => x.ProductId == id);
            if (item != null)
            {
                if (quantity <= 0) cart.Remove(item);
                else item.SoLuong = quantity;
                SaveCart(cart);
            }
            return RedirectToAction("Cart");
        }

        public IActionResult Checkout()
        {
            var loginCheck = RequireLogin(Url.Action("Checkout", "Home"));
            if (loginCheck != null) return loginCheck;

            var cart = GetCart();
            if (cart.Count == 0)
            {
                TempData["Message"] = "Giỏ hàng trống.";
                return RedirectToAction("Cart");
            }

            var vm = new CheckoutViewModel
            {
                Items = cart,
                Total = cart.Sum(x => x.Gia * x.SoLuong),
                DiaChiGiao = HttpContext.Session.GetString("UserAddress") ?? "",
                SoDienThoai = HttpContext.Session.GetString("UserPhone") ?? ""
            };

            SetCommonViewBag();
            ViewData["Title"] = "Thanh toán";
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Checkout(CheckoutViewModel model)
        {
            var loginCheck = RequireLogin(Url.Action("Checkout", "Home"));
            if (loginCheck != null) return loginCheck;

            var cart = GetCart();
            if (cart.Count == 0)
            {
                TempData["Message"] = "Giỏ hàng trống.";
                return RedirectToAction("Cart");
            }

            model.Items = cart;
            model.Total = cart.Sum(x => x.Gia * x.SoLuong);

            if (!ModelState.IsValid)
            {
                SetCommonViewBag();
                ViewData["Title"] = "Thanh toán";
                return View(model);
            }

            if (model.PhuongThucThanhToan != "COD" && model.PhuongThucThanhToan != "QR")
            {
                ModelState.AddModelError(nameof(model.PhuongThucThanhToan), "Phương thức thanh toán không hợp lệ.");
                SetCommonViewBag();
                ViewData["Title"] = "Thanh toán";
                return View(model);
            }

            try
            {
                var userId = AuthHelper.GetUserId(HttpContext.Session)!.Value;
                var isQr = model.PhuongThucThanhToan == "QR";
                var trangThai = isQr ? "ChoThanhToan" : "ChoXacNhan";

                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                using var transaction = conn.BeginTransaction();

                int orderId;
                using (var cmd = new SqlCommand(@"
                    INSERT INTO Orders (MaUser, TongTien, TrangThai, DiaChiGiao, SoDienThoai, GhiChu, PhuongThucThanhToan)
                    VALUES (@user, @total, @status, @address, @phone, @note, @payment);
                    SELECT SCOPE_IDENTITY();", conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@user", userId);
                    cmd.Parameters.AddWithValue("@total", model.Total);
                    cmd.Parameters.AddWithValue("@status", trangThai);
                    cmd.Parameters.AddWithValue("@address", model.DiaChiGiao);
                    cmd.Parameters.AddWithValue("@phone", model.SoDienThoai);
                    cmd.Parameters.AddWithValue("@note", (object?)model.GhiChu ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@payment", model.PhuongThucThanhToan);
                    orderId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                var maGiaoDich = $"LKPC{orderId}";
                if (isQr)
                {
                    using var cmd = new SqlCommand("UPDATE Orders SET MaGiaoDich = @code WHERE MaOrder = @id", conn, transaction);
                    cmd.Parameters.AddWithValue("@code", maGiaoDich);
                    cmd.Parameters.AddWithValue("@id", orderId);
                    cmd.ExecuteNonQuery();
                }

                foreach (var item in cart)
                {
                    using var cmd = new SqlCommand(@"
                        INSERT INTO OrderDetails (MaOrder, MaProduct, SoLuong, DonGia)
                        VALUES (@order, @product, @qty, @price);
                        UPDATE Products SET SoLuongTon = SoLuongTon - @qty WHERE MaProduct = @product AND SoLuongTon >= @qty", conn, transaction);
                    cmd.Parameters.AddWithValue("@order", orderId);
                    cmd.Parameters.AddWithValue("@product", item.ProductId);
                    cmd.Parameters.AddWithValue("@qty", item.SoLuong);
                    cmd.Parameters.AddWithValue("@price", item.Gia);
                    if (cmd.ExecuteNonQuery() == 0)
                        throw new InvalidOperationException($"Sản phẩm {item.TenProduct} không đủ tồn kho.");
                }

                transaction.Commit();
                SaveCart(new List<CartItem>());

                if (isQr)
                    return RedirectToAction("PaymentQr", new { id = orderId });

                TempData["Message"] = "Đặt hàng thành công! Bạn sẽ thanh toán khi nhận hàng (COD).";
                return RedirectToAction("OrderSuccess", new { id = orderId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Checkout error");
                TempData["Message"] = "Không thể đặt hàng. Kiểm tra tồn kho hoặc chạy Database_Update.sql.";
                return RedirectToAction("Cart");
            }
        }

        public IActionResult PaymentQr(int id)
        {
            var loginCheck = RequireLogin();
            if (loginCheck != null) return loginCheck;

            var userId = AuthHelper.GetUserId(HttpContext.Session)!.Value;

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                using var cmd = new SqlCommand(@"
                    SELECT MaOrder, TongTien, MaGiaoDich, TrangThai, MaUser
                    FROM Orders WHERE MaOrder = @id", conn);
                cmd.Parameters.AddWithValue("@id", id);
                using var reader = cmd.ExecuteReader();
                if (!reader.Read() || reader.GetInt32(4) != userId)
                {
                    TempData["Message"] = "Đơn hàng không tồn tại.";
                    return RedirectToAction("Index");
                }

                var status = reader.GetString(3);
                if (status != "ChoThanhToan")
                    return RedirectToAction("OrderSuccess", new { id });

                var vm = new PaymentQrViewModel
                {
                    MaOrder = reader.GetInt32(0),
                    TongTien = reader.GetDecimal(1),
                    MaGiaoDich = reader.IsDBNull(2) ? $"LKPC{id}" : reader.GetString(2),
                    BankName = _configuration["Payment:BankName"] ?? "MB Bank",
                    AccountNo = _configuration["Payment:AccountNo"] ?? "0123456789",
                    AccountName = _configuration["Payment:AccountName"] ?? "LINHKIEN PC"
                };
                vm.NoiDungChuyenKhoan = vm.MaGiaoDich;
                vm.QrImageUrl = BuildVietQrUrl(vm.TongTien, vm.MaGiaoDich);

                SetCommonViewBag();
                ViewData["Title"] = "Thanh toán QR";
                return View(vm);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Payment QR error");
                TempData["Message"] = "Không thể tải thông tin thanh toán.";
                return RedirectToAction("Index");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ConfirmPayment(int id)
        {
            var loginCheck = RequireLogin();
            if (loginCheck != null) return loginCheck;

            var userId = AuthHelper.GetUserId(HttpContext.Session)!.Value;

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                using var cmd = new SqlCommand(@"
                    UPDATE Orders SET TrangThai = N'ChoXacNhan'
                    WHERE MaOrder = @id AND MaUser = @user AND TrangThai = N'ChoThanhToan'", conn);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@user", userId);
                cmd.ExecuteNonQuery();

                TempData["Message"] = "Đã ghi nhận thanh toán! Chúng tôi sẽ xác nhận trong thời gian sớm nhất.";
                return RedirectToAction("OrderSuccess", new { id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Confirm payment error");
                TempData["Message"] = "Không thể xác nhận thanh toán.";
                return RedirectToAction("PaymentQr", new { id });
            }
        }

        public IActionResult OrderSuccess(int id)
        {
            var loginCheck = RequireLogin();
            if (loginCheck != null) return loginCheck;

            var userId = AuthHelper.GetUserId(HttpContext.Session)!.Value;
            ViewBag.MaOrder = id;
            ViewBag.PhuongThuc = "COD";

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                using var cmd = new SqlCommand(@"
                    SELECT TongTien, TrangThai, PhuongThucThanhToan, MaGiaoDich
                    FROM Orders WHERE MaOrder = @id AND MaUser = @user", conn);
                cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@user", userId);
                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    ViewBag.Total = reader.GetDecimal(0);
                    ViewBag.TrangThai = reader.GetString(1);
                    ViewBag.PhuongThuc = reader.IsDBNull(2) ? "COD" : reader.GetString(2);
                    ViewBag.MaGiaoDich = reader.IsDBNull(3) ? "" : reader.GetString(3);
                }
            }
            catch { /* ignore */ }

            SetCommonViewBag();
            ViewData["Title"] = "Đặt hàng thành công";
            return View();
        }

        public IActionResult Privacy()
        {
            SetCommonViewBag();
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}