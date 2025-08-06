using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebLego.DataSet.GdrService;

namespace WebLego.Areas.Admin.Models
{
    public class ProductIndexViewModel
    {
        public IEnumerable<Product> Products { get; set; }
        public SelectList Categories { get; set; }
        public IEnumerable<SelectListItem> Statuses { get; set; }

        // filters
        public string SearchName { get; set; }
        public int? SelectedCategoryId { get; set; }
        public string SelectedStatus { get; set; }

        // paging
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalItems { get; set; }
    }
}