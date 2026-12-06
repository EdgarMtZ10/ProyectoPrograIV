using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceModel;
using System.Web.Mvc;
using WebCliente.Models;
using WebCliente.WsConsultasVerificadorRef;
using Almacen = WebCliente.WsConsultasAlmacenRef;

namespace WebCliente.Controllers
{
    // CLIENTE4: pedidos realizados por el cliente. Exige sesión 
    [RequiereCliente]
    public class PedidosController : Controller
    {
        private const int LargoCodigoProducto = 10;
        private const string MsgPedidoNoEncontrado = "El pedido no existe.";
        private const string MsgSinNombres = "No se pudieron cargar los nombres de los productos.";

        // CLIENTE4.1: lista con filtro por número, fecha o total
        [HttpGet]
        public ActionResult Index(string filtro, string pagina)
        {
            ViewBag.Filtro = filtro;

            var cliente = new ServicioConsultasVerificadorSoapClient();
            try
            {
                // El filtro se convierte al formato del servicio
                PaginaPedidosDto resultado = cliente.ListarPedidos(SesionWeb.Id, Textos.FiltroServicio(filtro), pagina);
                cliente.Close();
                return View(resultado ?? PaginaVacia());
            }
            catch (FaultException ex)
            {
                cliente.Abort();
                TempData["Error"] = Textos.ErrorProceso(ex.Message);
                return View(PaginaVacia());
            }
            catch (Exception)
            {
                cliente.Abort();
                TempData["Error"] = Textos.ErrorProceso(Textos.MsgSinConexion);
                return View(PaginaVacia());
            }
        }

        // CLIENTE4.2: detalle de un pedido (solo si es del cliente en sesión)
        [HttpGet]
        public ActionResult Detalle(string id)
        {
            PedidoDetalleDto pedido;

            var cliente = new ServicioConsultasVerificadorSoapClient();
            try
            {
                pedido = cliente.ObtenerPedido(SesionWeb.Id, id);
                cliente.Close();
            }
            catch (FaultException ex)
            {
                cliente.Abort();
                TempData["Error"] = Textos.ErrorProceso(ex.Message);
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                cliente.Abort();
                TempData["Error"] = Textos.ErrorProceso(Textos.MsgSinConexion);
                return RedirectToAction("Index");
            }

            if (pedido == null)
            {
                TempData["Error"] = Textos.ErrorProceso(MsgPedidoNoEncontrado);
                return RedirectToAction("Index");
            }

            // Una sola llamada al almacén para todos los nombres
            Dictionary<string, string> nombres = NombresProductos();
            if (nombres == null)
                ViewBag.Aviso = MsgSinNombres;

            var vista = new DetallePedidoVista
            {
                NumeroCompra = pedido.NumeroCompra,
                Fecha = Textos.FechaVista(pedido.FechaCompra),
                Total = Textos.MontoVista(pedido.TotalCompra),
                Lineas = (pedido.Lineas ?? new LineaPedidoDto[0])
                    .Select(l => new LineaPedidoVista
                    {
                        Codigo = l.Codigo,
                        Nombre = BuscarNombre(nombres, l.Codigo),
                        Cantidad = l.Cantidad
                    })
                    .ToList()
            };

            return View(vista);
        }

        // ---------- Auxiliares ----------

        private static PaginaPedidosDto PaginaVacia()
        {
            return new PaginaPedidosDto
            {
                Pedidos = new PedidoDto[0],
                Pagina = "1",
                TotalPaginas = "0",
                TotalRegistros = "0"
            };
        }

        // Código -> nombre de todos los productos del almacén; null si el servicio no responde
        private static Dictionary<string, string> NombresProductos()
        {
            var cliente = new Almacen.ServicioConsultasAlmacenSoapClient();
            try
            {
                Almacen.ProductoDto[] productos = cliente.ListarProductos("");
                cliente.Close();

                var nombres = new Dictionary<string, string>();
                foreach (Almacen.ProductoDto producto in productos ?? new Almacen.ProductoDto[0])
                    nombres[NormalizarCodigo(producto.NoProducto)] = producto.Nombre;
                return nombres;
            }
            catch (Exception)
            {
                cliente.Abort();
                return null;
            }
        }

        private static string BuscarNombre(Dictionary<string, string> nombres, string codigo)
        {
            string nombre;
            if (nombres != null && nombres.TryGetValue(NormalizarCodigo(codigo), out nombre))
                return nombre;
            return "-";
        }

        // El almacén guarda el código con 10 dígitos- MySQL lo guarda como llegó
        private static string NormalizarCodigo(string codigo)
        {
            return (codigo ?? "").Trim().PadLeft(LargoCodigoProducto, '0');
        }
    }
}