public class CheckoutApiModel
{
    public int SelectedAddressId { get; set; }
    public string PaymentMethod { get; set; }
    public List<int> SelectedProductIds { get; set; }
}
