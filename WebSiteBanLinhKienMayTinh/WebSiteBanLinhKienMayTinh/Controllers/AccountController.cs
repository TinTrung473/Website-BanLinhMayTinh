using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using WebSiteBanLinhKienMayTinh.Helpers;
using WebSiteBanLinhKienMayTinh.Models;

namespace WebSiteBanLinhKienMayTinh.Controllers
{
    public class AccountController : Controller
    {
        private readonly ILogger<AccountController> _logger;
        private readonly string _connectionString;

        public AccountController(ILogger<AccountController> logger, IConfiguration configuration)
        {
            _logger = logger;
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Server=DESKTOP-U98Q5F2;Database=WebsiteBanLinhKienMayTinh;Trusted_Connection=True;TrustServerCertificate=True;";
        }

        private int GetCartCount()
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson)) return 0;
            var cart = JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();
            return cart.Sum(x => x.SoLuong);
        }

        private IActionResult? RequireLogin()
        {
            if (AuthHelper.IsLoggedIn(HttpContext.Session)) return null;
            TempData["Message"] = "Vui lòng đăng nhập.";
            return RedirectToAction("Login", new { returnUrl = Url.Action("Profile") });
        }

        public IActionResult Login(string? returnUrl = null)
        {
            if (HttpContext.Session.GetInt32("MaUser") != null)
                return RedirectToLocal(returnUrl);

            ViewBag.CartCount = GetCartCount();
            ViewData["Title"] = "Đăng nhập";

            var model = new LoginViewModel { ReturnUrl = returnUrl };
            if (TempData["RegisteredEmail"] is string email)
                model.Email = email;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewBag.CartCount = GetCartCount();
            model.ReturnUrl ??= returnUrl;

            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "Đăng nhập";
                return View(model);
            }

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                using var cmd = new SqlCommand(
                    "SELECT MaUser, HoTen, Email, MatKhau, VaiTro, SoDienThoai, DiaChi FROM Users WHERE Email = @email", conn);
                cmd.Parameters.AddWithValue("@email", model.Email);

                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    var storedPassword = reader.GetString(3);
                    if (!PasswordHelper.Verify(model.MatKhau, storedPassword))
                    {
                        ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng.");
                        ViewData["Title"] = "Đăng nhập";
                        return View(model);
                    }

                    var maUser = reader.GetInt32(0);
                    var hoTen = reader.GetString(1);
                    var email = reader.GetString(2);
                    var vaiTro = reader.GetString(4);

                    HttpContext.Session.SetInt32("MaUser", maUser);
                    HttpContext.Session.SetString("UserName", hoTen);
                    HttpContext.Session.SetString("UserEmail", email);
                    HttpContext.Session.SetString("UserRole", vaiTro);
                    if (!reader.IsDBNull(5)) HttpContext.Session.SetString("UserPhone", reader.GetString(5));
                    if (!reader.IsDBNull(6)) HttpContext.Session.SetString("UserAddress", reader.GetString(6));

                    reader.Close();

                    if (PasswordHelper.NeedsRehash(storedPassword))
                    {
                        using var updateCmd = new SqlCommand("UPDATE Users SET MatKhau = @hash WHERE MaUser = @id", conn);
                        updateCmd.Parameters.AddWithValue("@hash", PasswordHelper.Hash(model.MatKhau));
                        updateCmd.Parameters.AddWithValue("@id", maUser);
                        updateCmd.ExecuteNonQuery();
                    }

                    TempData["Message"] = $"Chào mừng {hoTen}!";
                    return RedirectToLocal(model.ReturnUrl);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Login error");
                ModelState.AddModelError(string.Empty, "Không thể kết nối cơ sở dữ liệu. Vui lòng thử lại.");
                ViewData["Title"] = "Đăng nhập";
                return View(model);
            }

            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng.");
            ViewData["Title"] = "Đăng nhập";
            return View(model);
        }

        public IActionResult Register()
        {
            if (HttpContext.Session.GetInt32("MaUser") != null)
                return RedirectToAction("Index", "Home");

            ViewBag.CartCount = GetCartCount();
            ViewData["Title"] = "Đăng ký tài khoản";
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(RegisterViewModel model)
        {
            ViewBag.CartCount = GetCartCount();

            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "Đăng ký tài khoản";
                return View(model);
            }

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();

                using (var checkCmd = new SqlCommand("SELECT COUNT(*) FROM Users WHERE Email = @email", conn))
                {
                    checkCmd.Parameters.AddWithValue("@email", model.Email);
                    if ((int)checkCmd.ExecuteScalar()! > 0)
                    {
                        ModelState.AddModelError(nameof(model.Email), "Email này đã được sử dụng.");
                        ViewData["Title"] = "Đăng ký tài khoản";
                        return View(model);
                    }
                }

                using var cmd = new SqlCommand(@"
                    INSERT INTO Users (HoTen, Email, MatKhau, SoDienThoai, DiaChi, VaiTro)
                    VALUES (@hoTen, @email, @password, @phone, @address, 'Customer');
                    SELECT SCOPE_IDENTITY();", conn);
                cmd.Parameters.AddWithValue("@hoTen", model.HoTen);
                cmd.Parameters.AddWithValue("@email", model.Email);
                cmd.Parameters.AddWithValue("@password", PasswordHelper.Hash(model.MatKhau));
                cmd.Parameters.AddWithValue("@phone", (object?)model.SoDienThoai ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@address", (object?)model.DiaChi ?? DBNull.Value);

                cmd.ExecuteScalar();

                TempData["Message"] = "Đăng ký thành công! Vui lòng đăng nhập để tiếp tục.";
                TempData["RegisteredEmail"] = model.Email;
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Register error");
                ModelState.AddModelError(string.Empty, "Không thể đăng ký. Vui lòng thử lại sau.");
                ViewData["Title"] = "Đăng ký tài khoản";
                return View(model);
            }
        }

        public IActionResult Profile()
        {
            var loginCheck = RequireLogin();
            if (loginCheck != null) return loginCheck;

            var userId = AuthHelper.GetUserId(HttpContext.Session)!.Value;
            var model = new ProfileViewModel();

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                using var cmd = new SqlCommand(
                    "SELECT HoTen, Email, SoDienThoai, DiaChi FROM Users WHERE MaUser = @id", conn);
                cmd.Parameters.AddWithValue("@id", userId);
                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    model.HoTen = reader.GetString(0);
                    model.Email = reader.GetString(1);
                    model.SoDienThoai = reader.IsDBNull(2) ? null : reader.GetString(2);
                    model.DiaChi = reader.IsDBNull(3) ? null : reader.GetString(3);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Load profile error");
                TempData["Message"] = "Không thể tải thông tin tài khoản.";
            }

            ViewBag.CartCount = GetCartCount();
            ViewData["Title"] = "Tài khoản của tôi";
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Profile(ProfileViewModel model)
        {
            var loginCheck = RequireLogin();
            if (loginCheck != null) return loginCheck;

            var userId = AuthHelper.GetUserId(HttpContext.Session)!.Value;
            ViewBag.CartCount = GetCartCount();

            if (!ModelState.IsValid)
            {
                ViewData["Title"] = "Tài khoản của tôi";
                return View(model);
            }

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();
                using var cmd = new SqlCommand(@"
                    UPDATE Users SET HoTen = @name, SoDienThoai = @phone, DiaChi = @address
                    WHERE MaUser = @id", conn);
                cmd.Parameters.AddWithValue("@name", model.HoTen);
                cmd.Parameters.AddWithValue("@phone", (object?)model.SoDienThoai ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@address", (object?)model.DiaChi ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@id", userId);
                cmd.ExecuteNonQuery();

                HttpContext.Session.SetString("UserName", model.HoTen);
                if (model.SoDienThoai != null) HttpContext.Session.SetString("UserPhone", model.SoDienThoai);
                if (model.DiaChi != null) HttpContext.Session.SetString("UserAddress", model.DiaChi);

                TempData["Message"] = "Cập nhật thông tin thành công!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Update profile error");
                TempData["Message"] = "Không thể cập nhật thông tin.";
            }

            return RedirectToAction("Profile");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChangePassword(ChangePasswordViewModel model)
        {
            var loginCheck = RequireLogin();
            if (loginCheck != null) return loginCheck;

            var userId = AuthHelper.GetUserId(HttpContext.Session)!.Value;

            if (!ModelState.IsValid)
            {
                TempData["Message"] = "Vui lòng kiểm tra lại mật khẩu.";
                return RedirectToAction("Profile");
            }

            try
            {
                using var conn = new SqlConnection(_connectionString);
                conn.Open();

                string? storedPassword = null;
                using (var cmd = new SqlCommand("SELECT MatKhau FROM Users WHERE MaUser = @id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", userId);
                    storedPassword = cmd.ExecuteScalar()?.ToString();
                }

                if (storedPassword == null || !PasswordHelper.Verify(model.MatKhauCu, storedPassword))
                {
                    TempData["Message"] = "Mật khẩu hiện tại không đúng.";
                    return RedirectToAction("Profile");
                }

                using var updateCmd = new SqlCommand("UPDATE Users SET MatKhau = @hash WHERE MaUser = @id", conn);
                updateCmd.Parameters.AddWithValue("@hash", PasswordHelper.Hash(model.MatKhauMoi));
                updateCmd.Parameters.AddWithValue("@id", userId);
                updateCmd.ExecuteNonQuery();

                TempData["Message"] = "Đổi mật khẩu thành công!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Change password error");
                TempData["Message"] = "Không thể đổi mật khẩu.";
            }

            return RedirectToAction("Profile");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["Message"] = "Bạn đã đăng xuất.";
            return RedirectToAction("Index", "Home");
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            if (AuthHelper.IsAdmin(HttpContext.Session))
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            return RedirectToAction("Index", "Home");
        }
    }
}