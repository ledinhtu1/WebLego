namespace WebLego.Areas.Admin.Models
{
    public class OrderEditViewModel
    {
        public int OrderId { get; set; }
        public string? OrderStatus { get; set; }
        public string? PaymentMethod { get; set; }
        public decimal? ShippingFee { get; set; }
        public decimal? Discount { get; set; }
        public decimal? TotalAmount { get; set; }
        public string? PaymentStatus { get; set; }
        public int AddressId { get; set; }
        // Các trường khác nếu cần
    }

}
