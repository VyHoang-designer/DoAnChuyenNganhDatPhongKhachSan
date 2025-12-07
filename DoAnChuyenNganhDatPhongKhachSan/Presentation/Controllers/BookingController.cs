using System.Data;
using System.Security.Claims;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Presentation.Models;

namespace Presentation.Controllers
{
    [Authorize(Policy = "CustomerOnly")]
    public class BookingController : Controller
    {
        private readonly ApplicationDbContext _db;
        private const int BUFFER_DAYS = 1;
        private const string CART_SESSION_KEY = "BookingCart";

        public BookingController(ApplicationDbContext db)
        {
            _db = db;
        }

        // ================== HELPERS ==================

        private bool IsRoomAvailableSync(int roomId, DateTime checkIn, DateTime checkOut)
        {
            var blockedStatuses = new[]
            {
                BookingDetailStatus.PendingConfirmation,
                BookingDetailStatus.Confirmed
            };

            var ciDate = checkIn.Date;
            var coDate = checkOut.Date;

            if (ciDate >= coDate)
                return false;

            var hasConflict = _db.BookingDetails
                .Where(d =>
                    d.RoomId == roomId &&
                    blockedStatuses.Contains(d.Status) &&
                    ciDate < d.CheckOut.Date.AddDays(BUFFER_DAYS) &&
                    d.CheckIn.Date < coDate
                )
                .Any();

            return !hasConflict;
        }

        private static string GenerateOrderCode()
            => $"ORD{DateTime.UtcNow:yyyyMMddHHmm}{Guid.NewGuid():N}".Substring(0, 20).ToUpper();

        private async Task<User?> GetCurrentUserAsync()
        {
            var idClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(idClaim, out var uid))
            {
                var user = await _db.Users.FindAsync(uid);
                if (user != null) return user;
            }

            var fullName = User.FindFirstValue(ClaimTypes.Name);
            if (!string.IsNullOrWhiteSpace(fullName))
                return await _db.Users.FirstOrDefaultAsync(u => u.FullName == fullName);

            return null;
        }

        /// <summary>
        /// Lấy giỏ hàng từ session (danh sách BookingViewModel)
        /// </summary>
        private List<BookingViewModel> GetCart()
        {
                                                                                                                                                                            var json = HttpContext.Session.GetString(CART_SESSION_KEY);
            if (string.IsNullOrEmpty(json))
                return new List<BookingViewModel>();

            return System.Text.Json.JsonSerializer.Deserialize<List<BookingViewModel>>(json) ?? new();
        }

        /// <summary>
        /// Lưu giỏ hàng vào session
        /// </summary>
        private void SaveCart(List<BookingViewModel> items)
        {
            var json = System.Text.Json.JsonSerializer.Serialize(items);
            HttpContext.Session.SetString(CART_SESSION_KEY, json);
        }

        /// <summary>
        /// Xóa giỏ hàng
        /// </summary>
        private void ClearCart()
        {
            HttpContext.Session.Remove(CART_SESSION_KEY);
        }

        // ================== GET: /Booking/Create (Single Room) ==================
        /// <summary>
        /// Tạo đơn 1 phòng trực tiếp (không thông qua giỏ)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Create(int roomId, DateTime? checkIn, DateTime? checkOut, int guests = 1)
        {
            var room = await _db.Rooms
                .Include(r => r.RoomType)
                    .ThenInclude(rt => rt.RoomFeatures)
                        .ThenInclude(rf => rf.Feature)
                .Include(r => r.RoomType)
                    .ThenInclude(rt => rt.RoomFacilities)
                        .ThenInclude(rf => rf.Facility)
                .Include(r => r.RoomImages)
                .FirstOrDefaultAsync(r => r.Id == roomId && r.IsActive);

            if (room == null)
            {
                TempData["Error"] = "❌ Phòng không tồn tại.";
                return RedirectToAction("Rooms", "Home");
            }

            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            var ci = (checkIn ?? DateTime.Today).Date;
            var co = (checkOut ?? DateTime.Today.AddDays(1)).Date;

            if (ci >= co)
            {
                TempData["Error"] = "❌ Ngày trả phòng phải lớn hơn ngày nhận phòng.";
                return RedirectToAction("Rooms", "Home");
            }

            if (guests < 1 || guests > room.RoomType.MaxGuests)
                guests = Math.Min(guests, room.RoomType.MaxGuests);

            if (!IsRoomAvailableSync(room.Id, ci, co))
            {
                TempData["Error"] = "❌ Phòng này không trống trong khoảng thời gian đó.";
                return RedirectToAction("Rooms", "Home");
            }

            var nights = (co - ci).Days;
            var pricePerNight = room.RoomType.PricePerNight;
            var totalPrice = nights * pricePerNight;

            var vm = new BookingViewModel
            {
                Room = room,
                User = user,
                CheckIn = ci,
                CheckOut = co,
                Guests = guests,
                Nights = nights,
                TotalPrice = totalPrice
            };

            return View(vm);
        }

        // ================== POST: /Booking/Create (Confirm 1 Room) ==================
        public class BookingCreateRequest
        {
            public int RoomId { get; set; }
            public DateTime CheckIn { get; set; }
            public DateTime CheckOut { get; set; }
            public int Guests { get; set; } = 1;
            public string? Note { get; set; }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BookingCreateRequest model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "❌ Dữ liệu không hợp lệ.";
                return RedirectToAction(nameof(Create), new { roomId = model.RoomId });
            }

            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            var room = await _db.Rooms
                .Include(r => r.RoomType)
                .FirstOrDefaultAsync(r => r.Id == model.RoomId && r.IsActive);

            if (room == null)
            {
                TempData["Error"] = "❌ Phòng không tồn tại.";
                return NotFound();
            }

            var ci = model.CheckIn.Date;
            var co = model.CheckOut.Date;

            if (ci >= co)
            {
                TempData["Error"] = "❌ Ngày trả phòng phải lớn hơn ngày nhận phòng.";
                return RedirectToAction(nameof(Create), new { roomId = model.RoomId, checkIn = ci, checkOut = co });
            }

            if (model.Guests < 1 || model.Guests > room.RoomType.MaxGuests)
            {
                TempData["Error"] = $"❌ Số khách phải từ 1 đến {room.RoomType.MaxGuests}.";
                return RedirectToAction(nameof(Create), new { roomId = model.RoomId });
            }

            var nights = (co - ci).Days;
            var pricePerNight = room.RoomType.PricePerNight;
            var totalPrice = nights * pricePerNight;

            // Transaction
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            try
            {
                // Double-check
                if (!IsRoomAvailableSync(room.Id, ci, co))
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = "❌ Phòng không còn trống. Vui lòng chọn ngày khác.";
                    return RedirectToAction(nameof(Create), new { roomId = model.RoomId });
                }

                // Create order
                var order = new BookingOrder
                {
                    OrderCode = GenerateOrderCode(),
                    UserId = user.Id,
                    Status = "Chờ xác nhận",
                    CreatedAt = DateTime.UtcNow,
                    CheckIn = ci,
                    CheckOut = co,
                    TotalPrice = totalPrice,
                    BookingDetails = new List<BookingDetail>()
                };

                // Create detail
                var detail = new BookingDetail
                {
                    RoomId = room.Id,
                    CheckIn = ci,
                    CheckOut = co,
                    Price = pricePerNight,
                    NumberOfNights = nights,
                    TotalPrice = totalPrice,
                    Note = model.Note,
                    Status = BookingDetailStatus.PendingConfirmation,
                    CreatedAt = DateTime.UtcNow
                };

                order.BookingDetails.Add(detail);
                _db.BookingOrders.Add(order);
                await _db.SaveChangesAsync();
                await tx.CommitAsync();

                return RedirectToAction(nameof(Invoice), new { id = order.Id });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                TempData["Error"] = $"❌ Lỗi: {ex.Message}";
                return RedirectToAction(nameof(Create), new { roomId = model.RoomId });
            }
        }

        // ================== GET: /Booking/AddToCart ==================
        [HttpGet]
        public async Task<IActionResult> AddToCart(int roomId, DateTime? checkIn, DateTime? checkOut, int guests = 1)
        {
            var room = await _db.Rooms
                .Include(r => r.RoomType)
                .FirstOrDefaultAsync(r => r.Id == roomId && r.IsActive);

            if (room == null)
            {
                TempData["Error"] = "❌ Phòng không tồn tại.";
                return RedirectToAction("Rooms", "Home");
            }

            var ci = (checkIn ?? DateTime.Today).Date;
            var co = (checkOut ?? DateTime.Today.AddDays(1)).Date;

            if (ci >= co)
            {
                TempData["Error"] = "❌ Ngày trả phòng phải lớn hơn ngày nhận phòng.";
                return RedirectToAction("Rooms", "Home");
            }

            if (guests < 1 || guests > room.RoomType.MaxGuests)
                guests = Math.Min(guests, room.RoomType.MaxGuests);

            if (!IsRoomAvailableSync(room.Id, ci, co))
            {
                TempData["Error"] = "❌ Phòng không trống trong khoảng thời gian đó.";
                return RedirectToAction("Rooms", "Home");
            }

            var cart = GetCart();
            var nights = (co - ci).Days;
            var pricePerNight = room.RoomType.PricePerNight;
            var totalPrice = nights * pricePerNight;

            // ✅ Tạo BookingViewModel item cho giỏ
            var cartItem = new BookingViewModel
            {
                RoomId = room.Id,
                RoomName = room.Name,
                RoomTypeName = room.RoomType.Name,
                CheckIn = ci,
                CheckOut = co,
                Guests = guests,
                TotalPrice = totalPrice,
                Nights = nights,
                PricePerNight = pricePerNight
            };

            // Check if already in cart
            var existing = cart.FirstOrDefault(c => c.RoomId == room.Id && c.CheckIn == ci && c.CheckOut == co);
            if (existing != null)
            {
                TempData["Info"] = "ℹ️ Phòng này đã có trong giỏ.";
                return RedirectToAction(nameof(ViewCart));
            }

            cart.Add(cartItem);
            SaveCart(cart);

            TempData["Success"] = $"✅ Đã thêm {room.Name} vào giỏ.";
            return RedirectToAction(nameof(ViewCart));
        }

        // ================== GET: /Booking/ViewCart ==================
        [HttpGet]
        public async Task<IActionResult> ViewCart()
        {
            var cart = GetCart();
            var facilities = await _db.Facilities.ToListAsync();

            // ✅ Tạo ViewModel chứa giỏ hàng
            var vm = new BookingViewModel
            {
                CartItems = cart,      // ← Danh sách items trong giỏ
                Facilities = facilities
            };           
            return View(vm);
        }

        // ================== POST: /Booking/RemoveFromCart ==================
        [HttpPost]
        public IActionResult RemoveFromCart(int roomId, DateTime checkIn)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.RoomId == roomId && c.CheckIn == checkIn);

            if (item != null)
            {
                cart.Remove(item);
                SaveCart(cart);
                TempData["Success"] = "✅ Đã xóa khỏi giỏ.";
            }

            return RedirectToAction(nameof(ViewCart));
        }

        // ================== POST: /Booking/Checkout ==================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCart();
            if (!cart.Any())
            {
                TempData["Error"] = "❌ Giỏ hàng trống.";
                return RedirectToAction(nameof(ViewCart));
            }

            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            try
            {
                // Double-check availability
                foreach (var item in cart)
                {
                    if (!IsRoomAvailableSync(item.RoomId, item.CheckIn, item.CheckOut))
                    {
                        await tx.RollbackAsync();
                        TempData["Error"] = $"❌ Phòng {item.RoomName} không còn trống.";
                        return RedirectToAction(nameof(ViewCart));
                    }
                }

                var minCheckIn = cart.Min(c => c.CheckIn);
                var maxCheckOut = cart.Max(c => c.CheckOut);
                var totalPrice = cart.Sum(c => c.TotalPrice);

                var order = new BookingOrder
                {
                    OrderCode = GenerateOrderCode(),
                    UserId = user.Id,
                    Status = "Chờ xác nhận",
                    CreatedAt = DateTime.UtcNow,
                    CheckIn = minCheckIn,
                    CheckOut = maxCheckOut,
                    TotalPrice = totalPrice,
                    BookingDetails = new List<BookingDetail>()
                };

                foreach (var item in cart)
                {
                    var room = await _db.Rooms
                        .Include(r => r.RoomType)
                        .FirstOrDefaultAsync(r => r.Id == item.RoomId);

                    if (room == null)
                        throw new Exception($"Phòng {item.RoomId} không tìm thấy");

                    var detail = new BookingDetail
                    {
                        RoomId = item.RoomId,
                        CheckIn = item.CheckIn,
                        CheckOut = item.CheckOut,
                        Price = item.TotalPrice / item.Nights,  // ← Tính giá/đêm từ tổng
                        NumberOfNights = item.Nights,
                        TotalPrice = item.TotalPrice,
                        Status = BookingDetailStatus.PendingConfirmation,
                        CreatedAt = DateTime.UtcNow
                    };

                    order.BookingDetails.Add(detail);
                }

                _db.BookingOrders.Add(order);
                await _db.SaveChangesAsync();
                await tx.CommitAsync();

                ClearCart();
                return RedirectToAction(nameof(Invoice), new { id = order.Id });
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                TempData["Error"] = $"❌ Lỗi: {ex.Message}";
                return RedirectToAction(nameof(ViewCart));
            }
        }

        // ================== GET: /Booking/Invoice/{id} ==================
        [HttpGet]
        public async Task<IActionResult> Invoice(int id)
        {
            var order = await _db.BookingOrders
                .Include(o => o.User)
                .Include(o => o.BookingDetails)
                    .ThenInclude(d => d.Room)
                        .ThenInclude(r => r.RoomType)
                .Include(o => o.BookingDetails)
                    .ThenInclude(d => d.Room)
                        .ThenInclude(r => r.RoomImages)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
                return NotFound();

            var vm = new BookingViewModel
            {
                BookingOrder = order,
                User = order.User,
                CheckIn = order.CheckIn,
                CheckOut = order.CheckOut,
                BookingDetails = order.BookingDetails.ToList(),
                TotalPrice = order.TotalPrice,
                Nights = (order.CheckOut.Date - order.CheckIn.Date).Days
            };

            return View(vm);
        }

        // ================== POST: /Booking/Cancel ==================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int bookingId)
        {
            var order = await _db.BookingOrders
                .Include(o => o.BookingDetails)
                .FirstOrDefaultAsync(o => o.Id == bookingId);

            if (order == null)
            {
                TempData["Error"] = "❌ Không tìm thấy đơn.";
                return RedirectToAction(nameof(Invoice), new { id = bookingId });
            }

            if (order.Status == "Đã hủy")
            {
                TempData["Info"] = "ℹ️ Đơn này đã hủy rồi.";
                return RedirectToAction(nameof(Invoice), new { id = bookingId });
            }

            order.Status = "Đã hủy";
            order.CancelledAt = DateTime.UtcNow;

            foreach (var detail in order.BookingDetails)
            {
                detail.Status = BookingDetailStatus.Cancelled;
                detail.UpdatedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();

            TempData["Success"] = "✅ Đã hủy thành công!";
            return RedirectToAction(nameof(Invoice), new { id = bookingId });
        }

        // ================== GET: /Booking/MyBookings ==================
        [HttpGet]
        public async Task<IActionResult> MyBookings()
        {
            var user = await GetCurrentUserAsync();
            if (user == null)
                return Unauthorized();

            var orders = await _db.BookingOrders
                .Where(o => o.UserId == user.Id)
                .Include(o => o.BookingDetails)
                    .ThenInclude(d => d.Room)
                        .ThenInclude(r => r.RoomType)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            return View(orders);
        }

    }

}
