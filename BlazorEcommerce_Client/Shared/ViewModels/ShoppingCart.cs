using EcommerceModel;

namespace BlazorEcommerce_Client.Shared.ViewModels
{
    public class ShoppingCart
    {
        public int ProductId { get; set; }
        public ProductDTO Product { get; set; } = null!;
        public int ProductPriceId { get; set; }
        public ProductPriceDTO ProductPrice { get; set; } = null!;
        public int Count { get; set; }
    }
}
