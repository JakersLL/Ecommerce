namespace Ecommerce.WebApi.Entities;

public partial class Order
{
    public int OrderId { get; set; }

    public decimal TotalAmount { get; set; }

    public DateTime OrderDate { get; set; }

    // Opcional: las órdenes anteriores al login no tienen usuario.
    public int? UserId { get; set; }

    public string PaymentMethod { get; set; } = "ContraEntrega";

    public string Status { get; set; } = "Pendiente";

    // Datos de entrega: nulos en las órdenes anteriores al pago contra entrega.
    public string? DeliveryName { get; set; }

    public string? DeliveryPhone { get; set; }

    public string? DeliveryAddress { get; set; }

    public string? Notes { get; set; }

    public virtual User? User { get; set; }

    public virtual ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
}
