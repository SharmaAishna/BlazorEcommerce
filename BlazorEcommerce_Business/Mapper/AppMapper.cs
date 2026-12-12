using BlazorEcommerce_DataAccessLayer;
using BlazorEcommerce_DataAccessLayer.ViewModel;
using EcommerceModel;
using Riok.Mapperly.Abstractions;

namespace BlazorEcommerce_Business.Mapper
{
    /// <summary>
    /// Copies between database entities and the DTOs the apps exchange.
    /// Mapperly writes the copying code at build time, so there is no reflection at run time,
    /// and a property that is not mapped stops the build (see the project file).
    /// Links to other entities are often not loaded by a query, so they are copied through
    /// the null-safe helpers at the bottom instead of being trusted to be present.
    /// </summary>
    [Mapper]
    public static partial class AppMapper
    {
        // Category
        [MapperIgnoreSource(nameof(Category.CreateDate))]
        public static partial CategoryDTO ToDto(this Category category);

        [MapperIgnoreTarget(nameof(Category.CreateDate))]
        public static partial Category ToEntity(this CategoryDTO category);

        public static partial List<CategoryDTO> ToDtos(this IEnumerable<Category> categories);

        // Product
        [MapProperty(nameof(Product.Category), nameof(ProductDTO.Category), Use = nameof(CategoryOrNull))]
        [MapProperty(nameof(Product.ProductPrices), nameof(ProductDTO.ProductPrices), Use = nameof(PricesOrEmpty))]
        public static partial ProductDTO ToDto(this Product product);

        [MapProperty(nameof(ProductDTO.Category), nameof(Product.Category), Use = nameof(CategoryEntityOrNull))]
        [MapProperty(nameof(ProductDTO.ProductPrices), nameof(Product.ProductPrices), Use = nameof(PriceEntitiesOrEmpty))]
        public static partial Product ToEntity(this ProductDTO product);

        public static partial List<ProductDTO> ToDtos(this IEnumerable<Product> products);

        // Product price: a size without a price shows as 0, as before
        [MapperIgnoreSource(nameof(ProductPrice.Product))]
        [MapProperty(nameof(ProductPrice.Price), nameof(ProductPriceDTO.Price), Use = nameof(PriceOrZero))]
        public static partial ProductPriceDTO ToDto(this ProductPrice price);

        [MapperIgnoreTarget(nameof(ProductPrice.Product))]
        public static partial ProductPrice ToEntity(this ProductPriceDTO price);

        public static partial List<ProductPriceDTO> ToDtos(this IEnumerable<ProductPrice> prices);

        // Orders
        public static partial OrderHeaderDTO ToDto(this OrderHeader header);

        public static partial OrderHeader ToEntity(this OrderHeaderDTO header);

        [MapProperty(nameof(OrderDetail.Product), nameof(OrderDetailDTO.Product), Use = nameof(ProductOrNull))]
        public static partial OrderDetailDTO ToDto(this OrderDetail detail);

        // The product of an order line is only a reference; it must never be inserted again with the order
        [MapperIgnoreTarget(nameof(OrderDetail.Product))]
        [MapperIgnoreSource(nameof(OrderDetailDTO.Product))]
        public static partial OrderDetail ToEntity(this OrderDetailDTO detail);

        public static partial List<OrderDetailDTO> ToDtos(this IEnumerable<OrderDetail> details);

        public static OrderDTO ToDto(this Order order) => new()
        {
            OrderHeader = order.OrderHeader?.ToDto()!,
            OrderDetails = order.OrderDetails?.ToDtos() ?? new List<OrderDetailDTO>(),
        };

        public static Order ToEntity(this OrderDTO order) => new()
        {
            OrderHeader = order.OrderHeader?.ToEntity()!,
            OrderDetails = order.OrderDetails?.Select(d => d.ToEntity()).ToList() ?? new List<OrderDetail>(),
        };

        public static List<OrderDTO> ToDtos(this IEnumerable<Order> orders) => orders.Select(o => o.ToDto()).ToList();

        // Null-safe helpers for links that a query may not have loaded
        [UserMapping(Default = false)]
        private static double PriceOrZero(double? price) => price ?? 0;

        [UserMapping(Default = false)]
        private static CategoryDTO CategoryOrNull(Category? category) => category?.ToDto()!;

        [UserMapping(Default = false)]
        private static Category CategoryEntityOrNull(CategoryDTO? category) => category?.ToEntity()!;

        [UserMapping(Default = false)]
        private static ProductDTO ProductOrNull(Product? product) => product?.ToDto()!;

        [UserMapping(Default = false)]
        private static ICollection<ProductPriceDTO> PricesOrEmpty(ICollection<ProductPrice>? prices) =>
            prices?.Select(p => p.ToDto()).ToList() ?? new List<ProductPriceDTO>();

        [UserMapping(Default = false)]
        private static ICollection<ProductPrice> PriceEntitiesOrEmpty(ICollection<ProductPriceDTO>? prices) =>
            prices?.Select(p => p.ToEntity()).ToList() ?? new List<ProductPrice>();
    }
}
