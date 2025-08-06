using System;
using System.ComponentModel.DataAnnotations;

namespace WebLego.Areas.Admin.Models
{
    public class CategoryViewModel
    {
        // Dùng cho Edit; Create sẽ ignore (mặc định = 0)
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Tên danh mục không được để trống.")]
        [StringLength(100, ErrorMessage = "Tên danh mục tối đa 100 ký tự.")]
        [Display(Name = "Tên danh mục")]
        public string CategoryName { get; set; } = string.Empty;
    }
}
