using Ecommerce.WebApi.Data;
using Ecommerce.WebApi.Dtos;
using Ecommerce.WebApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.WebApi.Business
{
    public class OrderBusiness
    {
        private AppDbContext _db;
        private IConfiguration _config;
        private string folder;
        
        public OrderBusiness(AppDbContext db, IWebHostEnvironment env, IConfiguration config)
        {
            _db = db;
            _config = config;
            folder = _config["ImageSettings:ProductsFolder"]!;
            
        }

        public async Task<int> Create(CreateOrderRequest req)
        {
            foreach(var product in req.details)
            {
                var productFound = await _db.Products.FindAsync(product.productId);
                productFound!.StockQuantity -= product.quantity;
            }

            var eOrder = new Order
            {
                TotalAmount = req.totalAmount,
                OrderDetails = req.details.Select(d => new OrderDetail
                {
                    ProductId = d.productId,
                    Quantity = d.quantity,
                    UnitPrice = d.unitPrice
                }).ToList()
            };

            await _db.Orders.AddAsync(eOrder);
            await _db.SaveChangesAsync();

            return eOrder.OrderId;
        }

        public async Task<IEnumerable<GetOrderResponse>> GetAll(string serverurl)
        {
            var orders = await _db.Orders
                .AsNoTracking()
                .Select(o => new GetOrderResponse(
                    o.OrderId,
                    o.OrderDate.ToString("dd-MM-yyyy HH:mm:ss"),
                    o.TotalAmount,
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
