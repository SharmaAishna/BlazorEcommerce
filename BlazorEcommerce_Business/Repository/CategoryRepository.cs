using BlazorEcommerce_Business.Mapper;
using BlazorEcommerce_Business.Repository.IRepository;
using BlazorEcommerce_DataAccessLayer;
using BlazorEcommerce_DataAccessLayer.Data;
using EcommerceModel;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Threading.Tasks;

namespace BlazorEcommerce_Business.Repository
{
    public class CategoryRepository : ICategoryRepository
    {
        private readonly ApplicationDbContext _db;
        public CategoryRepository(ApplicationDbContext db)
        {
            _db = db;
        }


        public async Task<CategoryDTO> Create(CategoryDTO objDTO)
        {
            var obj = AppMapper.ToEntity(objDTO);
            obj.CreateDate = DateTime.Now;
            //    Category category = new Category()
            //{
            //    Name = objDTO.Name,
            //    Id = objDTO.Id,
            //    CreateDate = DateTime.Now
            //};
            var addedObj = _db.Categories.Add(obj);
            await _db.SaveChangesAsync();
            return AppMapper.ToDto(addedObj.Entity);
            //return new CategoryDTO()
            //{
            //    Id = category.Id,
            //    Name = category.Name
            //};
        }

        public async Task<int> Delete(int id)
        {
            var obj = await _db.Categories.FirstOrDefaultAsync(u => u.Id == id);

            if (obj != null)
            {
                _db.Categories.Remove(obj);
                return await _db.SaveChangesAsync();
            }
            return 0;

        }

        public async Task<IEnumerable<CategoryDTO>> GetAll()
        {
            return AppMapper.ToDtos(await _db.Categories.AsNoTracking().ToListAsync());
        }

        public async Task<CategoryDTO> GetById(int id)
        {
            var obj = await _db.Categories.FirstOrDefaultAsync(u => u.Id == id);
            if (obj != null)
            {

                return AppMapper.ToDto(obj);
            }
            return new CategoryDTO();

        }

        public async Task<CategoryDTO> Update(CategoryDTO objDTO)
        {
            var obj = await _db.Categories.FirstOrDefaultAsync(u => u.Id == objDTO.Id);
            if (obj != null)
            {//we will not update the id and created date.
                obj.Name = objDTO.Name;
                _db.Categories.Update(obj);
                await _db.SaveChangesAsync();
                return AppMapper.ToDto(obj);
            }
            return objDTO;
        }
    }
}
