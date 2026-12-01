using System.Web.Mvc;

namespace WebCliente.Controllers
{
    // CLIENTE3: ingreso del cliente al sitio de compras y salida.
    public class LoginController : Controller
    {
        
        [HttpGet]
        public ActionResult Index(string returnUrl)
        {
            if (SesionWeb.HayCliente)
                return VolverA(returnUrl);

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(string usuario, string contrasena, string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            ViewBag.Usuario = usuario;

            // Validación en el servidor
            if (string.IsNullOrWhiteSpace(usuario))
                ModelState.AddModelError("usuario", Textos.CampoObligatorio("Usuario"));
            if (string.IsNullOrWhiteSpace(contrasena))
                ModelState.AddModelError("contrasena", Textos.CampoObligatorio("Contraseña"));
            if (!ModelState.IsValid)
                return View();

            
            ViewBag.Error = Textos.MsgCredencialesIncorrectas;
            return View();
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Salir()
        {
            SesionWeb.Cerrar();
            return RedirectToAction("Index", "Tienda");
        }

        // CLIENTE3.2: vuelve a la pantalla que pidió el login
        private ActionResult VolverA(string returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Tienda");
        }
    }
}