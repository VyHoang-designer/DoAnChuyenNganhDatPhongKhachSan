using Domain.Entities;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Presentation.Controllers
{
    [Route("Admin/[controller]/[action]")]
    public class AdminAuthController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AdminAuthController(ApplicationDbContext db)
        {
            _db = db;
        }

        // ================== HELPERS ==================

        /// <summary>
        /// Hash password using SHA-256
        /// </summary>
        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(bytes);
            }
        }

        /// <summary>
        /// Verify password
        /// </summary>
        private bool VerifyPassword(string password, string hash)
        {
            var hashOfInput = HashPassword(password);
            return hashOfInput == hash;
        }

        // ================== GET: /Admin/AdminAuth/Login ==================
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login()
        {
            // Redirect if already logged in as admin
            if (User.Identity?.IsAuthenticated == true &&
                User.FindFirstValue(ClaimTypes.Role) == "Admin")
                return RedirectToAction("Index", "Admin");

            return View();
        }

        // ================== POST: /Admin/AdminAuth/Login ==================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                TempData["LoginError"] = "❌ Tên đăng nhập và mật khẩu không được để trống!";
                return View();
            }

            try
            {
                // Find admin by username
                var admin = await _db.Users.FirstOrDefaultAsync(u =>
                    u.Email == username && u.Role == "Admin");

                if (admin == null)
                {
                    TempData["LoginError"] = "❌ Sai tài khoản hoặc bạn không phải admin!";
                    return View();
                }

                // Check account locked
                if (admin.Status == "Khóa")
                {
                    TempData["LoginError"] = "❌ Tài khoản đã bị khóa!";
                    return View();
                }

                // ✅ SignIn using unified scheme (CookieAuthenticationDefaults)
                var claims = new List<Claim>
                {
                    new Claim("UserId", admin.Id.ToString()),
                    new Claim(ClaimTypes.Name, admin.FullName),
                    new Claim(ClaimTypes.Email, admin.Email),
                    new Claim(ClaimTypes.Role, "Admin")  // ← Role = Admin
                };

                var claimsIdentity = new ClaimsIdentity(claims, "AdminScheme");
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                };

                await HttpContext.SignInAsync(
                    "AdminScheme"   ,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                TempData["LoginSuccess"] = "✅ Đăng nhập Admin thành công!";
                return RedirectToAction("Index", "Admin");
            }
            catch (Exception ex)
            {
                TempData["LoginError"] = $"❌ Lỗi: {ex.Message}";
                return View();
            }
        }

        [HttpPost]
        [HttpGet]
        [Authorize(Policy = "AdminOnly")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("AdminScheme");  
            TempData["LogoutSuccess"] = "Đã đăng xuất khỏi Admin.";
            return RedirectToAction("Login", "AdminAuth", new { area = "Admin" });
        }

    }
}
