using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace Ecommerce.WebApi.Services
{
    /// <summary>
    /// Envía el recibo de compra por SMTP (por defecto Gmail, gratis).
    /// Si no hay credenciales configuradas, no envía nada y la compra funciona igual.
    /// </summary>
    public class EmailService(IConfiguration _config, ILogger<EmailService> _logger)
    {
        private static readonly CultureInfo Co = new("es-CO");
        private const decimal IvaRate = 1.19m; // los precios ya incluyen IVA del 19%

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(_config["Email:User"]) &&
            !string.IsNullOrWhiteSpace(_config["Email:Password"]);

        /// <summary>
        /// Envía el recibo en segundo plano: el cliente no espera al servidor de correo
        /// y un fallo del correo nunca deshace una compra ya registrada.
        /// </summary>
        public void QueueReceipt(ReceiptData data)
        {
            if (!IsConfigured)
            {
                _logger.LogWarning("Email:User/Password no configurados: no se envía el recibo de la orden {OrderId}.", data.OrderId);
                return;
            }

            _ = Task.Run(async () =>
            {
                try
                {
                    await SendAsync(data.CustomerEmail, $"Recibo de tu compra #{data.OrderId} - Mi Tienda", BuildReceiptHtml(data));
                    _logger.LogInformation("Recibo de la orden {OrderId} enviado.", data.OrderId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "No se pudo enviar el recibo de la orden {OrderId}.", data.OrderId);
                }
            });
        }

        private async Task SendAsync(string to, string subject, string htmlBody)
        {
            var host = _config["Email:Host"] ?? "smtp.gmail.com";
            var port = int.TryParse(_config["Email:Port"], out var p) ? p : 587;
            var user = _config["Email:User"]!;
            var from = _config["Email:From"] ?? user;
            var fromName = _config["Email:FromName"] ?? "Mi Tienda";

            using var message = new MailMessage
            {
                From = new MailAddress(from, fromName),
                Subject = subject,
                SubjectEncoding = Encoding.UTF8,
                Body = htmlBody,
                BodyEncoding = Encoding.UTF8,
                IsBodyHtml = true,
            };
            message.To.Add(new MailAddress(to));

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = true, // STARTTLS en el puerto 587
                Credentials = new NetworkCredential(user, _config["Email:Password"]),
                Timeout = 15000,
            };
            await client.SendMailAsync(message);
        }

        private static string BuildReceiptHtml(ReceiptData d)
        {
            // Todo texto que viene de la base de datos se codifica para que no pueda inyectar HTML.
            static string E(string s) => WebUtility.HtmlEncode(s);

            var subtotal = Math.Round(d.Total / IvaRate, 2);
            var iva = d.Total - subtotal;

            var notesHtml = string.IsNullOrWhiteSpace(d.Notes)
                ? ""
                : "<br><strong>Observaciones:</strong> " + E(d.Notes);

            var rows = new StringBuilder();
            foreach (var l in d.Lines)
            {
                rows.Append($@"
        <tr>
          <td style=""padding:6px 4px;border-bottom:1px solid #eee"">{E(l.ProductName)}</td>
          <td style=""padding:6px 4px;border-bottom:1px solid #eee;text-align:center"">{l.Quantity}</td>
          <td style=""padding:6px 4px;border-bottom:1px solid #eee;text-align:right"">{Money(l.UnitPrice)}</td>
          <td style=""padding:6px 4px;border-bottom:1px solid #eee;text-align:right"">{Money(l.UnitPrice * l.Quantity)}</td>
        </tr>");
            }

            return $@"<!DOCTYPE html>
<html lang=""es"">
<body style=""margin:0;padding:12px;background:#f4f6f8;font-family:Arial,Helvetica,sans-serif;color:#222"">
  <div style=""max-width:560px;margin:0 auto;background:#fff;border-radius:8px;padding:16px"">
    <h1 style=""margin:0 0 4px;font-size:22px;color:#0b5cbf"">Mi Tienda</h1>
    <p style=""margin:0 0 20px;color:#666"">Recibo de compra</p>

    <p>Hola <strong>{E(d.CustomerName)}</strong>, gracias por tu compra. Este es el resumen de tu pedido:</p>

    <p style=""margin:16px 0"">
      <strong>Orden #{d.OrderId}</strong><br>
      Fecha: {d.Date.ToString("dd-MM-yyyy HH:mm", Co)}
    </p>

    <table style=""width:100%;border-collapse:collapse;font-size:13px;table-layout:auto"">
      <thead>
        <tr style=""background:#f0f4fa"">
          <th style=""padding:6px 4px;text-align:left"">Producto</th>
          <th style=""padding:6px 4px"">Cant.</th>
          <th style=""padding:6px 4px;text-align:right"">Precio</th>
          <th style=""padding:6px 4px;text-align:right"">Subtotal</th>
        </tr>
      </thead>
      <tbody>{rows}
      </tbody>
    </table>

    <table style=""width:100%;margin-top:16px;font-size:14px"">
      <tr><td style=""text-align:right;color:#666"">Subtotal</td><td style=""text-align:right;width:120px"">{Money(subtotal)}</td></tr>
      <tr><td style=""text-align:right;color:#666"">IVA (19%)</td><td style=""text-align:right"">{Money(iva)}</td></tr>
      <tr><td style=""text-align:right;font-size:16px""><strong>Total</strong></td><td style=""text-align:right;font-size:16px""><strong>{Money(d.Total)}</strong></td></tr>
    </table>

    <div style=""margin-top:20px;padding:12px;background:#f0f7f1;border-radius:6px;font-size:14px"">
      <strong>Pago contra entrega</strong><br>
      Pagarás en efectivo cuando recibas tu pedido.<br><br>
      <strong>Entrega para:</strong> {E(d.DeliveryName)}<br>
      <strong>Teléfono:</strong> {E(d.DeliveryPhone)}<br>
      <strong>Dirección:</strong> {E(d.DeliveryAddress)}{notesHtml}
    </div>

    <p style=""margin-top:24px;font-size:12px;color:#888"">
      Los precios incluyen IVA. Este correo es un comprobante automático; si no realizaste esta compra, ignóralo.
    </p>
  </div>
</body>
</html>";
        }

        // 25000 -> "$ 25.000"; 2100.84 -> "$ 2.100,84"
        private static string Money(decimal value) =>
            "$ " + value.ToString(value % 1 == 0 ? "N0" : "N2", Co);
    }
}
