using EcommerceModel;

namespace BlazorEcommerce_Business.Repository.IRepository
{
    public interface IProductRepository
    {
        public Task<ProductDTO> Create(ProductDTO productDTO);
        public Task<ProductDTO> Update(ProductDTO productDTO);
        public Task<int> Delete(int id);
        public Task<ProductDTO> GetById(int id, CancellationToken ct = default);
        public Task<IEnumerable<ProductDTO>> GetAll(CancellationToken ct = default);
    }
}
