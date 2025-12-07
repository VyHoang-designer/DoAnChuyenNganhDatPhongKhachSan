namespace Presentation.Models
{
    public class AdminDashboardViewModel
    {
        // ===== ROOM STATS =====
        public int TotalRoomTypes { get; set; }
        public int TotalRooms { get; set; }
        public int EmptyRooms { get; set; }
        public int CurrentBookedRooms { get; set; }

        // ===== CUSTOMER STATS =====
        public int RegisteredCustomers { get; set; }
        public int NewCustomers { get; set; }

        // ===== BOOKING STATS =====
        public int CancelledRooms { get; set; }
        public int PendingBookings { get; set; }
        public int ConfirmedBookings { get; set; }

        // ===== REVIEW & FEEDBACK STATS =====
        public int RatingCount { get; set; }
        public int UnreadReviews { get; set; }
        public int FeedbackCount { get; set; }
        public int UnreadFeedbacks { get; set; }

        // ===== REVENUE STATS =====
        public decimal TotalRevenue { get; set; }
        public decimal TodayRevenue { get; set; }
    }
}
