using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.ServiceModel;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using WebCliente.Models;
using Almacen = WebCliente.WsConsultasAlmacenRef;
using Consultas = WebCliente.WsConsultasVerificadorRef;
using Usuarios = WebCliente.WsConsultasUsuariosRef;
using Verificador = WebCliente.WsVerificadorRef;

namespace WebCliente.Controllers
{
    // CLIENTE1: catálogo de productos, carrito de compras y pago.
    
    public class TiendaController : Controller
    {
        private const string MsgProductoAgregado = "Producto agregado al carrito de compras.";
        private const string MsgCarritoActualizado = "Carrito de compras actualizado.";
        private const string MsgProductoNoExiste = "El producto no existe.";
        private const string MsgCantidadInvalida = "Cantidad: debe ser un número entero mayor que cero.";
        private const string MsgSinInventario = "Cantidad: no hay suficientes unidades disponibles (disponibles: {0}).";
        private const string MsgUsuarioNoEncontrado = "No se encontraron los datos del usuario para registrarlo como cliente.";

        private const string PaisPorDefecto = "CR";
        private const string TransaccionAgregar = "agregar";
        private const int LargoDireccion = 150;

        // Mismas reglas que valida el verificador
        private static readonly Regex RxTarjeta = new Regex(@"^\d{13,19}$");
        private static readonly Regex RxVencimiento = new Regex(@"^(0[1-9]|1[0-2])/(\d{2})$");
        private static readonly Regex RxCodigo = new Regex(@"^\d{3,4}$");
        private static readonly Regex RxPais = new Regex(@"^[A-Z]{2}$");
        private static readonly Regex RxTelefono = new Regex(@"^(\+?506[ -]?)?[245678]\d{3}[ -]?\d{4}$");

        // CLIENTE1: al ingresar se muestra la lista de productos con nombre y cantidad disponible
        [HttpGet]
        public ActionResult Index()
        {
            var cliente = new Almacen.ServicioConsultasAlmacenSoapClient();
            try
            {
                Almacen.ProductoDto[] productos = cliente.ListarProductos("");
                cliente.Close();
                return View(productos ?? new Almacen.ProductoDto[0]);
            }
            catch (FaultException ex)
            {
                cliente.Abort();
                TempData["Error"] = Textos.ErrorProceso(ex.Message);
            }
            catch (Exception)
            {
                cliente.Abort();
                TempData["Error"] = Textos.ErrorProceso(Textos.MsgSinConexion);
            }
            return View(new Almacen.ProductoDto[0]);
        }

        // CLIENTE1: agrega al carrito (no exige sesión). Nombre, precio y existencia
       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Agregar(string noProducto, string cantidad)
        {
            int unidades;
            if (!LeerCantidad(cantidad, out unidades))
                return Volver("Index", MsgCantidadInvalida);

            string error;
            Almacen.ProductoDto producto = ConsultarProducto(noProducto, out error);
            if (producto == null)
                return Volver("Index", error);

            LineaCarrito linea = SesionWeb.BuscarLinea(producto.NoProducto);
            int enCarrito = linea == null ? 0 : linea.Cantidad;
            int disponible = Disponible(producto);
            if (enCarrito + unidades > disponible)
                return Volver("Index", string.Format(MsgSinInventario, disponible));

            SesionWeb.AgregarAlCarrito(producto.NoProducto, producto.Nombre, Precio(producto), unidades);
            TempData["Exito"] = MsgProductoAgregado;
            return RedirectToAction("Index");
        }

        // CLIENTE1: el carrito exige sesión; sin sesión va a CLIENTE3 y regresa aquí
        [RequiereCliente]
        [HttpGet]
        public ActionResult Carrito()
        {
            var pago = new PagoVista { Pais = PaisPorDefecto };

            if (SesionWeb.Carrito.Count > 0)
            {
                string error;
                bool? registrado = ClienteRegistrado(out error);
                if (registrado == null)
                    TempData["Error"] = Textos.ErrorProceso(error);
                pago.PedirFacturacion = registrado == false;
            }

            return View(pago);
        }

        [RequiereCliente]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Actualizar(string noProducto, string cantidad)
        {
            int unidades;
            if (!LeerCantidad(cantidad, out unidades))
                return Volver("Carrito", MsgCantidadInvalida);

            string error;
            Almacen.ProductoDto producto = ConsultarProducto(noProducto, out error);
            if (producto == null)
                return Volver("Carrito", error);

            int disponible = Disponible(producto);
            if (unidades > disponible)
                return Volver("Carrito", string.Format(MsgSinInventario, disponible));

            SesionWeb.CambiarCantidad(producto.NoProducto, unidades);
            TempData["Exito"] = MsgCarritoActualizado;
            return RedirectToAction("Carrito");
        }

        [RequiereCliente]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Quitar(string noProducto)
        {
            SesionWeb.QuitarDelCarrito(noProducto);
            TempData["Exito"] = MsgCarritoActualizado;
            return RedirectToAction("Carrito");
        }

        // CLIENTE1: pago con WS_VERIFICADOR2, factura por correo y mensaje final.
        
        [RequiereCliente]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Pagar([Bind(Exclude = "PedirFacturacion")] PagoVista pago)
        {
            if (SesionWeb.Carrito.Count == 0)
                return Volver("Index", Textos.MsgCarritoVacio);

            // Se vuelve a consultar
            string error;
            bool? registrado = ClienteRegistrado(out error);
            if (registrado == null)
                return Volver("Index", error);
            pago.PedirFacturacion = !registrado.Value;

            // Si algo no es válido no se llama a ningún servicio
            ValidarPago(pago);
            if (!ModelState.IsValid)
                return VistaCarrito(pago);

            // Primera compra: registrar al cliente en el verificador 
            if (pago.PedirFacturacion)
            {
                error = RegistrarCliente(pago);
                if (error != null)
                {
                    TempData["Error"] = Textos.ErrorProceso(error);
                    return VistaCarrito(pago);
                }
            }

            // Copia para la factura: el carrito queda vacio solo si la compra se completa 
            List<LineaCarrito> lineas = SesionWeb.Carrito.ToList();
            decimal total = SesionWeb.TotalCarrito;

            string numeroCompra;
            Verificador.Respuesta respuesta;
            try
            {
                respuesta = RegistrarCompra(pago, lineas, total, out numeroCompra);
            }
            catch (FaultException ex)
            {
                return Volver("Index", ex.Message);
            }
            catch (Exception)
            {
                return Volver("Index", Textos.MsgSinConexion);
            }

            if (respuesta == null || !respuesta.Resultado)
                return Volver("Index", respuesta == null ? null : respuesta.Mensaje);

            SesionWeb.VaciarCarrito();
            TempData["Exito"] = Textos.MsgCompraExitosa;

            if (!CorreoFactura.Enviar(SesionWeb.Correo, numeroCompra, lineas, total))
                TempData["Error"] = Textos.MsgCorreoNoEnviado;

            return RedirectToAction("Index");
        }

        // ---------- Pago ----------

        
        private ActionResult VistaCarrito(PagoVista pago)
        {
            pago.NumeroTarjeta = null;
            pago.CodigoVerificacion = null;
            return View("Carrito", pago);
        }

        private void ValidarPago(PagoVista pago)
        {
            pago.NumeroTarjeta = Regex.Replace(pago.NumeroTarjeta ?? "", @"[\s-]", "");
            pago.FechaVencimiento = (pago.FechaVencimiento ?? "").Trim();
            pago.CodigoVerificacion = (pago.CodigoVerificacion ?? "").Trim();

            if (pago.NumeroTarjeta.Length == 0)
                ModelState.AddModelError("NumeroTarjeta", Textos.CampoObligatorio("Número de tarjeta"));
            else if (!RxTarjeta.IsMatch(pago.NumeroTarjeta))
                ModelState.AddModelError("NumeroTarjeta", "Número de tarjeta: debe tener entre 13 y 19 dígitos.");

            if (pago.FechaVencimiento.Length == 0)
                ModelState.AddModelError("FechaVencimiento", Textos.CampoObligatorio("Fecha de vencimiento"));
            else if (!VencimientoVigente(pago.FechaVencimiento))
                ModelState.AddModelError("FechaVencimiento", "Fecha de vencimiento: formato MM/AA y no puede estar vencida.");

            if (pago.CodigoVerificacion.Length == 0)
                ModelState.AddModelError("CodigoVerificacion", Textos.CampoObligatorio("Código de verificación"));
            else if (!RxCodigo.IsMatch(pago.CodigoVerificacion))
                ModelState.AddModelError("CodigoVerificacion", "Código de verificación: debe tener 3 o 4 dígitos.");

            if (!pago.PedirFacturacion)
                return;

            pago.Pais = (pago.Pais ?? "").Trim().ToUpperInvariant();
            pago.Telefono = (pago.Telefono ?? "").Trim();
            pago.Direccion = (pago.Direccion ?? "").Trim();

            if (pago.Pais.Length == 0)
                ModelState.AddModelError("Pais", Textos.CampoObligatorio("País"));
            else if (!RxPais.IsMatch(pago.Pais))
                ModelState.AddModelError("Pais", "País: código de 2 letras (por ejemplo CR).");

            if (pago.Telefono.Length == 0)
                ModelState.AddModelError("Telefono", Textos.CampoObligatorio("Teléfono"));
            else if (!RxTelefono.IsMatch(pago.Telefono))
                ModelState.AddModelError("Telefono", "Teléfono: 8 dígitos y debe empezar con 2, 4, 5, 6, 7 u 8.");

            if (pago.Direccion.Length == 0)
                ModelState.AddModelError("Direccion", Textos.CampoObligatorio("Dirección"));
            else if (pago.Direccion.Length > LargoDireccion)
                ModelState.AddModelError("Direccion", "Dirección: máximo " + LargoDireccion + " caracteres.");
        }

        // MM/AA válido y que no haya pasado el último día de ese mes
        private static bool VencimientoVigente(string texto)
        {
            Match partes = RxVencimiento.Match(texto);
            if (!partes.Success)
                return false;

            int mes = int.Parse(partes.Groups[1].Value, CultureInfo.InvariantCulture);
            int anio = 2000 + int.Parse(partes.Groups[2].Value, CultureInfo.InvariantCulture);
            var finDeMes = new DateTime(anio, mes, DateTime.DaysInMonth(anio, mes));
            return finDeMes >= DateTime.Today;
        }

        //consulta si existe o no el cliente en mysql
        private static bool? ClienteRegistrado(out string error)
        {
            error = null;
            var cliente = new Consultas.ServicioConsultasVerificadorSoapClient();
            try
            {
                Consultas.ClienteDto datos = cliente.ObtenerCliente(SesionWeb.Id);
                cliente.Close();
                return datos != null;
            }
            catch (FaultException ex)
            {
                cliente.Abort();
                error = ex.Message;
                return null;
            }
            catch (Exception)
            {
                cliente.Abort();
                error = Textos.MsgSinConexion;
                return null;
            }
        }

        // Primera compra: nombre y apellidos vienen de Mongo; se registra con WS_VERIFICADOR1.
       
        private static string RegistrarCliente(PagoVista pago)
        {
            Usuarios.UsuarioDto usuario;
            var consultas = new Usuarios.ServicioConsultasUsuariosSoapClient();
            try
            {
                usuario = consultas.ObtenerUsuario(SesionWeb.Id);
                consultas.Close();
            }
            catch (FaultException ex)
            {
                consultas.Abort();
                return ex.Message;
            }
            catch (Exception)
            {
                consultas.Abort();
                return Textos.MsgSinConexion;
            }

            if (usuario == null)
                return MsgUsuarioNoEncontrado;

            string correo = string.IsNullOrWhiteSpace(SesionWeb.Correo) ? usuario.Correo : SesionWeb.Correo;

            var verificador = new Verificador.ServicioVerificadorSoapClient();
            try
            {
                Verificador.Respuesta respuesta = verificador.MantenimientoCliente(
                    SesionWeb.Id, pago.Pais, usuario.Nombre, usuario.PrimerApellido, usuario.SegundoApellido,
                    correo, pago.Telefono, pago.Direccion, TransaccionAgregar);
                verificador.Close();

                if (respuesta != null && respuesta.Resultado)
                    return null;
                return respuesta == null ? Textos.MsgSinConexion : respuesta.Mensaje;
            }
            catch (FaultException ex)
            {
                verificador.Abort();
                return ex.Message;
            }
            catch (Exception)
            {
                verificador.Abort();
                return Textos.MsgSinConexion;
            }
        }

        // Si el número de compra ya fue usado por otra compra al mismo tiempo, se reintenta        
        private static Verificador.Respuesta RegistrarCompra(PagoVista pago, List<LineaCarrito> lineas,
                                                             decimal total, out string numeroCompra)
        {
            Verificador.Respuesta respuesta = null;
            numeroCompra = null;

            for (int intento = 1; intento <= 5; intento++)
            {
                // intenta con el numero que devuelve MYSQL si falla intenta con el que sigue .
                numeroCompra = intento == 1
                    ? SiguienteNumeroCompra()
                    : (long.Parse(numeroCompra, CultureInfo.InvariantCulture) + 1).ToString(CultureInfo.InvariantCulture);
                respuesta = EnviarCompra(numeroCompra, pago, lineas, total);

                bool numeroRepetido = respuesta != null && !respuesta.Resultado
                                      && (respuesta.Mensaje ?? "").Contains("Número de compra");
                if (!numeroRepetido)
                    break;
            }
            return respuesta;
        }

        private static string SiguienteNumeroCompra()
        {
            var cliente = new Consultas.ServicioConsultasVerificadorSoapClient();
            try
            {
                string numero = cliente.SiguienteNumeroCompra();
                cliente.Close();
                return numero;
            }
            catch
            {
                cliente.Abort();
                throw;
            }
        }

        // WS_VERIFICADOR2: todos los datos viajan cifrados con AES
        private static Verificador.Respuesta EnviarCompra(string numeroCompra, PagoVista pago,
                                                          List<LineaCarrito> lineas, decimal total)
        {
            Verificador.ProductoCompra[] productos = lineas
                .Select(l => new Verificador.ProductoCompra
                {
                    CodigoProducto = CifradoAes.Cifrar(l.NoProducto),
                    Cantidad = CifradoAes.Cifrar(l.Cantidad.ToString(CultureInfo.InvariantCulture))
                })
                .ToArray();

            var cliente = new Verificador.ServicioVerificadorSoapClient();
            try
            {
                Verificador.Respuesta respuesta = cliente.RegistrarCompraCliente(
                    CifradoAes.Cifrar(numeroCompra),
                    CifradoAes.Cifrar(SesionWeb.Id),
                    CifradoAes.Cifrar(Textos.HoyServicio()),
                    CifradoAes.Cifrar(Textos.MontoServicio(total)),
                    CifradoAes.Cifrar(pago.NumeroTarjeta),
                    CifradoAes.Cifrar(pago.FechaVencimiento),
                    CifradoAes.Cifrar(pago.CodigoVerificacion),
                    productos);
                cliente.Close();
                return respuesta;
            }
            catch
            {
                cliente.Abort();
                throw;
            }
        }

        // ---------- Auxiliares ----------

        // "Error al realizar el proceso + detalle" y vuelve a la acción indicada
        private ActionResult Volver(string accion, string detalle)
        {
            TempData["Error"] = Textos.ErrorProceso(detalle);
            return RedirectToAction(accion);
        }

        private static bool LeerCantidad(string texto, out int cantidad)
        {
            return int.TryParse((texto ?? "").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out cantidad)
                   && cantidad > 0;
        }

        // Producto actual del almacén; null con el error si no existe o el servicio no responde
        private static Almacen.ProductoDto ConsultarProducto(string noProducto, out string error)
        {
            error = null;
            var cliente = new Almacen.ServicioConsultasAlmacenSoapClient();
            try
            {
                Almacen.ProductoDto producto = cliente.ObtenerProducto((noProducto ?? "").Trim());
                cliente.Close();
                if (producto == null)
                    error = MsgProductoNoExiste;
                return producto;
            }
            catch (FaultException ex)
            {
                cliente.Abort();
                error = ex.Message;
                return null;
            }
            catch (Exception)
            {
                cliente.Abort();
                error = Textos.MsgSinConexion;
                return null;
            }
        }

        private static int Disponible(Almacen.ProductoDto producto)
        {
            int cantidad;
            return int.TryParse(producto.Cantidad, NumberStyles.None, CultureInfo.InvariantCulture, out cantidad)
                ? cantidad
                : 0;
        }

        private static decimal Precio(Almacen.ProductoDto producto)
        {
            return Textos.LeerMonto(producto.Precio) ?? 0m;
        }
    }
}