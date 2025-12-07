namespace Presentation.Models
{
    public class RegisterViewModel
    {
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
        public string ProvinceCode { get; set; }
        public DateTime? Birthday { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
        public string ? AvatarUrl { get; set; }

    }
}
