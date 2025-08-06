// Areas/Admin/Models/ProductDeleteViewModel.cs
using System.Collections.Generic;

namespace WebLego.Areas.Admin.Models
{
    public class ProductDeleteViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string CategoryName { get; set; }
        public decimal Price { get; set; }
        public List<string> ImageUrls { get; set; }
    }
}
