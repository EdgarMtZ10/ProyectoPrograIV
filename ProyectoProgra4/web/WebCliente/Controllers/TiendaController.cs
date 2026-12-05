using System;
using System.Globalization;
using System.ServiceModel;
using System.Web.Mvc;
using Almacen = WebCliente.WsConsultasAlmacenRef;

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
            return View(SesionWeb.Carrito);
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

        // Producto actual del almacén, null con el error si no existe o el servicio no responde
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