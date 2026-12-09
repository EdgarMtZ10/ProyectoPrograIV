
using System;
using System.ServiceModel;
using System.Web.Mvc;
using WebAdmin.Helpers;
using WebAdmin.Models;
using WebAdmin.WsAutenticacionRef;

namespace WebAdmin.Controllers
{
    public class LoginController : Controller
    {
        // ADM1 - Mostrar formulario de inicio de sesión.
        [AllowAnonymous]
        [HttpGet]
        public ActionResult Index(string returnUrl)
        {
            if (SesionWeb.EsAdministrador)
            {
                return RedirectToAction("Index", "Productos");
            }

            ViewBag.ReturnUrl = returnUrl;

            return View(new LoginViewModel());
        }

        // ADM1 - Autenticar administrador.
        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(LoginViewModel modelo, string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            ServicioAutenticacionSoapClient cliente = null;

            try
            {
                // Cifrar credenciales antes de enviarlas al servicio.
                string usuarioCifrado =
                    CifradoAes.Cifrar(modelo.Usuario.Trim());

                string contrasenaCifrada =
                    CifradoAes.Cifrar(modelo.Contrasena);

                // Crear cliente SOAP.
                cliente = new ServicioAutenticacionSoapClient();

                // Tipo 1 = Administrador.
                RespuestaLogin resultado = cliente.Autenticar(
                    usuarioCifrado,
                    contrasenaCifrada,
                    "1"
                );

                // Comprobar que el usuario sea válido.
                if (resultado == null ||
                    !resultado.Resultado ||
                    string.IsNullOrWhiteSpace(resultado.Id))
                {
                    ModelState.AddModelError(
                        "",
                        "Usuario y/o contraseña incorrectos"
                    );

                    return View(modelo);
                }

                // Limpiar los datos de cualquier sesión anterior.
                Session.Clear();

                // Guardar sesión del administrador.
                SesionWeb.Id = resultado.Id;
                SesionWeb.Usuario = modelo.Usuario.Trim();
                SesionWeb.Correo = resultado.Correo;
                SesionWeb.Tipo = "1";

                // Regresar a la página solicitada, si es local.
                if (!string.IsNullOrWhiteSpace(returnUrl)
                    && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                // Enviar al administrador a la página principal.
                return RedirectToAction("Index", "Productos");
            }
            catch (Exception)
            {
                ModelState.AddModelError(
                    "",
                    "Error al realizar el proceso. " +
                    "No se pudo contactar el servicio de autenticación."
                );

                return View(modelo);
            }
            finally
            {
                // Cerrar correctamente la conexión SOAP.
                if (cliente != null)
                {
                    try
                    {
                        if (cliente.State == CommunicationState.Faulted)
                        {
                            cliente.Abort();
                        }
                        else
                        {
                            cliente.Close();
                        }
                    }
                    catch
                    {
                        cliente.Abort();
                    }
                }
            }
        }
       

        // ADM1 - Cerrar sesión.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CerrarSesion()
        {
            SesionWeb.CerrarSesion();

            return RedirectToAction("Index", "Login");
        }
    }
}
