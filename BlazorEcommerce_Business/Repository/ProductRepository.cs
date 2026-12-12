using BlazorEcommerce_Business.Mapper;
using BlazorEcommerce_Business.Repository.IRepository;
using BlazorEcommerce_DataAccessLayer;
using BlazorEcommerce_DataAccessLayer.Data;
using EcommerceModel;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlazorEcommerce_Business.Repository
{
    public class ProductRepository : IProductRepository
    {
        private readonly ApplicationDbContext _db;
        public ProductRepository(ApplicationDbContext db)
        {
            _db = db;
        }
        public async Task<ProductDTO> Create(ProductDTO productDTO)
        {
            var obj = AppMapper.ToEntity(productDTO);
            // The category already exists: link it by CategoryId only, never insert it again.
            // Likewise, only prices that are new (Id 0) are added with the product.
            obj.Category = null!;
            obj.ProductPrices = obj.ProductPrices.Where(p => p.Id == 0).ToList();
            var addedObj = _db.Products.Add(obj);
            await _db.SaveChangesAsync();
            return AppMapper.ToDto(addedObj.Entity);

        }

        public async Task<int> Delete(int id)
        {
            var obj = await _db.Products.FirstOrDefaultAsync(u => u.Id == id);

            if (obj != null)
            {
                _db.Products.Remove(obj);
                return await _db.SaveChangesAsync();
            }
            return 0;
        }

        public async Task<IEnumerable<ProductDTO>> GetAll(CancellationToken ct = default)
        {
            var products = await _db.Products.AsNoTracking().Include(u => u.Category).Include(u => u.ProductPrices).ToListAsync(ct);
            return AppMapper.ToDtos(products);
        }

        public async Task<ProductDTO> GetById(int id, CancellationToken ct = default)
        {
            var obj = await _db.Products.Include(u => u.Category).Include(u => u.ProductPrices).FirstOrDefaultAsync(p => p.Id == id, ct);
            if (obj != null)
            {
                return AppMapper.ToDto(obj);
            }
            return new ProductDTO();
        }

        public async Task<ProductDTO> Update(ProductDTO productDTO)
        {
            var objFromDb = await _db.Products.FirstOrDefaultAsync(u => u.Id == productDTO.Id);
            {
                if (objFromDb != null)
                {
                    objFromDb.Name = productDTO.Name;
                    objFromDb.Description = productDTO.Description;
                    objFromDb.ImageUrl = productDTO.ImageUrl;
                    objFromDb.CategoryId = productDTO.CategoryId;
                    objFromDb.Color = productDTO.Color;
                    objFromDb.ShopFavorites = productDTO.ShopFavorites;
                    objFromDb.CustomerFavorite = productDTO.CustomerFavorite;
                    _db.Products.Update(objFromDb);
                    await _db.SaveChangesAsync();
                    return AppMapper.ToDto(objFromDb);
                }
                return productDTO;
            }
        }
    }
}
