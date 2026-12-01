using System.Web.Mvc;

namespace WebCliente.Controllers
{
    // CLIENTE1: catálogo de productos, carrito de compras y pago.
    // página de inicio del sitio (RouteConfig).
    public class TiendaController : Controller
    {
        // GET: /Tienda  (y también /)
        public ActionResult Index()
        {
            return View();
        }

        // GET: /Tienda/Carrito  — exige sesión de cliente 
        // PROVISIONAL
        [RequiereCliente]
        public ActionResult Carrito()
        {
            return View(SesionWeb.Carrito);
        }
    }
}