using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace WebCliente
{
    // Mensajes del sitio 
    public static class Textos
    {
        // ---------- Mensajes  ----------

        public const string MsgCompraExitosa = "¡Compra realizada de forma exitosa!";             // CLIENTE1
        public const string MsgErrorProceso = "Error al realizar el proceso";                     // CLIENTE1 (+ detalle)
        public const string MsgConfirmarAgregar = "¿Desea agregar el producto al carrito de compras?"; // CLIENTE1
        public const string MsgRegistroExitoso = "Registro exitoso";                              // CLIENTE2
        public const string MsgModificacionExitosa = "Modificación realizada de forma exitosa";   // CLIENTE2
        public const string MsgCredencialesIncorrectas = "Usuario y/o contraseña incorrectos";    // CLIENTE3

        // ---------- Detalles que acompañan a los mensajes  ----------

        public const string MsgSinConexion = "No se pudo conectar con el servicio. Intente de nuevo más tarde.";
        public const string MsgCorreoNoEnviado = "No se pudo enviar el correo electrónico con la factura.";
        public const string MsgPreguntarCantidad = "¿Cuántas unidades desea agregar?";
        public const string MsgSinResultados = "No se encontraron resultados.";
        public const string MsgCarritoVacio = "El carrito de compras está vacío.";

        // Mismo separador que usa WsVerificador entre un error y otro
        public const string SeparadorErrores = " | ";

        // "Error al realizar el proceso" + detalle
        public static string ErrorProceso(string detalle)
        {
            return string.IsNullOrWhiteSpace(detalle)
                ? MsgErrorProceso
                : MsgErrorProceso + SeparadorErrores + detalle.Trim();
        }

        public static string CampoObligatorio(string campo)
        {
            return campo + ": es obligatorio.";
        }

        // "A | B | C" -> ["A", "B", "C"] para mostrar un error por línea
        public static List<string> PartirErrores(string mensaje)
        {
            return (mensaje ?? "")
                .Split(new[] { SeparadorErrores }, StringSplitOptions.RemoveEmptyEntries)
                .Select(e => e.Trim())
                .Where(e => e.Length > 0)
                .ToList();
        }

        public static string NombreCompleto(string nombre, string primerApellido, string segundoApellido)
        {
            return string.Join(" ", new[] { nombre, primerApellido, segundoApellido }
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(p => p.Trim()));
        }

        // ---------- Fechas ----------

        private static readonly CultureInfo Invariante = CultureInfo.InvariantCulture;
        private const string FormatoServicio = "yyyyMMdd";
        private const string FormatoVista = "dd/MM/yyyy";

        
        public static string HoyServicio()
        {
            return DateTime.Now.ToString(FormatoServicio, Invariante);
        }

        
        public static string FechaVista(string fechaServicio)
        {
            DateTime fecha;
            if (DateTime.TryParseExact((fechaServicio ?? "").Trim(), FormatoServicio, Invariante,
                                       DateTimeStyles.None, out fecha))
                return fecha.ToString(FormatoVista, Invariante);
            return fechaServicio ?? "";
        }

       
        public static string FechaServicio(string fechaVista)
        {
            DateTime fecha;
            if (DateTime.TryParseExact((fechaVista ?? "").Trim(), "d/M/yyyy", Invariante,
                                       DateTimeStyles.None, out fecha))
                return fecha.ToString(FormatoServicio, Invariante);
            return null;
        }

        // ---------- Montos  ----------

        private const string Colon = "\u20A1"; // ₡

        
        public static string MontoServicio(decimal monto)
        {
            return Math.Round(monto, 2, MidpointRounding.AwayFromZero).ToString("0.00", Invariante);
        }

        
        public static decimal? LeerMonto(string monto)
        {
            string limpio = (monto ?? "").Replace(Colon, "").Replace(",", "").Replace(" ", "").Trim();
            decimal valor;
            if (decimal.TryParse(limpio, NumberStyles.AllowDecimalPoint, Invariante, out valor))
                return valor;
            return null;
        }

        
        public static string MontoVista(decimal monto)
        {
            return Colon + monto.ToString("#,##0.00", Invariante);
        }

        
        public static string MontoVista(string montoServicio)
        {
            decimal? valor = LeerMonto(montoServicio);
            return valor.HasValue ? MontoVista(valor.Value) : (montoServicio ?? "");
        }

        // ---------- Filtros ----------

        private static readonly Regex RxFecha = new Regex(@"^\d{1,2}/\d{1,2}/\d{4}$");
        private static readonly Regex RxMesAnio = new Regex(@"^(\d{1,2})/(\d{4})$");
        private static readonly Regex RxMonto = new Regex(@"^\u20A1?\s*(\d{1,3}(,\d{3})+|\d+)(\.\d{1,2})?$");

        
        public static string FiltroServicio(string filtro)
        {
            string texto = (filtro ?? "").Trim();
            if (texto.Length == 0) return "";

            if (RxFecha.IsMatch(texto))
            {
                string fecha = FechaServicio(texto);
                if (fecha != null) return fecha;
            }

            Match mesAnio = RxMesAnio.Match(texto);
            if (mesAnio.Success)
            {
                int mes = int.Parse(mesAnio.Groups[1].Value);
                if (mes >= 1 && mes <= 12)
                    return mesAnio.Groups[2].Value + mes.ToString("00");
            }

            if (RxMonto.IsMatch(texto))
                return texto.Replace(Colon, "").Replace(",", "").Replace(" ", "");

            return texto;
        }
    }
}