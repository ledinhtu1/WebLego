using WebLego.DataSet.GdrService;

namespace WebLego.Areas.Admin.Models
{
    public class OrderIndexViewModel
    {
        public string? FilterOrderCode { get; set; }
        public string? FilterCustomer { get; set; }
        public string? FilterProductName { get; set; }
        public string? FilterStatus { get; set; }
        public string? FilterPaymentMethod { get; set; }
        public DateTime? FilterOrderDate { get; set; }

        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalItems { get; set; }

        public List<Order> Orders { get; set; } = new();
    }

}
