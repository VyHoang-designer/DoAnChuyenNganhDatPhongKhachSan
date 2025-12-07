using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Presentation.Models;
using System.Diagnostics;

namespace Presentation.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _dbContext;

        public HomeController(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public IActionResult Index()
        {
            var slides = _dbContext.SlideImages
                .Where(s => s.IsActive)
                .OrderBy(s => s.SortOrder)
                .ToList();
            ViewBag.HomeSlides = slides;

            var site = _dbContext.SiteSettings.FirstOrDefault();
            ViewBag.SiteSetting = site;

            var roomTypes = _dbContext.RoomTypes
                .Include(rt => rt.RoomFeatures).ThenInclude(rf => rf.Feature)
                .Include(rt => rt.RoomFacilities).ThenInclude(rf => rf.Facility)
                .ToList();

            var facilities = _dbContext.Facilities.ToList();
            var reviews = _dbContext.RatingReviews
                .Include(r => r.User)
                .Include(r => r.RoomType)
                .ToList();

            var viewModel = new TrangChuViewModel
            {
                Reviews = reviews,
                Facilities = facilities,
                RoomTypes = roomTypes
            };
            return View(viewModel);
        }

        // ===== HELPER METHOD: Kiểm tra phòng trùng ngày =====
        /// <summary>
        /// Kiểm tra xem phòng có bị khóa trong khoảng ngày không
        /// </summary>
        private bool IsRoomAvailable(int roomId, DateTime checkIn, DateTime checkOut, int bufferDays = 1)
        {
            var ciDate = checkIn.Date;
            var coDate = checkOut.Date;

            // Các status khóa phòng (không thể đặt)
            var blockedStatuses = new[]
            {
                BookingDetailStatus.PendingConfirmation,  // Chờ xác nhận
                BookingDetailStatus.Confirmed             // Đã xác nhận
            };

            // Kiểm tra có booking nào bị trùng
            var hasConflict = _dbContext.BookingDetails
                .Where(d =>
                    d.RoomId == roomId &&
                    blockedStatuses.Contains(d.Status) &&
                    // Overlap: [d.CheckIn, d.CheckOut + buffer) giao với [ciDate, coDate)
                    ciDate < d.CheckOut.Date.AddDays(bufferDays) &&
                    d.CheckIn.Date < coDate
                )
                .Any();

            return !hasConflict;
        }

        // ===== HELPER METHOD: Lấy danh sách phòng khóa =====
        /// <summary>
        /// Lấy HashSet các RoomId bị khóa trong khoảng ngày
        /// </summary>
        private async Task<HashSet<int>> GetUnavailableRoomIds(DateTime checkIn, DateTime checkOut, int bufferDays = 1)
        {
            var ciDate = checkIn.Date;
            var coDate = checkOut.Date;

            var blockedStatuses = new[]
            {
                BookingDetailStatus.PendingConfirmation,
                BookingDetailStatus.Confirmed
            };

            var unavailableIds = await _dbContext.BookingDetails
                .Where(d =>
                    blockedStatuses.Contains(d.Status) &&
                    ciDate < d.CheckOut.Date.AddDays(bufferDays) &&
                    d.CheckIn.Date < coDate
                )
                .Select(d => d.RoomId)
                .Distinct()
                .ToListAsync();

            return new HashSet<int>(unavailableIds);
        }

        [HttpGet("/Rooms")]
        public async Task<IActionResult> Rooms(
            List<int>? Facilities,
            DateTime? CheckIn,
            DateTime? CheckOut,
            int? Guests,
            string? RoomName,
            string? RoomStatus)
        {
            const int bufferDays = 1;

            // Khởi tạo query base
            var query = _dbContext.Rooms   
                .Include(r => r.RoomType)
                    .ThenInclude(rt => rt.RoomFacilities).ThenInclude(rf => rf.Facility)
                .Include(r => r.RoomType)
                    .ThenInclude(rt => rt.RoomFeatures).ThenInclude(rf => rf.Feature)
                .Include(r => r.RoomImages)
                .AsQueryable();

            var site = _dbContext.SiteSettings.FirstOrDefault();
            ViewBag.SiteSetting = site;

            // 1. Lọc: Chỉ hiển thị phòng active
            query = query.Where(r => r.IsActive);

            // 2. Lọc: Theo tiện nghi (facilities)
            if (Facilities != null && Facilities.Count > 0)
            {
                foreach (var facilityId in Facilities)
                {
                    query = query.Where(r =>
                        r.RoomType.RoomFacilities.Any(rf => rf.FacilityId == facilityId));
                }
            }

            // 3. Lọc: Theo số khách
            var guests = Math.Max(1, Guests ?? 2);
            query = query.Where(r => r.RoomType.MaxGuests >= guests);

            // 4. Lọc: Theo tên phòng
            if (!string.IsNullOrEmpty(RoomName))
            {
                query = query.Where(r => r.Name.Contains(RoomName));
            }

            // 5. Lọc: Theo trạng thái phòng
            if (!string.IsNullOrEmpty(RoomStatus) && RoomStatus != "Tất cả")
            {
                query = query.Where(r => r.Status == RoomStatus);
            }

            // 6. Lọc: Theo ngày check-in/check-out
            if (CheckIn.HasValue && CheckOut.HasValue && CheckIn.Value < CheckOut.Value)
            {
                var ciDate = CheckIn.Value.Date;
                var coDate = CheckOut.Value.Date;

                // Lọc ra các phòng KHÔNG bị khóa
                var blockedStatuses = new[]
                {
                    BookingDetailStatus.PendingConfirmation,
                    BookingDetailStatus.Confirmed
                };

                query = query.Where(r =>
                    !_dbContext.BookingDetails   
                        .Where(d =>
                            d.RoomId == r.Id &&
                            blockedStatuses.Contains(d.Status) && 
                            // Kiểm tra overlap                                      
                            ciDate < d.CheckOut.Date.AddDays(bufferDays) &&
                            d.CheckIn.Date < coDate
                        )
                        .Any()
                );
            }

            // Sắp xếp
            var rooms = await query
                .OrderBy(r => r.RoomType.Name)
                .ThenBy(r => r.Name)
                .AsNoTracking()
                .ToListAsync();

            // Tìm các phòng bị khóa (để highlight trong UI)
            var unavailableRoomIds = new HashSet<int>();
            if (CheckIn.HasValue && CheckOut.HasValue && CheckIn.Value < CheckOut.Value)
            {
                unavailableRoomIds = await GetUnavailableRoomIds(CheckIn.Value, CheckOut.Value, bufferDays);
            }

            // Tạo ViewModel
            var viewModel = new RoomViewModel
            {
                Facilities = _dbContext.Facilities.ToList(),
                Rooms = rooms,
                SelectedFacilityIds = Facilities ?? new List<int>(),
                CheckIn = CheckIn,
                CheckOut = CheckOut,
                Guests = guests,
                RoomName = RoomName,
                RoomStatus = RoomStatus,
                UnavailableRoomIds = unavailableRoomIds
            };
            var cartJson = HttpContext.Session.GetString("BookingCart");
            viewModel.HasCartItems = !string.IsNullOrEmpty(cartJson);

            return View(viewModel);
        }

        [HttpGet("/Facilities")]
        public IActionResult Facilities()
        {
            var facilities = _dbContext.Facilities.ToList();
            var site = _dbContext.SiteSettings.FirstOrDefault();
            ViewBag.SiteSetting = site;
            return View(facilities);
        }

        [HttpGet("/Contacts")]
        public IActionResult Contacts()
        {
            var site = _dbContext.SiteSettings.FirstOrDefault();
            ViewBag.SiteSetting = site;
            return View();
        }

        public IActionResult Privacy()
        {
            var site = _dbContext.SiteSettings.FirstOrDefault();
            ViewBag.SiteSetting = site;
            return View();
        }

        [HttpGet("/About")]
        public IActionResult About()
        {
            var site = _dbContext.SiteSettings.FirstOrDefault();
            ViewBag.SiteSetting = site;
            return View();
        }

        [HttpGet("/Details/{id}")]
        public IActionResult Details(int id)
        {
            var room = _dbContext.Rooms
                .Include(r => r.RoomImages)
                .Include(r => r.RoomType)
                    .ThenInclude(rt => rt.RoomFacilities).ThenInclude(rf => rf.Facility)
                .Include(r => r.RoomType)
                    .ThenInclude(rt => rt.RoomFeatures).ThenInclude(rf => rf.Feature)
                .Include(r => r.RoomType)
                    .ThenInclude(rt => rt.RatingReviews).ThenInclude(rr => rr.User)
                .FirstOrDefault(r => r.Id == id);

            var site = _dbContext.SiteSettings.FirstOrDefault();
            ViewBag.SiteSetting = site;

            if (room == null)
                return NotFound();

            return View(room);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Contact(string fullname, string email, string subject, string message)
        {
            var contact = new ContactDetail
            {
                FullName = fullname,
                Email = email,
                Subject = subject,
                Message = message,
                CreatedAt = DateTime.Now,
                IsRead = false
            };

            _dbContext.ContactDetails.Add(contact);
            _dbContext.SaveChanges();

            TempData["ContactSuccess"] = "Cảm ơn bạn đã gửi phản hồi!";
            return RedirectToAction(nameof(Contacts));
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
