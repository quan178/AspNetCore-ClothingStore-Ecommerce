using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace ClothingStoreWeb.ViewModels
{
    public class RegisterViewModel
    {
        public int UserId { get; set; }

        [Required(ErrorMessage ="Nhập vào")]
        [MaxLength(100, ErrorMessage = "Tối đa 100 kí tự")]
        public string FullName { get; set; } = null!;

        [Required(ErrorMessage = "Nhập vào")]
        [EmailAddress(ErrorMessage ="Chưa đúng định dạng email")]
        public string Email { get; set; } = null!;

        [Display(Name = "Số điện thoại")]
        [MaxLength(20, ErrorMessage = "Tối đa 20 kí tự")]
        public string? Phone { get; set; }

        [Display(Name = "Mật khẩu")]
        [Required(ErrorMessage ="Nhập vào")]
        public string Password { get; set; } = null!;

        [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu")]
        [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        public string ConfirmPassword { get; set; }

        [MaxLength(255, ErrorMessage = "Tối đa 255 kí tự")]
        public string? Address { get; set; }
    }
}
