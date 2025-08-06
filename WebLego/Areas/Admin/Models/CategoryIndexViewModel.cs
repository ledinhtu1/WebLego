using System.Collections.Generic;
using WebLego.DataSet.GdrService;

namespace WebLego.Areas.Admin.Models
{
    public class CategoryIndexViewModel
    {
        public string? FilterCode { get; set; }
        public string? FilterName { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalItems { get; set; }
        public List<Category> Categories { get; set; } = new();

        // Tính tổng trang
        public int TotalPages => (TotalItems + PageSize - 1) / PageSize;
    }
}
