using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Enums
{
    public enum BookingDetailStatus
    {
        PendingConfirmation = 0,  // Chờ xác nhận
        Confirmed = 1,            // Đã xác nhận
        /// <summary>
        /// Đã thanh toán
        /// </summary>
        Paid = 2,

        /// <summary>
        /// Đã hủy
        /// </summary>
        Cancelled = 3,

        /// <summary>
        /// Đã check-in
        /// </summary>
        CheckedIn = 4,

        /// <summary>
        /// Đã check-out
        /// </summary>
        CheckedOut = 5
    }

}
