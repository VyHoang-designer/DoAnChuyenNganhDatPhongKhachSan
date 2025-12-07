// Models/ProfileViewModel.cs
using Domain.Entities;

namespace Presentation.Models
{
    public class ProfileViewModel
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public DateTime? Birthday { get; set; }
        public string? ProvinceCode { get; set; }
        public string? Address { get; set; }
        public string? ImageUrl { get; set; }
        public string Role { get; set; } = "Customer";
        public string Status { get; set; } = "Hoạt động";

        // For edit
        public string? CurrentPassword { get; set; }
        public string? NewPassword { get; set; }
        public string? ConfirmPassword { get; set; }

        public static ProfileViewModel FromUser(User user)
        {
            return new ProfileViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                Birthday = user.Birthday,
                ProvinceCode = user.ProvinceCode,
                Address = user.Address,
                ImageUrl = user.ImageUrl,
                Role = user.Role,
                Status = user.Status
            };
        }
    }
}
