using Domain.Entities;
namespace Presentation.Models
{
    public class InvoiceViewModel
    {
        public BookingOrder Order { get; set; }
        public User Customer { get; set; }
        public List<BookingDetail> Details { get; set; } = new List<BookingDetail>();

        // Calculated
        public decimal SubTotal { get; set; }
        public decimal Tax { get; set; }
        public decimal Total { get; set; }
        public int TotalNights { get; set; }


    }
}