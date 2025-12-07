using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Presentation.Models;

[Authorize(Policy = "AdminOnly")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    public AdminController(ApplicationDbContext db)
    {
        _db = db;
    }
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            var today = DateTime.Today;

            var vm = new AdminDashboardViewModel
            {
                // ===== ROOM STATS =====
                TotalRoomTypes = await _db.RoomTypes.CountAsync(),
                TotalRooms = await _db.Rooms.CountAsync(),
                EmptyRooms = await _db.Rooms.CountAsync(r => r.Status == "Trống"),
                CurrentBookedRooms = await _db.Rooms.CountAsync(r => r.Status == "Đã đặt"),

                // ===== CUSTOMER STATS =====
                RegisteredCustomers = await _db.Users
                    .CountAsync(u => u.Role == "Customer"),

                // Khách hàng có đơn mới đặt hôm nay
                NewCustomers = await _db.BookingOrders
                    .Where(o => o.CreatedAt.Date == today && o.Status != "Đã hủy")
                    .Select(o => o.UserId)
                    .Distinct()
                    .CountAsync(),

                // ===== BOOKING STATS =====
                CancelledRooms = await _db.BookingOrders
                    .CountAsync(o => o.Status == "Đã hủy"),

                PendingBookings = await _db.BookingOrders
                    .CountAsync(o => o.Status == "Chờ xác nhận"),

                ConfirmedBookings = await _db.BookingOrders
                    .CountAsync(o => o.Status == "Đã xác nhận"),

                // ===== REVIEW & FEEDBACK STATS =====
                RatingCount = await _db.RatingReviews.CountAsync(),
                UnreadReviews = await _db.RatingReviews
                    .CountAsync(r => !(r.IsRead ?? false)),

                FeedbackCount = await _db.ContactDetails.CountAsync(),
                UnreadFeedbacks = await _db.ContactDetails
                    .CountAsync(c => !c.IsRead),

                // ===== REVENUE STATS =====
                TotalRevenue = await _db.BookingOrders
                    .Where(o => o.Status == "Đã thanh toán")
                    .SumAsync(o => (decimal?)o.TotalPrice) ?? 0m,

                TodayRevenue = await _db.BookingOrders
                    .Where(o => o.Status == "Đã thanh toán" &&
                               o.CreatedAt.Date == today)
                    .SumAsync(o => (decimal?)o.TotalPrice) ?? 0m
            };

            return View(vm);
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"❌ Lỗi tải dashboard: {ex.Message}";
            return RedirectToAction("Index", "Home");
        }
    }

    private void UpdateOrderStatusAndTotal(BookingOrder order)
    {
        var valid = order.BookingDetails.Where(d => d.Status != BookingDetailStatus.Cancelled).ToList();

        // Tổng tiền: chỉ cộng các phòng chưa bị huỷ
        order.TotalPrice = valid.Sum(d => d.TotalPrice);

        // CheckIn/CheckOut
        if (valid.Any())
        {
            order.CheckIn = valid.Min(d => d.CheckIn);
            order.CheckOut = valid.Max(d => d.CheckOut);
        }

        // Trạng thái tổng hợp đúng!
        if (order.BookingDetails.All(d => d.Status == BookingDetailStatus.Cancelled))
            order.Status = "Đã hủy";
        else if (valid.All(d => d.Status == BookingDetailStatus.Paid) && valid.Any())
            order.Status = "Đã thanh toán";
        else if (valid.All(d => d.Status == BookingDetailStatus.Confirmed || d.Status == BookingDetailStatus.Paid) && valid.Any())
            order.Status = "Đã xác nhận";
        else if (order.BookingDetails.Any(d => d.Status == BookingDetailStatus.PendingConfirmation))
            order.Status = "Chờ xác nhận";
        else
            order.Status = "Chờ xác nhận";
    }

    /// <summary>
    /// Cập nhật CheckIn/CheckOut của đơn từ các BookingDetails
    /// </summary>
    private void UpdateOrderCheckInOut(BookingOrder order)
    {
        if (order.BookingDetails.Any())
        {
            order.CheckIn = order.BookingDetails.Min(d => d.CheckIn);
            order.CheckOut = order.BookingDetails.Max(d => d.CheckOut);
        }
    }

    // ================== GET: /Admin/Admin/NewBookings ==================
    [HttpGet]
    public async Task<IActionResult> NewBookings(string? search)
    {
        try
        {
            var query = _db.BookingOrders
                .Include(o => o.User)
                .Include(o => o.BookingDetails)
                    .ThenInclude(d => d.Room)
                        .ThenInclude(r => r.RoomType)
                // ✅ Chỉ lấy đơn có phòng chờ xác nhận (enum check)
                .Where(o => o.BookingDetails.Any(d =>
                    d.Status == BookingDetailStatus.PendingConfirmation))
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(o =>
                    o.OrderCode.ToLower().Contains(search) ||
                    o.User.FullName.ToLower().Contains(search) ||
                    o.User.Phone.Contains(search) ||
                    o.BookingDetails.Any(d =>
                        d.Room.Name.ToLower().Contains(search) ||
                        d.Room.RoomType.Name.ToLower().Contains(search)));
            }

            var bookings = await query
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            ViewBag.SearchTerm = search;
            ViewBag.TotalCount = bookings.Count;

            return View(bookings);
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"❌ Lỗi: {ex.Message}";
            return RedirectToAction("Dashboard");
        }
    }

    // ================== POST: /Admin/Admin/ConfirmRoom ==================
    /// <summary>
    /// Xác nhận 1 phòng trong đơn
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmRoom(int detailId)
    {
        try
        {
            var detail = await _db.BookingDetails
                .Include(d => d.Room)
                .Include(d => d.BookingOrder)
                    .ThenInclude(o => o.BookingDetails)
                .FirstOrDefaultAsync(d => d.Id == detailId);

            if (detail == null)
                return NotFound();

            // ✅ Check using Enum
            if (detail.Status != BookingDetailStatus.PendingConfirmation)
            {
                TempData["Error"] = "❌ Phòng này đã được xử lý.";
                return RedirectToAction(nameof(NewBookings));
            }

            // ✅ Update BookingDetail
            detail.Status = BookingDetailStatus.Confirmed;
            detail.UpdatedAt = DateTime.Now;

            // ✅ Update Room status (string)
            detail.Room.Status = "Đã đặt";

            // ✅ Update BookingOrder status (string)
            UpdateOrderStatusAndTotal(detail.BookingOrder);
            detail.BookingOrder.UpdatedAt = DateTime.Now;

            // If all confirmed, set ConfirmedAt
            if (detail.BookingOrder.Status == "Đã xác nhận")
                detail.BookingOrder.ConfirmedAt = DateTime.Now;

            UpdateOrderCheckInOut(detail.BookingOrder);

            await _db.SaveChangesAsync();

            TempData["Success"] = $"✅ Đã xác nhận phòng {detail.Room.Name}";
            return RedirectToAction(nameof(NewBookings));
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"❌ Lỗi: {ex.Message}";
            return RedirectToAction(nameof(NewBookings));
        }
    }

    // ================== POST: /Admin/Admin/CancelRoom ==================
    /// <summary>
    /// Hủy 1 phòng trong đơn
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelRoom(int detailId)
    {
        try
        {
            var detail = await _db.BookingDetails
                .Include(d => d.Room)
                .Include(d => d.BookingOrder)
                    .ThenInclude(o => o.BookingDetails)
                .FirstOrDefaultAsync(d => d.Id == detailId);

            if (detail == null)
                return NotFound();

            // ✅ Check using Enum
            if (detail.Status == BookingDetailStatus.Cancelled)
            {
                TempData["Info"] = "ℹ️ Phòng này đã hủy trước đó.";
                return RedirectToAction(nameof(NewBookings));
            }

            // ✅ Update BookingDetail (enum)
            detail.Status = BookingDetailStatus.Cancelled;
            detail.UpdatedAt = DateTime.Now;

            // ✅ Update Room status (string)
            detail.Room.Status = "Trống";

            // ✅ Update BookingOrder status (string)
            UpdateOrderStatusAndTotal(detail.BookingOrder);
            detail.BookingOrder.UpdatedAt = DateTime.Now;

            UpdateOrderCheckInOut(detail.BookingOrder);

            await _db.SaveChangesAsync();

            TempData["Success"] = $"✅ Đã hủy phòng {detail.Room.Name}";
            return RedirectToAction(nameof(NewBookings));
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"❌ Lỗi: {ex.Message}";
            return RedirectToAction(nameof(NewBookings));
        }
    }

    // ================== POST: /Admin/Admin/ConfirmAllRooms ==================
    /// <summary>
    /// Xác nhận TOÀN BỘ phòng trong đơn cùng lúc
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmAllRooms(int orderId)
    {
        try
        {
            var order = await _db.BookingOrders
                .Include(o => o.BookingDetails)
                    .ThenInclude(d => d.Room)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                return NotFound();

            // ✅ Get pending using Enum
            var pendingDetails = order.BookingDetails
                .Where(d => d.Status == BookingDetailStatus.PendingConfirmation)
                .ToList();

            if (!pendingDetails.Any())
            {
                TempData["Info"] = "ℹ️ Tất cả phòng đã xác nhận.";
                return RedirectToAction(nameof(NewBookings));
            }

            // ✅ Update all BookingDetails (enum)
            foreach (var detail in pendingDetails)
            {
                detail.Status = BookingDetailStatus.Confirmed;
                detail.UpdatedAt = DateTime.Now;
                detail.Room.Status = "Đã đặt";
            }

            // ✅ Update BookingOrder (string)
            UpdateOrderStatusAndTotal(order);
            order.ConfirmedAt = DateTime.Now;
            order.UpdatedAt = DateTime.Now;

            UpdateOrderCheckInOut(order);

            await _db.SaveChangesAsync();

            TempData["Success"] = $"✅ Đã xác nhận {pendingDetails.Count} phòng";
            return RedirectToAction(nameof(NewBookings));
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"❌ Lỗi: {ex.Message}";
            return RedirectToAction(nameof(NewBookings));
        }
    }

    // ================== POST: /Admin/Admin/CancelAllRooms ==================
    /// <summary>
    /// Hủy TOÀN BỘ đơn (hủy tất cả phòng)
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelAllRooms(int orderId)
    {
        try
        {
            var order = await _db.BookingOrders
                .Include(o => o.BookingDetails)
                    .ThenInclude(d => d.Room)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                return NotFound();

            // ✅ Check using string
            if (order.Status == "Đã hủy")
            {
                TempData["Info"] = "ℹ️ Đơn này đã hủy trước đó.";
                return RedirectToAction(nameof(NewBookings));
            }

            // ✅ Hủy tất cả BookingDetails (enum)
            foreach (var detail in order.BookingDetails)
            {
                detail.Status = BookingDetailStatus.Cancelled;
                detail.UpdatedAt = DateTime.Now;
                detail.Room.Status = "Trống";
            }

            // ✅ Mark order as cancelled (string)
            order.Status = "Đã hủy";
            order.CancelledAt = DateTime.Now;
            order.UpdatedAt = DateTime.Now;

            await _db.SaveChangesAsync();

            TempData["Success"] = $"✅ Đã hủy đơn {order.OrderCode} ({order.BookingDetails.Count} phòng)";
            return RedirectToAction(nameof(NewBookings));
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"❌ Lỗi: {ex.Message}";
            return RedirectToAction(nameof(NewBookings));
        }
    }
    // ================== GET: /Admin/Admin/PaymentBookings ==================
    /// <summary>
    /// Hiển thị danh sách phòng chờ thanh toán (Status = Confirmed)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> PaymentBookings(string? search)
    {
        try
        {
            var today = DateTime.Today;

            var query = _db.BookingDetails
                .Include(d => d.BookingOrder)
                    .ThenInclude(o => o.User)
                .Include(d => d.Room)
                    .ThenInclude(r => r.RoomType)
                // ✅ Chỉ lấy BookingDetail đã xác nhận, chưa thanh toán (enum)
                .Where(d => d.Status == BookingDetailStatus.Confirmed)
                .AsQueryable();

            // Search
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(d =>
                    d.BookingOrder.OrderCode.ToLower().Contains(search) ||
                    d.BookingOrder.User.FullName.ToLower().Contains(search) ||
                    d.BookingOrder.User.Phone.Contains(search) ||
                    d.Room.Name.ToLower().Contains(search) ||
                    d.Room.RoomType.Name.ToLower().Contains(search));
            }

            var details = await query.ToListAsync();

            // Tính toán thông tin thanh toán
            var list = details.Select(d =>
            {
                var totalDays = (d.CheckOut - d.CheckIn).Days;
                if (totalDays < 1) totalDays = 1;

                var remaining = (d.CheckOut - today).Days;
                if (remaining < 0) remaining = 0;

                bool isExpired = today > d.CheckOut;

                // Tính số đêm cần thanh toán
                int stayDays;
                if (today >= d.CheckOut)
                {
                    // Đã tới hoặc quá ngày trả: tính đủ
                    stayDays = totalDays;
                }
                else if (today <= d.CheckIn)
                {
                    // Thanh toán sớm hơn cả ngày nhận: tối thiểu 1 đêm
                    stayDays = 1;
                }
                else
                {
                    // Trả phòng sớm: từ ngày nhận đến hôm nay
                    stayDays = (today - d.CheckIn).Days;
                }

                if (stayDays < 1) stayDays = 1;

                var pricePerNight = d.Room.RoomType.PricePerNight;
                var amountIfPayToday = stayDays * pricePerNight;

                return new PaymentBookingViewModel
                {
                    DetailId = d.Id,
                    Order = d.BookingOrder,
                    Detail = d,
                    Room = d.Room,
                    User = d.BookingOrder.User,
                    TotalDays = totalDays,
                    RemainingDays = remaining,
                    IsExpired = isExpired,
                    AmountIfPayToday = amountIfPayToday,
                    StayDaysCharged = stayDays  // Số đêm sẽ tính tiền
                };
            }).OrderByDescending(x => x.Detail.CheckOut).ToList();

            ViewBag.SearchTerm = search;
            ViewBag.TotalCount = list.Count;
            ViewBag.TotalAmount = list.Sum(x => x.AmountIfPayToday);

            return View(list);
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"❌ Lỗi: {ex.Message}";
            return RedirectToAction("Dashboard");
        }
    }

    // ================== POST: /Admin/Admin/ConfirmPayment ==================
    /// <summary>
    /// Xác nhận thanh toán cho 1 phòng
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmPayment(int id)
    {
        try
        {
            var detail = await _db.BookingDetails
                .Include(d => d.Room)
                    .ThenInclude(r => r.RoomType)
                .Include(d => d.BookingOrder)
                    .ThenInclude(o => o.BookingDetails)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (detail == null)
                return NotFound();

            // ✅ Check status using Enum
            if (detail.Status != BookingDetailStatus.Confirmed)
            {
                TempData["Error"] = "❌ Phòng này không phải trạng thái chờ thanh toán.";
                return RedirectToAction(nameof(PaymentBookings));
            }

            var today = DateTime.Today;
            var totalDays = (detail.CheckOut - detail.CheckIn).Days;
            if (totalDays < 1) totalDays = 1;

            // Tính số đêm cần thanh toán
            int stayDays;
            if (today >= detail.CheckOut)
            {
                stayDays = totalDays;
            }
            else if (today <= detail.CheckIn)
            {
                stayDays = 1;
            }
            else
            {
                stayDays = (today - detail.CheckIn).Days;
            }

            if (stayDays < 1) stayDays = 1;

            var pricePerNight = detail.Room.RoomType.PricePerNight;
            var amount = stayDays * pricePerNight;

            // ✅ Update BookingDetail
            detail.Price = amount;  // Lưu tiền thanh toán
            detail.NumberOfNights = stayDays;
            detail.TotalPrice = amount;
            detail.Status = BookingDetailStatus.Paid;  // ← Enum
            detail.UpdatedAt = DateTime.Now;

            // ✅ Update Room status
            detail.Room.Status = "Trống";

            // ✅ Update BookingOrder status
            UpdateOrderStatusAndTotal(detail.BookingOrder);
            detail.BookingOrder.UpdatedAt = DateTime.Now;

            // If all paid, set PaidAt
            if (detail.BookingOrder.Status == "Đã thanh toán")
            {
                detail.BookingOrder.PaidAt = DateTime.Now;
            }

            await _db.SaveChangesAsync();

            TempData["Success"] = $"✅ Đã xác nhận thanh toán phòng {detail.Room.Name} - {amount:N0} VND";
            return RedirectToAction(nameof(PaymentBookings));
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"❌ Lỗi: {ex.Message}";
            return RedirectToAction(nameof(PaymentBookings));
        }
    }

    // ================== POST: /Admin/Admin/ConfirmAllPayments ==================
    /// <summary>
    /// Xác nhận thanh toán cho TẤT CẢ phòng trong đơn
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmAllPayments(int orderId)
    {
        try
        {
            var order = await _db.BookingOrders
                .Include(o => o.BookingDetails)
                    .ThenInclude(d => d.Room)
                        .ThenInclude(r => r.RoomType)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                return NotFound();

            // ✅ Get confirmed details (not yet paid)
            var confirmedDetails = order.BookingDetails
                .Where(d => d.Status == BookingDetailStatus.Confirmed)
                .ToList();

            if (!confirmedDetails.Any())
            {
                TempData["Info"] = "ℹ️ Tất cả phòng đã thanh toán.";
                return RedirectToAction(nameof(PaymentBookings));
            }

            var today = DateTime.Today;
            var totalPaid = 0m;

            // ✅ Process each detail
            foreach (var detail in confirmedDetails)
            {
                var totalDays = (detail.CheckOut - detail.CheckIn).Days;
                if (totalDays < 1) totalDays = 1;

                int stayDays;
                if (today >= detail.CheckOut)
                    stayDays = totalDays;
                else if (today <= detail.CheckIn)
                    stayDays = 1;
                else
                    stayDays = (today - detail.CheckIn).Days;

                if (stayDays < 1) stayDays = 1;

                var amount = stayDays * detail.Room.RoomType.PricePerNight;

                detail.Price = amount;
                detail.NumberOfNights = stayDays;
                detail.TotalPrice = amount;
                detail.Status = BookingDetailStatus.Paid;
                detail.UpdatedAt = DateTime.Now;
                detail.Room.Status = "Trống";

                totalPaid += amount;
            }

            // ✅ Update BookingOrder
            UpdateOrderStatusAndTotal(order);
            order.PaidAt = DateTime.Now;
            order.UpdatedAt = DateTime.Now;

            await _db.SaveChangesAsync();

            TempData["Success"] = $"✅ Xác nhận thanh toán {confirmedDetails.Count} phòng - Tổng: {totalPaid:N0} VND";
            return RedirectToAction(nameof(PaymentBookings));
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"❌ Lỗi: {ex.Message}";
            return RedirectToAction(nameof(PaymentBookings));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelBooking(int id)
    {
        try
        {
            // Tìm BookingDetail muốn hủy
            var detail = await _db.BookingDetails
                .Include(d => d.Room)
                .Include(d => d.BookingOrder)
                    .ThenInclude(o => o.BookingDetails)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (detail == null)
                return NotFound();

            if (detail.Status == BookingDetailStatus.Cancelled)
            {
                TempData["Info"] = "ℹ️ Phòng này đã bị hủy trước đó.";
                return RedirectToAction("PaymentBookings");
            }

            // Cập nhật trạng thái
            detail.Status = BookingDetailStatus.Cancelled;
            detail.UpdatedAt = DateTime.Now;

            // Phòng trở về trạng thái trống
            detail.Room.Status = "Trống";

            // Cập nhật tổng trạng thái và tổng tiền của đơn, gọi helper
            UpdateOrderStatusAndTotal(detail.BookingOrder);
            detail.BookingOrder.UpdatedAt = DateTime.Now;

            await _db.SaveChangesAsync();

            TempData["Success"] = $"✅ Đã hủy phòng {detail.Room.Name}";
            return RedirectToAction("PaymentBookings");
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"❌ Lỗi: {ex.Message}";
            return RedirectToAction("PaymentBookings");
        }
    }

    // ================== GET: /Admin/Admin/BookingHistory ==================
    /// <summary>
    /// Hiển thị lịch sử tất cả đơn đặt phòng (có filter theo trạng thái)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> BookingHistory(string? search, string? status)
    {
        try
        {
            var query = _db.BookingDetails
                .Include(d => d.BookingOrder)
                    .ThenInclude(o => o.User)
                .Include(d => d.Room)
                    .ThenInclude(r => r.RoomType)
                .AsQueryable();

            // ✅ Filter by BookingOrder.Status (string)
            if (!string.IsNullOrWhiteSpace(status) && status != "Tất cả")
            {
                query = query.Where(d => d.BookingOrder.Status == status);
            }

            // ✅ Search
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(d =>
                    d.BookingOrder.OrderCode.ToLower().Contains(search) ||
                    d.BookingOrder.User.FullName.ToLower().Contains(search) ||
                    d.BookingOrder.User.Phone.Contains(search) ||
                    d.Room.Name.ToLower().Contains(search) ||
                    d.Room.RoomType.Name.ToLower().Contains(search));
            }

            var list = await query
                .OrderByDescending(d => d.BookingOrder.CreatedAt)
                .ToListAsync();

            ViewBag.SearchTerm = search;
            ViewBag.StatusFilter = status;
            ViewBag.TotalCount = list.Count;
            ViewBag.TotalRevenue = list
                .Where(d => d.BookingOrder.Status == "Đã thanh toán")
                .Sum(d => d.TotalPrice);

            return View(list);
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"❌ Lỗi: {ex.Message}";
            return RedirectToAction("Index");
        }
    }
    [HttpGet]
    public async Task<IActionResult> InvoiceView(int orderId)
    {
        try
        {
            var order = await _db.BookingOrders
                .Include(o => o.User)
                .Include(o => o.BookingDetails)
                    .ThenInclude(d => d.Room)
                        .ThenInclude(r => r.RoomType)
                .FirstOrDefaultAsync(o => o.Id == orderId);
            if (order == null)
                return NotFound();

            // Lọc bỏ các BookingDetail đã hủy
            var validDetails = order.BookingDetails
                .Where(d => d.Status != BookingDetailStatus.Cancelled)
                .ToList();
            if (order == null)
                return NotFound();

            var vm = new InvoiceViewModel
            {
                Order = order,
                Customer = order.User,
                Details = validDetails,
                SubTotal = validDetails.Sum(d => d.TotalPrice),
                Tax = order.BookingDetails.Sum(d => d.TotalPrice) * 0.1m,
            };

            vm.Total = vm.SubTotal + vm.Tax;

            return View(vm);
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"❌ Lỗi: {ex.Message}";
            return RedirectToAction("BookingHistory");
        }
    }

    [HttpGet]
    // ================== GET: /Admin/Admin/Customers ==================
    [HttpGet]
    public async Task<IActionResult> Customers(string? search, string? status)
    {
        try
        {
            var query = _db.Users
                .Include(u => u.BookingOrders)
                .Where(u => u.Role == "Customer")  // ← Only customers
                .AsQueryable();

            // Filter by status
            if (!string.IsNullOrWhiteSpace(status) && status != "Tất cả")
            {
                query = query.Where(u => u.Status == status);
            }

            // Search
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(u =>
                    u.FullName.ToLower().Contains(search) ||
                    u.Email.ToLower().Contains(search) ||
                    u.Phone.Contains(search));
            }

            var users = await query
                .OrderByDescending(u => u.CreatRegisterDay)
                .ToListAsync();

            ViewBag.SearchTerm = search;
            ViewBag.StatusFilter = status;
            ViewBag.TotalCustomers = users.Count;

            return View(users);
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"❌ Lỗi: {ex.Message}";
            return RedirectToAction("Dashboard");
        }
    }

    // ================== POST: /Admin/Admin/ChangeUserStatus ==================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeUserStatus(int id, string? statusFilter, string? search)
    {
        try
        {
            var user = await _db.Users.FindAsync(id);

            if (user == null)
                return NotFound();

            // Toggle status
            user.Status = user.Status == "Khóa" ? "Hoạt động" : "Khóa";
            await _db.SaveChangesAsync();

            TempData["Success"] = $"✅ Thay đổi trạng thái {user.FullName} thành: {user.Status}";

            // Redirect back with filters
            if (!string.IsNullOrEmpty(search) || !string.IsNullOrEmpty(statusFilter))
            {
                return RedirectToAction(nameof(Customers),
                    new { search = search, status = statusFilter });
            }

            return RedirectToAction(nameof(Customers));
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"❌ Lỗi: {ex.Message}";
            return RedirectToAction(nameof(Customers));
        }
    }


    [HttpGet]
    public IActionResult Reviews()
    {
        var reviews = _db.RatingReviews
            .Include(r => r.User)
            .Include(r => r.RoomType)
            .OrderByDescending(r => r.CreatedAt)
            .ToList();

        return View(reviews); // model: List<RatingReview>
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult MarkReviewAsRead(int id)
    {
        var review = _db.RatingReviews.FirstOrDefault(r => r.Id == id);
        if (review == null) return NotFound();

        review.IsRead = true;
        _db.SaveChanges();

        return RedirectToAction(nameof(Reviews));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult MarkAllReviewsAsRead()
    {
        var unread = _db.RatingReviews.Where(r => !(r.IsRead ?? false)).ToList();
        foreach (var r in unread)
        {
            r.IsRead = true;
        }
        _db.SaveChanges();

        return RedirectToAction(nameof(Reviews));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteReview(int id)
    {
        var review = _db.RatingReviews.FirstOrDefault(r => r.Id == id);
        if (review == null) return NotFound();

        _db.RatingReviews.Remove(review);
        _db.SaveChanges();

        return RedirectToAction(nameof(Reviews));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteAllReviews()
    {
        var all = _db.RatingReviews.ToList();
        _db.RatingReviews.RemoveRange(all);
        _db.SaveChanges();

        return RedirectToAction(nameof(Reviews));
    }

    [HttpGet]
    public IActionResult Feedbacks()
    {
        var feedbacks = _db.ContactDetails
            .OrderByDescending(c => c.CreatedAt)
            .ToList();

        return View(feedbacks);   // model: List<ContactDetail>
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult MarkFeedbackAsRead(int id)
    {
        var fb = _db.ContactDetails.FirstOrDefault(c => c.Id == id);
        if (fb == null) return NotFound();

        fb.IsRead = true;
        _db.SaveChanges();

        return RedirectToAction(nameof(Feedbacks));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult MarkAllFeedbacksAsRead()
    {
        var all = _db.ContactDetails.Where(c => !c.IsRead).ToList();
        foreach (var fb in all)
        {
            fb.IsRead = true;
        }
        _db.SaveChanges();

        return RedirectToAction(nameof(Feedbacks));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteFeedback(int id)
    {
        var fb = _db.ContactDetails.FirstOrDefault(c => c.Id == id);
        if (fb == null) return NotFound();

        _db.ContactDetails.Remove(fb);
        _db.SaveChanges();

        return RedirectToAction(nameof(Feedbacks));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteAllFeedbacks()
    {
        var all = _db.ContactDetails.ToList();
        _db.ContactDetails.RemoveRange(all);
        _db.SaveChanges();

        return RedirectToAction(nameof(Feedbacks));
    }
    // Liệt kê tất cả phòng, kèm tiện nghi, đặc tính, loại phòng
    [HttpGet]
    public IActionResult GetRooms()
    {
        var rooms = _db.Rooms
            .Include(r => r.RoomType)
                .ThenInclude(rt => rt.RoomFacilities)
                    .ThenInclude(rf => rf.Facility)
            .Include(r => r.RoomType)
                .ThenInclude(rt => rt.RoomFeatures)
                    .ThenInclude(rf => rf.Feature)
            .OrderBy(r => r.RoomType.Name)
            .ThenBy(r => r.Name)
            .ToList();

        ViewBag.AllFacilities = _db.Facilities.ToList();
        ViewBag.AllFeatures = _db.Features.ToList();
        ViewBag.AllRoomTypes = _db.RoomTypes.ToList();

        return View(rooms);
    }

    // Toggle trạng thái hoạt động phòng
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ToggleRoomStatus(int id)
    {
        var room = _db.Rooms.Find(id);
        if (room == null) return NotFound();

        room.IsActive = !room.IsActive;
        _db.SaveChanges();
        return RedirectToAction(nameof(GetRooms));
    }

    // Xóa phòng
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteRoom(int id)
    {
        var room = _db.Rooms.Find(id);
        if (room != null)
        {
            _db.Rooms.Remove(room);
            _db.SaveChanges();
        }
        return RedirectToAction(nameof(GetRooms));
    }

    // Sửa phòng (chỉ cập nhật Room, KHÔNG cập nhật RoomType – muốn update type thì làm ở module riêng)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult EditRoom(
        int RoomId,
        string RoomName,
        string Status,
        string? ImageUrl,
        int RoomTypeId)
    {
        var room = _db.Rooms.Find(RoomId);
        if (room == null) return NotFound();

        room.Name = RoomName;
        room.Status = Status;
        room.ImageUrl = string.IsNullOrWhiteSpace(ImageUrl) ? null : ImageUrl.Trim();
        room.RoomTypeId = RoomTypeId;

        // Không update RoomType luôn ở đây! (để tránh ảnh hưởng tới các phòng cùng loại)
        _db.SaveChanges();
        TempData["EditSuccess"] = "Cập nhật phòng thành công.";
        return RedirectToAction(nameof(GetRooms));
    }

    // Thêm phòng mới (Room), không sửa RoomType
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CreateRoom(
        string RoomName,
        string Status,
        int RoomTypeId,
        string? ImageUrl)
    {
        var room = new Room
        {
            Name = RoomName,
            RoomTypeId = RoomTypeId,
            Status = Status,
            ImageUrl = string.IsNullOrWhiteSpace(ImageUrl) ? null : ImageUrl.Trim(),
            IsActive = true
        };
        _db.Rooms.Add(room);
        _db.SaveChanges();

        TempData["EditSuccess"] = "Thêm phòng mới thành công.";
        return RedirectToAction(nameof(GetRooms));
    }

    [HttpGet]
    public IActionResult GetRoomType()
    {
        var types = _db.RoomTypes
            .Include(x => x.RoomFacilities).ThenInclude(rf => rf.Facility)
            .Include(x => x.RoomFeatures).ThenInclude(rf => rf.Feature)
            .Include(x => x.Rooms)
            .OrderByDescending(x => x.Id)
            .ToList();

        ViewBag.AllFacilities = _db.Facilities.ToList();
        ViewBag.AllFeatures = _db.Features.ToList();
        return View(types);
    }

    // POST: /RoomType/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CreateRoomType(string Name, decimal PricePerNight, int MaxGuests, string? Description, List<int>? SelectedFacilityIds, List<int>? SelectedFeatureIds)
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            TempData["EditError"] = "Tên loại phòng không được để trống!";
            return RedirectToAction(nameof(Index));
        }

        var roomType = new RoomType
        {
            Name = Name.Trim(),
            PricePerNight = PricePerNight,
            MaxGuests = MaxGuests,
            Description = Description
        };
        _db.RoomTypes.Add(roomType);
        _db.SaveChanges();

        // Add facilities/features
        if (SelectedFacilityIds != null)
            foreach (var fid in SelectedFacilityIds.Distinct())
                _db.RoomFacilities.Add(new RoomTypeFacility { RoomTypeId = roomType.Id, FacilityId = fid });

        if (SelectedFeatureIds != null)
            foreach (var fid in SelectedFeatureIds.Distinct())
                _db.RoomFeatures.Add(new RoomTypeFeature { RoomTypeId = roomType.Id, FeatureId = fid });

        _db.SaveChanges();

        TempData["EditSuccess"] = "Đã thêm loại phòng mới.";
        return RedirectToAction(nameof(GetRoomType));
    }

    // POST: /RoomType/Edit
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult EditRoomType(int Id, string Name, decimal PricePerNight, int MaxGuests, string? Description, List<int>? SelectedFacilityIds, List<int>? SelectedFeatureIds)
    {
        var type = _db.RoomTypes.Find(Id);
        if (type == null)
        {
            TempData["EditError"] = "Loại phòng không tồn tại!";
            return RedirectToAction(nameof(GetRoomType));
        }

        type.Name = Name.Trim();
        type.PricePerNight = PricePerNight;
        type.MaxGuests = MaxGuests;
        type.Description = Description;

        // Update facilities/features
        var oldFacilities = _db.RoomFacilities.Where(rf => rf.RoomTypeId == Id).ToList();
        _db.RoomFacilities.RemoveRange(oldFacilities);
        if (SelectedFacilityIds != null)
            foreach (var fid in SelectedFacilityIds.Distinct())
                _db.RoomFacilities.Add(new RoomTypeFacility { RoomTypeId = Id, FacilityId = fid });

        var oldFeatures = _db.RoomFeatures.Where(rf => rf.RoomTypeId == Id).ToList();
        _db.RoomFeatures.RemoveRange(oldFeatures);
        if (SelectedFeatureIds != null)
            foreach (var fid in SelectedFeatureIds.Distinct())
                _db.RoomFeatures.Add(new RoomTypeFeature { RoomTypeId = Id, FeatureId = fid });

        _db.SaveChanges();

        TempData["EditSuccess"] = "Đã cập nhật loại phòng.";
        return RedirectToAction(nameof(GetRoomType));
    }

    // POST: /RoomType/Delete
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteRoomType(int id)
    {
        var type = _db.RoomTypes.Include(rt => rt.Rooms).FirstOrDefault(rt => rt.Id == id);
        if (type == null)
        {
            TempData["EditError"] = "Loại phòng không tồn tại!";
            return RedirectToAction(nameof(GetRoomType));
        }

        if (type.Rooms.Any())
        {
            TempData["EditError"] = "Không thể xoá loại phòng đã có phòng sử dụng!";
            return RedirectToAction(nameof(GetRoomType));
        }

        var facs = _db.RoomFacilities.Where(f => f.RoomTypeId == id).ToList();
        _db.RoomFacilities.RemoveRange(facs);

        var feats = _db.RoomFeatures.Where(f => f.RoomTypeId == id).ToList();
        _db.RoomFeatures.RemoveRange(feats);

        _db.RoomTypes.Remove(type);
        _db.SaveChanges();

        TempData["EditSuccess"] = "Đã xoá loại phòng.";
        return RedirectToAction(nameof(GetRoomType));
    }

    public async Task<IActionResult> Amenities()
        {
            var vm = new AmenitiesViewModel
            {
                Features = await _db.Features.OrderBy(x => x.Name).ToListAsync(),
                Facilities = await _db.Facilities.OrderBy(x => x.Name).ToListAsync()
            };
            return View("Amenities",vm);
        }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateFeature(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["EditError"] = "Tên đặc tính không được để trống.";
            return RedirectToAction(nameof(Amenities));
        }

        bool existed = await _db.Features.AnyAsync(x => x.Name.ToLower() == name.Trim().ToLower());
        if (existed)
        {
            TempData["EditError"] = "Đặc tính đã tồn tại.";
            return RedirectToAction(nameof(Amenities));
        }

        _db.Features.Add(new Feature { Name = name.Trim() });
        await _db.SaveChangesAsync();

        TempData["EditSuccess"] = "Đã thêm đặc tính.";
        return RedirectToAction(nameof(Amenities));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFeature(int id)
    {
        var f = await _db.Features.FirstOrDefaultAsync(x => x.Id == id);
        if (f == null)
        {
            TempData["EditError"] = "Đặc tính không tồn tại.";
            return RedirectToAction(nameof(Amenities));
        }

        _db.Features.Remove(f);
        await _db.SaveChangesAsync();

        TempData["EditSuccess"] = "Đã xoá đặc tính.";
        return RedirectToAction(nameof(Amenities));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateFacility(string name, string? description, string? icon)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["EditError"] = "Tên tiện nghi không được để trống.";
            return RedirectToAction(nameof(Amenities));
        }

        bool existed = await _db.Facilities.AnyAsync(x => x.Name.ToLower() == name.Trim().ToLower());
        if (existed)
        {
            TempData["EditError"] = "Tiện nghi đã tồn tại.";
            return RedirectToAction(nameof(Amenities));
        }

        var fac = new Facility
        {
            Name = name.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            IconUrl = string.IsNullOrWhiteSpace(icon) ? null : icon.Trim()
        };

        _db.Facilities.Add(fac);
        await _db.SaveChangesAsync();

        TempData["EditSuccess"] = "Đã thêm tiện nghi.";
        return RedirectToAction(nameof(Amenities));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFacility(int id)
    {
        var fac = await _db.Facilities.FirstOrDefaultAsync(x => x.Id == id);
        if (fac == null)
        {
            TempData["EditError"] = "Tiện nghi không tồn tại.";
            return RedirectToAction(nameof(Amenities));
        }

        _db.Facilities.Remove(fac);
        await _db.SaveChangesAsync();

        TempData["EditSuccess"] = "Đã xoá tiện nghi.";
        return RedirectToAction(nameof(Amenities));
    }
    // GET: /Admin/Slides
    [HttpGet]
    public IActionResult Slides()
    {
        var slides = _db.SlideImages
            .OrderBy(s => s.SortOrder)
            .ThenBy(s => s.Id)
            .ToList();
        return View(slides); // model: List<SlideImage>
    }

    // POST: /Admin/AddSlides
    // Nhận nhiều URL và caption (parallel theo index) -> không upload file.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AddSlides(List<string>? urls, List<string>? captions)
    {
        if (urls == null || urls.Count == 0)
        {
            TempData["EditError"] = "Chưa nhập URL ảnh nào.";
            return RedirectToAction(nameof(Slides));
        }

        int baseOrder = (_db.SlideImages.Max(s => (int?)s.SortOrder)) ?? 0;

        for (int i = 0; i < urls.Count; i++)
        {
            var raw = urls[i];
            if (string.IsNullOrWhiteSpace(raw)) continue;

            var url = raw.Trim();
            // Kiểm tra sơ bộ URL (tuỳ chọn bỏ nếu không cần)
            if (!(url.StartsWith("http://") || url.StartsWith("https://") || url.StartsWith("/")))
            {
                // bỏ qua URL không hợp lệ hình thức
                continue;
            }

            string? cap = captions != null && i < captions.Count
                ? (string.IsNullOrWhiteSpace(captions[i]) ? null : captions[i].Trim())
                : null;

            baseOrder++;
            _db.SlideImages.Add(new SlideImage
            {
                ImageUrl = url,
                Caption = cap,
                SortOrder = baseOrder,
                IsActive = true
            });
        }

        _db.SaveChanges();

        TempData["EditSuccess"] = "Đã thêm slide.";
        return RedirectToAction(nameof(Slides));
    }

    // POST: /Admin/DeleteSlide
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DeleteSlide(int id)
    {
        var slide = _db.SlideImages.FirstOrDefault(s => s.Id == id);
        if (slide == null)
        {
            TempData["EditError"] = "Slide không tồn tại.";
            return RedirectToAction(nameof(Slides));
        }

        _db.SlideImages.Remove(slide);
        _db.SaveChanges();

        TempData["EditSuccess"] = "Đã xoá slide.";
        return RedirectToAction(nameof(Slides));
    }

    // POST: /Admin/ToggleSlide
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ToggleSlide(int id)
    {
        var slide = _db.SlideImages.FirstOrDefault(s => s.Id == id);
        if (slide == null)
        {
            TempData["EditError"] = "Slide không tồn tại.";
            return RedirectToAction(nameof(Slides));
        }
        slide.IsActive = !slide.IsActive;
        _db.SaveChanges();
        TempData["EditSuccess"] = slide.IsActive ? "Đã bật slide." : "Đã tắt slide.";
        return RedirectToAction(nameof(Slides));
    }

    // POST: /Admin/MoveSlide (direction = up | down)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult MoveSlide(int id, string direction)
    {
        var slide = _db.SlideImages.FirstOrDefault(s => s.Id == id);
        if (slide == null) return RedirectToAction(nameof(Slides));

        var list = _db.SlideImages.OrderBy(s => s.SortOrder).ToList();
        int idx = list.FindIndex(s => s.Id == id);
        if (idx == -1) return RedirectToAction(nameof(Slides));

        if (direction == "up" && idx > 0)
        {
            var prev = list[idx - 1];
            (slide.SortOrder, prev.SortOrder) = (prev.SortOrder, slide.SortOrder);
        }
        else if (direction == "down" && idx < list.Count - 1)
        {
            var next = list[idx + 1];
            (slide.SortOrder, next.SortOrder) = (next.SortOrder, slide.SortOrder);
        }

        _db.SaveChanges();
        return RedirectToAction(nameof(Slides));
    }


    // GET: /Admin/SiteSetting
    [HttpGet]
    public IActionResult SiteSetting()
    {
        var setting = _db.SiteSettings.FirstOrDefault();
        return View(setting);
    }
    // POST: cập nhật phần chung (Tiêu đề + Giới thiệu)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateGeneral(int id, string siteTitle, string introduction)
    {
        var setting = _db.SiteSettings.FirstOrDefault(s => s.Id == id);
        if (setting == null) return NotFound();

        setting.SiteTitle = siteTitle?.Trim();
        setting.Introduction = introduction?.Trim();
        setting.UpdatedAt = DateTime.UtcNow;

        _db.SaveChanges();
        TempData["EditSuccess"] = "Đã cập nhật thiết lập chung.";
        return RedirectToAction(nameof(SiteSetting));
    }

    // POST: cập nhật phần liên hệ + social + map
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateContact(
        int id,
        string? address,
        string? googleMapUrl,
        string? mapEmbedHtml,
        string? phone1,
        string? phone2,
        string? email,
        string? facebookUrl,
        string? instagramUrl,
        string? twitterUrl)
    {
        var setting = _db.SiteSettings.FirstOrDefault(s => s.Id == id);
        if (setting == null) return NotFound();

        setting.Address = address?.Trim();
        setting.GoogleMapUrl = googleMapUrl?.Trim();
        setting.MapEmbedHtml = string.IsNullOrWhiteSpace(mapEmbedHtml) ? null : mapEmbedHtml;
        setting.Phone1 = phone1?.Trim();
        setting.Phone2 = phone2?.Trim();
        setting.Email = email?.Trim();
        setting.FacebookUrl = facebookUrl?.Trim();
        setting.InstagramUrl = instagramUrl?.Trim();
        setting.TwitterUrl = twitterUrl?.Trim();
        setting.UpdatedAt = DateTime.UtcNow;

        _db.SaveChanges();
        TempData["EditSuccess"] = "Đã cập nhật thiết lập liên hệ.";
        return RedirectToAction(nameof(SiteSetting));
    }

}


