using Ecommerce.WebApi.Data;
using Ecommerce.WebApi.Dtos;
using Ecommerce.WebApi.Entities;
using Ecommerce.WebApi.Middleware;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.WebApi.Business
{
    public class OrderBusiness
    {
        private AppDbContext _db;
        private IConfiguration _config;
        private string folder;

        public OrderBusiness(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
            folder = _config["ImageSettings:ProductsFolder"]!;
        }

        public async Task<int> Create(CreateOrderRequest req, int userId)
        {
            if (req.details is null || !req.details.Any())
                throw new BusinessException("El carrito está vacío.");

            // Une líneas repetidas del mismo producto y valida cantidades.
            var lines = req.details
                .GroupBy(d => d.productId)
                .Select(g => new { ProductId = g.Key, Quantity = g.Sum(x => x.quantity) })
                .ToList();

            if (lines.Any(l => l.Quantity <= 0))
                throw new BusinessException("Las cantidades deben ser mayores a cero.");

            var ids = lines.Select(l => l.ProductId).ToList();
            var products = await _db.Products
                .AsNoTracking()
                .Where(p => ids.Contains(p.ProductId))
                .ToDictionaryAsync(p => p.ProductId);

            if (products.Count != ids.Count)
                throw new BusinessException("Alguno de los productos ya no existe.");

            await using var tx = await _db.Database.BeginTransactionAsync();

            // Descuenta el stock con un UPDATE atómico condicionado a que alcance.
            // Si dos clientes compran a la vez, solo uno puede llevarse la última unidad.
            foreach (var line in lines)
            {
                var qty = line.Quantity;
                var affected = await _db.Products
                    .Where(p => p.ProductId == line.ProductId && p.StockQuantity >= qty)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity - qty));

                if (affected == 0)
                {
                    var name = products[line.ProductId].Name;
                    throw new BusinessException($"No hay stock suficiente de \"{name}\".");
                }
            }

            // Precios tomados de la base de datos, no del navegador.
            var details = lines.Select(l => new OrderDetail
            {
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                UnitPrice = products[l.ProductId].Price
            }).ToList();

            var order = new Order
            {
                UserId = userId,
                TotalAmount = details.Sum(d => d.UnitPrice * d.Quantity),
                OrderDetails = details
            };

            await _db.Orders.AddAsync(order);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return order.OrderId;
        }

        /// <summary>Admin: todas las órdenes. Cliente: solo las suyas.</summary>
        public async Task<IEnumerable<GetOrderResponse>> GetAll(string serverurl, int userId, bool isAdmin)
        {
            var query = _db.Orders.AsNoTracking();

            if (!isAdmin)
                query = query.Where(o => o.UserId == userId);

            var orders = await query
                .OrderBy(o => o.OrderId)
                .Select(o => new GetOrderResponse(
                    o.OrderId,
                    o.OrderDate.ToString("dd-MM-yyyy HH:mm:ss"),
                    o.TotalAmount,
                    o.User != null ? o.User.FullName : "Sin registro",
                    o.OrderDetails.Select(od => new GetOrderDetailResponse(
                        $"{serverurl}/{folder}/{od.Product.Image}",
                        od.Product.Name,
                        od.Quantity,
                        od.Quantity * od.UnitPrice
                    ))
                ))
                .ToListAsync();
            return orders;
        }
    }
}
