using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        // Khai báo các DbSet cho từng entity
        public DbSet<User> Users { get; set; }
        public DbSet<RoomType> RoomTypes { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<RoomImage> RoomImages { get; set; }
        public DbSet<Facility> Facilities { get; set; }
        public DbSet<Feature> Features { get; set; }
        public DbSet<RoomTypeFacility> RoomFacilities { get; set; }
        public DbSet<RoomTypeFeature> RoomFeatures { get; set; }
        public DbSet<BookingOrder> BookingOrders { get; set; }
        public DbSet<BookingDetail> BookingDetails { get; set; }
        public DbSet<RatingReview> RatingReviews { get; set; }
        public DbSet<Carousel> Carousels { get; set; }
        public DbSet<ContactDetail> ContactDetails { get; set; }
        public DbSet<Admin> Admins { get; set; }
        // Thêm DbSet khác nếu bạn có, ví dụ: TeamDetails, AdminCred, Settings...
        public DbSet<SlideImage> SlideImages { get; set; }
        public DbSet<SiteSetting> SiteSettings { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // ===== CẤU HÌNH QUAN HỆ =====
            modelBuilder.Entity<RoomTypeFacility>()
                .HasKey(rf => new { rf.RoomTypeId, rf.FacilityId });

            modelBuilder.Entity<RoomTypeFeature>()
                .HasKey(rf => new { rf.RoomTypeId, rf.FeatureId });

            modelBuilder.Entity<BookingDetail>()
                .HasOne(bd => bd.BookingOrder)
                .WithMany(bo => bo.BookingDetails)
                .HasForeignKey(bd => bd.BookingOrderId);

            modelBuilder.Entity<BookingDetail>()
                .HasOne(bd => bd.Room)
                .WithMany()
                .HasForeignKey(bd => bd.RoomId);

            modelBuilder.Entity<BookingDetail>()
                .Property(bd => bd.Price)
                .HasColumnType("decimal(18,2)");
           

            modelBuilder.Entity<RoomType>()
                .Property(rt => rt.PricePerNight)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<SlideImage>()
               .HasIndex(s => s.SortOrder);

            // OrderCode phải unique (mã đơn hàng không trùng)
            modelBuilder.Entity<BookingOrder>()
                .HasIndex(bo => bo.OrderCode)
                .IsUnique();

            // Query nhanh theo User + Status
            modelBuilder.Entity<BookingOrder>()
                .HasIndex(bo => new { bo.UserId, bo.Status });

            // Query nhanh theo ngày tạo
            modelBuilder.Entity<BookingOrder>()
                .HasIndex(bo => bo.CreatedAt);

            // Status lưu dưới dạng int (enum)
            modelBuilder.Entity<BookingDetail>()
                .Property(bd => bd.Status)
                .HasConversion<int>()
                .HasDefaultValue(BookingDetailStatus.PendingConfirmation);

            // Query nhanh: Tìm detail theo order + status
            modelBuilder.Entity<BookingDetail>()
                .HasIndex(bd => new { bd.BookingOrderId, bd.Status });

            // Query nhanh: Kiểm tra phòng trùng ngày
            modelBuilder.Entity<BookingDetail>()
                .HasIndex(bd => new { bd.RoomId, bd.CheckIn, bd.CheckOut });

            // ===== SEED DATA =====

            // Seed User
            modelBuilder.Entity<User>().HasData(
                new User { Id = 1, FullName = "Nguyễn Văn A", Email = "a@gmail.com", Phone = "0901234567", Password = "123456", Address = "TP Vinh", Role = "Customer" },
                new User { Id = 2, FullName = "Admin", Email = "admin@gmail.com", Phone = "0987654321", Password = "admin123", Address = "Hà Nội", Role = "Admin" }
            );

            // Seed RoomType
            modelBuilder.Entity<RoomType>().HasData(
               new RoomType { Id = 1, Name = "Phòng Đơn", PricePerNight = 500000, MaxGuests = 2, Description = "Phòng đơn, phù hợp cho 1-2 người", ImageUrl = "https://link/image1.jpg" },
               new RoomType { Id = 2, Name = "Phòng Vip 1", PricePerNight = 1000000, MaxGuests = 4, Description = "Phòng Vip cho nhóm, gia đình", ImageUrl = "https://link/image2.jpg" },
               new RoomType { Id = 3, Name = "Phòng Vip 2", PricePerNight = 1200000, MaxGuests = 5, Description = "Phòng Vip, tiện nghi sang trọng", ImageUrl = "https://link/image3.jpg" }
             );

            modelBuilder.Entity<RoomImage>().HasData(
               new RoomImage { Id = 1, RoomId = 1, ImageUrl = "https://cdn2.vietnambooking.com/wp-content/uploads/hotel_pro/hotel_327220/02bf1e1f9ddfb231a9634533b027f69a.jpg" },
               new RoomImage { Id = 2, RoomId = 2, ImageUrl = "https://image.made-in-china.com/2f0j00LydVeMaISwbh/Europe-Style-Italian-Luxury-5-Star-Hotel-Bedroom-Furniture-Set-Wooden-Suite-Furniture-with-Side-Table-Wardrobe.jpg" },
               new RoomImage { Id = 3, RoomId = 3, ImageUrl = "https://hotelsareamazing.com/wp-content/uploads/2021/06/InterContinental-Zhuhai-Zhuhai-China-36.jpg" }
           );

            // Seed Room
            modelBuilder.Entity<Room>().HasData(
                new Room { Id = 1, RoomTypeId = 1, Name = "101", Status = "Trống" },
                new Room { Id = 2, RoomTypeId = 1, Name = "102", Status = "Trống" },
                new Room { Id = 3, RoomTypeId = 2, Name = "201", Status = "Trống" }
            );

            // Seed Facility
            modelBuilder.Entity<Facility>().HasData(
                new Facility { Id = 1, Name = "Wifi", Description = "Kết nối internet tốc độ cao", IconUrl = "https://tse1.mm.bing.net/th/id/OIP.o0olEd3NKcmoQL9-oyt8bAHaHa?cb=12&rs=1&pid=ImgDetMain&o=7&rm=3" },
                new Facility { Id = 2, Name = "Điều Hoà", Description = "Điều chỉnh nhiệt độ phòng", IconUrl = "https://png.pngtree.com/png-clipart/20190924/original/pngtree-air-conditioner-icon-for-your-project-png-image_4817838.jpg" },
                new Facility { Id = 3, Name = "Tivi", Description = "Tivi thông minh, giải trí đa phương tiện", IconUrl = "https://static.vecteezy.com/system/resources/previews/010/451/460/non_2x/tv-monitor-icon-isolated-on-white-background-free-vector.jpg" },
                new Facility { Id = 4, Name = "Máy Sưởi", Description = "Máy sưởi giữ ấm", IconUrl = "https://static.vecteezy.com/system/resources/previews/006/065/369/large_2x/gas-water-heater-color-icon-heating-water-home-boiler-isolated-illustration-vector.jpg" }
            );

            // Seed Feature
            modelBuilder.Entity<Feature>().HasData(
                new Feature { Id = 1, Name = "Spa", Description = "Thư giãn cao cấp" },
                new Feature { Id = 2, Name = "Tivi", Description = "Tivi thông minh" },
                new Feature { Id = 3, Name = "Hồ Bơi", Description = "Hồ bơi ngoài trời" },
                new Feature { Id = 4, Name = "Phòng bếp", Description = "Nấu nướng thả ga" }
            );

            // Seed RoomTypeFacility
            modelBuilder.Entity<RoomTypeFacility>().HasData(
                new RoomTypeFacility { RoomTypeId = 1, FacilityId = 1 },
                new RoomTypeFacility { RoomTypeId = 2, FacilityId = 1 },
                new RoomTypeFacility { RoomTypeId = 2, FacilityId = 2 },
                new RoomTypeFacility { RoomTypeId = 3, FacilityId = 1 },
                new RoomTypeFacility { RoomTypeId = 3, FacilityId = 2 },
                new RoomTypeFacility { RoomTypeId = 3, FacilityId = 3 },
                new RoomTypeFacility { RoomTypeId = 2, FacilityId = 3 },
                new RoomTypeFacility { RoomTypeId = 3, FacilityId = 4 }


            );
            modelBuilder.Entity<SiteSetting>().HasData(new SiteSetting
            {
                Id = 1,
                SiteTitle = "Lux Hotel",
                Introduction = "Khách sạn Lux hotel là một trong những khách sạn được lựa chọn hàng đầu tại Việt Nam, với vị trí đắc địa, tiện nghi hiện đại và dịch vụ ưa thích phù hợp cho những người đi công tác cũng như du lịch nghỉ dưỡng.",
                Address = "173 Đ. Cổ Loa, Phường 2, Đà Lạt, Lâm Đồng, Việt Nam",
                GoogleMapUrl = "https://www.google.com/maps?q=173+Đ.+Cổ+Loa,+Phường+2,+Đà+Lạt,+Lâm+Đồng,+Việt+Nam&output=embed",
                MapEmbedHtml = "<iframe src=\"https://www.google.com/maps?q=173+Đ.+Cổ+Loa,+Phường+2,+Đà+Lạt,+Lâm+Đồng,+Việt+Nam&output=embed\" width=\"100%\" height=\"250\" style=\"border:0;\" allowfullscreen=\"\" loading=\"lazy\"></iframe>",
                Phone1 = "+84514115",
                Phone2 = "+84514115",
                Email = "support@luxhotel.com",
                FacebookUrl = "http://www.facebook.com/hoang.vy.360576/",
                InstagramUrl = "https://instagram.com/",
                TwitterUrl = null,
                UpdatedAt = new DateTime(2025, 01, 01, 00, 00, 00, DateTimeKind.Utc)
            });
            // Seed RoomTypeFeature
            modelBuilder.Entity<RoomTypeFeature>().HasData(
                new RoomTypeFeature { RoomTypeId = 2, FeatureId = 1 },
                new RoomTypeFeature { RoomTypeId = 2, FeatureId = 2 },
                new RoomTypeFeature { RoomTypeId = 3, FeatureId = 1 },
                new RoomTypeFeature { RoomTypeId = 3, FeatureId = 2 },
                new RoomTypeFeature { RoomTypeId = 3, FeatureId = 3 },
                new RoomTypeFeature { RoomTypeId = 3, FeatureId = 4 },
                new RoomTypeFeature { RoomTypeId = 2, FeatureId = 4 },
                new RoomTypeFeature { RoomTypeId = 1, FeatureId = 2 }

            );
            modelBuilder.Entity<RatingReview>().HasData(
            new RatingReview
            {
                Id = 1,
                UserId = 1,
                RoomTypeId = 1,
                Stars = 5,
                Comment = "Phòng rất sạch sẽ, giá hợp lý.",
                CreatedAt = new DateTime(2024, 10, 16)
            },
            new RatingReview
            {
                Id = 2,
                UserId = 2,
                RoomTypeId = 2,
                Stars = 4,
                Comment = "Phòng đẹp, tiện nghi, hơi ồn chút.",
                CreatedAt = new DateTime(2024, 10, 16)
            }
        );


        }

    }
}
