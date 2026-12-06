using System;
using System.Web.Mvc;
using WebCliente.WsAutenticacionRef;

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

        // CLIENTE3.1: valida las credenciales contra WsAutenticacion 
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

            RespuestaLogin respuesta;
            try
            {
                respuesta = Autenticar(usuario.Trim(), contrasena);
            }
            catch (Exception)
            {
                // El servicio no respondió
                ViewBag.Error = Textos.ErrorProceso(Textos.MsgSinConexion);
                return View();
            }

            if (respuesta == null || !respuesta.Resultado || string.IsNullOrWhiteSpace(respuesta.Id))
            {
                ViewBag.Error = Textos.MsgCredencialesIncorrectas;
                return View();
            }

            // Login exitoso: se guarda el cliente y se conserva el carrito
            SesionWeb.Iniciar(respuesta.Id, usuario, respuesta.Correo, SesionWeb.TipoCliente);
            return VolverA(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Salir()
        {
            SesionWeb.Cerrar();
            return RedirectToAction("Index", "Tienda");
        }

        // Usuario y contraseña viajan cifrados con AES
        private static RespuestaLogin Autenticar(string usuario, string contrasena)
        {
            var cliente = new ServicioAutenticacionSoapClient();
            try
            {
                RespuestaLogin respuesta = cliente.Autenticar(
                    CifradoAes.Cifrar(usuario),
                    CifradoAes.Cifrar(contrasena),
                    SesionWeb.TipoCliente);

                cliente.Close();
                return respuesta;
            }
            catch
            {
                cliente.Abort();   
                throw;
            }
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