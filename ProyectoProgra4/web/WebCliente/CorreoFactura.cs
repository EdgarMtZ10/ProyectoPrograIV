using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Web;

namespace WebCliente
{
    // CLIENTE1: envía la factura con el detalle de la compra al correo del cliente.
    //credenciales SMTP están en Secretos.config 
    public static class CorreoFactura
    {
        // true si se envió, false si falta configuración o el servidor de correo falló
        public static bool Enviar(string destino, string numeroCompra, IList<LineaCarrito> lineas, decimal total)
        {
            string host = ConfigurationManager.AppSettings["SmtpHost"];
            string usuario = ConfigurationManager.AppSettings["SmtpUsuario"];
            string contrasena = ConfigurationManager.AppSettings["SmtpContrasena"];
            int puerto;

            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(usuario)
                || string.IsNullOrWhiteSpace(contrasena) || string.IsNullOrWhiteSpace(destino)
                || !int.TryParse(ConfigurationManager.AppSettings["SmtpPort"], out puerto))
                return false;

            try
            {
                using (var mensaje = new MailMessage())
                using (var smtp = new SmtpClient(host.Trim(), puerto))
                {
                    mensaje.From = new MailAddress(usuario.Trim(), "Nova Online");
                    mensaje.To.Add(destino.Trim());
                    mensaje.Subject = "Factura de su compra N.º " + numeroCompra + " - Nova Online";
                    mensaje.SubjectEncoding = Encoding.UTF8;
                    mensaje.BodyEncoding = Encoding.UTF8;
                    mensaje.IsBodyHtml = true;
                    mensaje.Body = ArmarCuerpo(numeroCompra, lineas, total);

                    smtp.EnableSsl = true;
                    smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
                    smtp.UseDefaultCredentials = false;   
                    smtp.Credentials = new NetworkCredential(usuario.Trim(), contrasena.Replace(" ", ""));
                    smtp.Timeout = 15000;
                    smtp.Send(mensaje);
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static string ArmarCuerpo(string numeroCompra, IList<LineaCarrito> lineas, decimal total)
        {
            var sb = new StringBuilder();
            sb.Append("<div style=\"font-family:Arial,sans-serif;font-size:14px;color:#222\">");
            sb.Append("<h2 style=\"margin:0 0 8px\">Nova Online - Factura</h2>");
            sb.Append("<p>Número de compra: <strong>").Append(Html(numeroCompra)).Append("</strong><br>");
            sb.Append("Fecha: ").Append(DateTime.Now.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)).Append("</p>");

            sb.Append("<table cellpadding=\"6\" cellspacing=\"0\" border=\"1\" style=\"border-collapse:collapse\">");
            sb.Append("<tr style=\"background:#f0f0f0\"><th>Código</th><th>Producto</th><th>Cantidad</th>")
              .Append("<th>Precio</th><th>Subtotal</th></tr>");

            foreach (LineaCarrito linea in lineas)
            {
                sb.Append("<tr><td>").Append(Html(linea.NoProducto))
                  .Append("</td><td>").Append(Html(linea.Nombre))
                  .Append("</td><td align=\"right\">").Append(linea.Cantidad.ToString(CultureInfo.InvariantCulture))
                  .Append("</td><td align=\"right\">").Append(Textos.MontoVista(linea.Precio))
                  .Append("</td><td align=\"right\">").Append(Textos.MontoVista(linea.Subtotal))
                  .Append("</td></tr>");
            }

            sb.Append("<tr><td colspan=\"4\" align=\"right\"><strong>Total</strong></td><td align=\"right\"><strong>")
              .Append(Textos.MontoVista(total)).Append("</strong></td></tr></table>");
            sb.Append("<p>Gracias por su compra.</p></div>");
            return sb.ToString();
        }

        private static string Html(string texto)
        {
            return HttpUtility.HtmlEncode(texto ?? "");
        }
    }
}