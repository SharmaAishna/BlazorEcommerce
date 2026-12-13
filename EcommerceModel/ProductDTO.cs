using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EcommerceModel
{
    public class ProductDTO
    {
        public int Id { get; set; }
        [Required]
        public string Name { get; set; } = null!;
        [Required]
        public string Description { get; set; } = null!;
        public bool ShopFavorites { get; set; }
        public bool CustomerFavorite { get; set; }
        public string Color { get; set; } = null!;
        public string ImageUrl { get; set; } = null!;
        [Range(1, int.MaxValue, ErrorMessage = "Please select a category")]
        public int CategoryId { get; set; }
        public CategoryDTO Category { get; set; } = null!;
        public ICollection<ProductPriceDTO> ProductPrices { get; set; } = null!;

    }
}
