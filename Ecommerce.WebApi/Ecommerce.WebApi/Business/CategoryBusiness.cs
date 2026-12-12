using Ecommerce.WebApi.Data;
using Ecommerce.WebApi.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.WebApi.Business
{
    public class CategoryBusiness(AppDbContext _db)
    {
        public async Task<List<GetCategoryResponse>> GetAll()
        {
            var categorias = await _db.Categories.AsNoTracking().Select(e => new GetCategoryResponse(e.CategoryId.ToString(), e.Icon, e.Name)).ToListAsync();
            return categorias;
        }   
    }
}
