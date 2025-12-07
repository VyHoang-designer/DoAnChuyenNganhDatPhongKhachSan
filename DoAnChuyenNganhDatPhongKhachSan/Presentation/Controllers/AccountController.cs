using Domain.Entities;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Presentation.Models;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Presentation.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AccountController(ApplicationDbContext db)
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

        /// <summary>
        /// Get current logged-in user
        /// </summary>
        private async Task<User?> GetCurrentUserAsync()
        {
            var idClaim = User.FindFirstValue("UserId");
            if (int.TryParse(idClaim, out var userId))
                return await _db.Users.FindAsync(userId);

            return null;
        }

        // ================== POST: /Account/Register ==================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["RegisterError"] = "❌ Dữ liệu không hợp lệ.";
                return RedirectToAction("Index", "Home");
            }

            // Validate
            if (string.IsNullOrWhiteSpace(model.Email) || string.IsNullOrWhiteSpace(model.Phone))
            {
                TempData["RegisterError"] = "❌ Email và Số điện thoại không được để trống.";
                return RedirectToAction("Index", "Home");
            }

            if (model.Password != model.ConfirmPassword)
            {
                TempData["RegisterError"] = "❌ Mật khẩu xác nhận không khớp!";
                return RedirectToAction("Index", "Home");
            }

            if (model.Password?.Length < 6)
            {
                TempData["RegisterError"] = "❌ Mật khẩu phải ít nhất 6 ký tự.";
                return RedirectToAction("Index", "Home");
            }

            // Check exists
            var emailExists = await _db.Users.AnyAsync(u => u.Email == model.Email);
            var phoneExists = await _db.Users.AnyAsync(u => u.Phone == model.Phone);

            if (emailExists)
            {
                TempData["RegisterError"] = "❌ Email đã được đăng ký!";
                return RedirectToAction("Index", "Home");
            }

            if (phoneExists)
            {
                TempData["RegisterError"] = "❌ Số điện thoại đã được đăng ký!";
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var user = new User
                {
                    FullName = model.FullName?.Trim() ?? "User",
                    Email = model.Email.Trim(),
                    Phone = model.Phone.Trim(),
                    Address = model.Address?.Trim(),
                    ImageUrl = model.AvatarUrl,
                    Password = HashPassword(model.Password),  // ← Hash password
                    Role = "Customer",
                    Status = "Hoạt động",
                    CreatRegisterDay = DateTime.Now
                };

                _db.Users.Add(user);
                await _db.SaveChangesAsync();

                TempData["RegisterSuccess"] = "✅ Đăng ký thành công! Bạn có thể đăng nhập ngay.";
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                TempData["RegisterError"] = $"❌ Lỗi: {ex.Message}";
                return RedirectToAction("Index", "Home");
            }
        }

        // ================== POST: /Account/Login (CUSTOMER) ==================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string userNameOrPhone, string password, string? returnUrl)
        {
            if (string.IsNullOrWhiteSpace(userNameOrPhone) || string.IsNullOrWhiteSpace(password))
            {
                TempData["LoginError"] = "❌ Email/SĐT và mật khẩu không được để trống!";
                return RedirectToAction("Index", "Home");
            }

            try
            {
                // Find CUSTOMER user
                var user = await _db.Users.FirstOrDefaultAsync(u =>
                    (u.Email == userNameOrPhone || u.Phone == userNameOrPhone) &&
                    u.Role == "Customer");  // ← IMPORTANT: Customer only

                if (user == null)
                {
                    TempData["LoginError"] = "❌ Thông tin đăng nhập không đúng!";
                    return RedirectToAction("Index", "Home");
                }

                if (user.Status == "Khóa")
                {
                    TempData["LoginError"] = "❌ Tài khoản của bạn đã bị khóa!";
                    return RedirectToAction("Index", "Home");
                }

                // ✅ SignIn with CUSTOMER scheme
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim("UserId", user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.FullName),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, "Customer")  // ← Role
                };

                var claimsIdentity = new ClaimsIdentity(claims, "CustomerScheme");
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
                };

                // SignIn with CUSTOMER scheme
                await HttpContext.SignInAsync(
                    "CustomerScheme",  // ← Use CustomerScheme
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

                TempData["LoginSuccess"] = "✅ Đăng nhập thành công!";

                if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl);

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                TempData["LoginError"] = $"❌ Lỗi: {ex.Message}";
                return RedirectToAction("Index", "Home");
            }
        }

        // ================== POST: /Account/Logout (CUSTOMER) ==================
        [HttpPost]
        [Authorize(Policy = "CustomerOnly")]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CustomerScheme");  // ← Use CustomerScheme
            TempData["LogoutSuccess"] = "✅ Đã đăng xuất.";
            return RedirectToAction("Index", "Home");
        }

        // ================== GET: /Account/Profile ==================
        [Authorize(Policy = "CustomerOnly")]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var idClaim = User.FindFirstValue("UserId");
            if (!int.TryParse(idClaim, out var userId))
                return Unauthorized();

            var user = await _db.Users.FindAsync(userId);
            if (user == null) return Unauthorized();

            var vm = ProfileViewModel.FromUser(user);
            return View(vm);
        }
        // ================== GET: /Account/EditProfile ==================
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            var vm = ProfileViewModel.FromUser(user);
            return View(vm);
        }

        // ================== POST: /Account/EditProfile ==================
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(ProfileViewModel model)
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "❌ Dữ liệu không hợp lệ.";
                return View(model);
            }

            try
            {
                user.FullName = model.FullName?.Trim() ?? user.FullName;
                user.Phone = model.Phone?.Trim() ?? user.Phone;
                user.Address = model.Address?.Trim();
                user.Birthday = model.Birthday;
                user.ProvinceCode = model.ProvinceCode;
                user.ImageUrl = model.ImageUrl;
                user.UpdatedAt = DateTime.Now;

                _db.Users.Update(user);
                await _db.SaveChangesAsync();

                TempData["Success"] = "✅ Cập nhật thông tin thành công!";
                return RedirectToAction(nameof(Profile));
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"❌ Lỗi: {ex.Message}";
                return View(model);
            }
        }

        // ================== GET: /Account/ChangePassword ==================
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> ChangePassword()
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            return View();
        }

        // ================== POST: /Account/ChangePassword ==================
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ProfileViewModel model)
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            // Validate
            if (string.IsNullOrWhiteSpace(model.CurrentPassword))
            {
                TempData["Error"] = "❌ Vui lòng nhập mật khẩu hiện tại.";
                return View();
            }

            if (string.IsNullOrWhiteSpace(model.NewPassword))
            {
                TempData["Error"] = "❌ Vui lòng nhập mật khẩu mới.";
                return View();
            }

            if (model.NewPassword != model.ConfirmPassword)
            {
                TempData["Error"] = "❌ Mật khẩu xác nhận không khớp.";
                return View();
            }

            if (model.NewPassword.Length < 6)
            {
                TempData["Error"] = "❌ Mật khẩu mới phải ít nhất 6 ký tự.";
                return View();
            }

            try
            {
                // Verify current password
                if (!VerifyPassword(model.CurrentPassword, user.Password ?? ""))
                {
                    TempData["Error"] = "❌ Mật khẩu hiện tại không đúng.";
                    return View();
                }

                // Update password
                user.Password = HashPassword(model.NewPassword);
                user.UpdatedAt = DateTime.Now;

                _db.Users.Update(user);
                await _db.SaveChangesAsync();

                TempData["Success"] = "✅ Đổi mật khẩu thành công!";
                return RedirectToAction(nameof(Profile));
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"❌ Lỗi: {ex.Message}";
                return View();
            }
        }
    }
}
