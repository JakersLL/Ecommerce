using Ecommerce.WebApi.Data;
using Ecommerce.WebApi.Dtos;
using Ecommerce.WebApi.Entities;
using Ecommerce.WebApi.Middleware;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.WebApi.Business
{
    public class ProductBusiness
    {
        private AppDbContext _db;
        private IWebHostEnvironment _env;
        private IConfiguration _config;
        private string folder;
        private string uploadsFolder;
        public ProductBusiness(AppDbContext db, IWebHostEnvironment env, IConfiguration config)
        {
            _db = db;
            _env = env;
            _config = config;
            folder = _config["ImageSettings:ProductsFolder"]!;
            uploadsFolder = Path.Combine(_env.WebRootPath, folder);
            Directory.CreateDirectory(uploadsFolder);
        }   

        private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
        private const long MaxImageBytes = 5 * 1024 * 1024; // 5 MB

        public async Task<int> Create(CreateProductRequest req)
        {
            var name = (req.name ?? "").Trim();
            if (name.Length < 2 || name.Length > 150)
                throw new BusinessException("El nombre debe tener entre 2 y 150 caracteres.");
            if (req.price <= 0)
                throw new BusinessException("El precio debe ser mayor a cero.");
            if (req.stockQuantity < 0)
                throw new BusinessException("La cantidad no puede ser negativa.");
            if (!await _db.Categories.AnyAsync(c => c.CategoryId == req.categoryId))
                throw new BusinessException("La categoría no existe.");

            if (req.image is null || req.image.Length == 0)
                throw new BusinessException("Debes seleccionar una imagen.");
            if (req.image.Length > MaxImageBytes)
                throw new BusinessException("La imagen no puede superar 5 MB.");

            string extension = Path.GetExtension(req.image.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                throw new BusinessException("Formato de imagen no permitido. Usa JPG, PNG o WEBP.");

            string fileName = $"{Guid.NewGuid()}{extension}";
            string filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await req.image.CopyToAsync(stream);
            }

            var eProduct = new Product
            {
                CategoryId = req.categoryId,
                Name = name,
                Price = req.price,
                StockQuantity = req.stockQuantity,
                Image = fileName
                
            };
            await _db.Products.AddAsync(eProduct);
            await _db.SaveChangesAsync();
            return eProduct.ProductId;
        }

        public async Task<List<GetProductResponse>> GetAll(string serverurl, string categoryId)
        {
            var query = _db.Products.AsNoTracking();

            if (categoryId != "0")
            {
                if (!int.TryParse(categoryId, out var catId))
                    throw new BusinessException("Categoría inválida.");
                query = query.Where(p => p.CategoryId == catId);
            }
                
            var products = await query
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new GetProductResponse(
                    p.ProductId,
                    p.CategoryId.ToString(),
                    p.Category.Name,
                    p.Name,
                    p.Price,
                    p.StockQuantity,
                    $"{serverurl}/{folder}/{p.Image}"
                    )).ToListAsync();

            return products;
        }
    }
}
