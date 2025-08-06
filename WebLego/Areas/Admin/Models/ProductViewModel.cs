using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace WebLego.Areas.Admin.Models
{
    public class ProductViewModel
    {
        public int ProductId { get; set; }

        [Required]
        public string ProductName { get; set; }

        [Required]
        public decimal Price { get; set; }

        [Display(Name = "Mô tả")]
        public string? ProductDes { get; set; }

        [Display(Name = "Độ tuổi")]
        public string? AgeRange { get; set; }

        [Display(Name = "Số mảnh")]
        public int? PieceCount { get; set; }

        [Display(Name = "Giá khuyến mãi")]
        public decimal? DiscountPrice { get; set; }

        [Display(Name = "Bắt đầu KM")]
        public DateTime? PromotionStartDate { get; set; }

        [Display(Name = "Kết thúc KM")]
        public DateTime? PromotionEndDate { get; set; }

        [Required]
        [Display(Name = "Danh mục")]
        public int CategoryId { get; set; }

        [Required]
        [Display(Name = "Trạng thái")]
        public string Status { get; set; }

        [Display(Name = "Tồn kho")]
        public int? StockQuantity { get; set; }

        [Display(Name = "Ảnh sản phẩm (3 files)")]
        [Required]
        public List<IFormFile> Images { get; set; }

        [Display(Name = "Nổi bật")]
        public bool IsFeatured { get; set; }

        // Chỉ đọc
        public DateTime? CreatedAt { get; set; }
        public int CreatedBy { get; set; }
        public int? Sold { get; set; }
        public decimal? Rating { get; set; }
    }
}
