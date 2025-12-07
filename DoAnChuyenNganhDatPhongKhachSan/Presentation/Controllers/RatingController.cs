using System;
using System.Linq;
using System.Security.Claims;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[Authorize(Policy = "CustomerOnly")]
public class RatingController : Controller
{
    private readonly ApplicationDbContext _db;

    public RatingController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CreateRating(int roomTypeId, int bookingOrderId, int stars, string? comment)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdClaim))
        {
            return RedirectToAction("Login", "Account");
        }

        var userId = int.Parse(userIdClaim);
        // (Tuỳ bạn) chặn đánh giá trùng 1 loại phòng cho 1 user
        var existed = _db.RatingReviews
            .Any(r => r.UserId == userId && r.RoomTypeId == roomTypeId);

        if (!existed)
        {
            var review = new RatingReview
            {
                UserId = userId,
                RoomTypeId = roomTypeId,
                Stars = stars,
                Comment = comment,
                CreatedAt = DateTime.Now
            };

            _db.RatingReviews.Add(review);
            _db.SaveChanges();

            TempData["RatingSuccess"] = "Cảm ơn bạn đã đánh giá phòng!";
        }
        else
        {
            TempData["RatingFailed"] = "Bạn đã đánh giá loại phòng này trước đó.";
        }


        return RedirectToAction("MyBookings", "Booking");
    }
}
