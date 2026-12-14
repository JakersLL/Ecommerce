using Ecommerce.WebApi.Data;
using Ecommerce.WebApi.Dtos;
using Ecommerce.WebApi.Entities;
using Ecommerce.WebApi.Middleware;
using Ecommerce.WebApi.Services;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.WebApi.Business
{
    public class OrderBusiness
    {
        private AppDbContext _db;
        private IConfiguration _config;
        private EmailService _email;
        private string folder;

        public OrderBusiness(AppDbContext db, IConfiguration config, EmailService email)
        {
            _db = db;
            _config = config;
            _email = email;
            folder = _config["ImageSettings:ProductsFolder"]!;
        }

        public async Task<CreateOrderResponse> Create(CreateOrderRequest req, int userId)
        {
            if (req.details is null || !req.details.Any())
                throw new BusinessException("El carrito está vacío.");

            // Solo existe pago contra entrega; otros métodos llegarán en versiones futuras.
            if (req.paymentMethod != PaymentMethods.CashOnDelivery)
                throw new BusinessException("Método de pago no disponible.");

            var deliveryName = (req.deliveryName ?? "").Trim();
            var deliveryPhone = (req.deliveryPhone ?? "").Trim();
            var deliveryAddress = (req.deliveryAddress ?? "").Trim();
            var notes = string.IsNullOrWhiteSpace(req.notes) ? null : req.notes.Trim();

            if (deliveryName.Length < 2 || deliveryName.Length > 150)
                throw new BusinessException("Ingresa el nombre completo de quien recibe.");
            if (!System.Text.RegularExpressions.Regex.IsMatch(deliveryPhone, @"^[0-9+()\-\s]{7,20}$"))
                throw new BusinessException("Ingresa un teléfono válido (7 a 20 dígitos).");
            if (deliveryAddress.Length < 5 || deliveryAddress.Length > 250)
                throw new BusinessException("Ingresa la dirección de entrega (mínimo 5 caracteres).");
            if (notes is not null && notes.Length > 500)
                throw new BusinessException("Las observaciones no pueden superar 500 caracteres.");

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
                PaymentMethod = PaymentMethods.CashOnDelivery,
                Status = "Pendiente",
                DeliveryName = deliveryName,
                DeliveryPhone = deliveryPhone,
                DeliveryAddress = deliveryAddress,
                Notes = notes,
                TotalAmount = details.Sum(d => d.UnitPrice * d.Quantity),
                OrderDetails = details
            };

            await _db.Orders.AddAsync(order);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            // La compra ya está guardada. El recibo se manda aparte: si falla el correo,
            // la orden sigue siendo válida. Se envía al correo registrado del usuario
            // (leído de la base de datos), nunca a uno enviado por el navegador.
            var receiptQueued = false;
            var buyer = await _db.Users.AsNoTracking()
                .Where(u => u.UserId == userId)
                .Select(u => new { u.FullName, u.Email })
                .FirstOrDefaultAsync();

            if (buyer is not null && _email.IsConfigured)
            {
                _email.QueueReceipt(new ReceiptData(
                    order.OrderId,
                    order.OrderDate == default ? DateTime.Now : order.OrderDate,
                    buyer.FullName,
                    buyer.Email,
                    order.TotalAmount,
                    details.Select(d => new ReceiptLine(products[d.ProductId].Name, d.Quantity, d.UnitPrice)).ToList(),
                    deliveryName,
                    deliveryPhone,
                    deliveryAddress,
                    notes));
                receiptQueued = true;
            }

            return new CreateOrderResponse(order.OrderId, receiptQueued);
        }

        public static readonly string[] Statuses = ["Pendiente", "En camino", "Entregado", "Cancelado"];

        /// <summary>
        /// Cambia el estado de un pedido. "Entregado" y "Cancelado" son finales.
        /// Al cancelar, las unidades vuelven al inventario.
        /// </summary>
        public async Task UpdateStatus(int orderId, string status)
        {
            if (!Statuses.Contains(status))
                throw new BusinessException("Estado no válido.");

            var order = await _db.Orders.Include(o => o.OrderDetails).FirstOrDefaultAsync(o => o.OrderId == orderId)
                ?? throw new BusinessException("La orden no existe.", StatusCodes.Status404NotFound);

            if (order.Status == status) return;

            if (order.Status == "Entregado" || order.Status == "Cancelado")
                throw new BusinessException($"La orden ya está {order.Status.ToLower()} y no se puede modificar.", StatusCodes.Status409Conflict);

            await using var tx = await _db.Database.BeginTransactionAsync();

            if (status == "Cancelado")
            {
                foreach (var detail in order.OrderDetails)
                {
                    var qty = detail.Quantity;
                    var productId = detail.ProductId;
                    await _db.Products
                        .Where(p => p.ProductId == productId)
                        .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity + qty));
                }
            }

            order.Status = status;
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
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
                    o.PaymentMethod,
                    o.Status,
                    o.DeliveryName,
                    o.DeliveryPhone,
                    o.DeliveryAddress,
                    o.Notes,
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
