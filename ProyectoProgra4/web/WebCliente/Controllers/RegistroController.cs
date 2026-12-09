using System;
using System.Web.Mvc;
using WebCliente.Models;
using WebCliente.WsAutenticacionRef;
using WebCliente.WsConsultasUsuariosRef;

namespace WebCliente.Controllers
{
    // CLIENTE2 - Registro y modificación de clientes.
    // El menú y el login de WebCliente apuntan a Registro/Index.
    public class RegistroController : Controller
    {
        private const string EstadoActivo = "1";

        // ---------- Registro ----------

        // GET: Registro/Index
        // Sin sesión muestra el registro; con sesión de cliente pasa a la edición.
        [HttpGet]
        public ActionResult Index()
        {
            if (SesionWeb.HayCliente)
                return RedirectToAction("Editar");

            return View(new RegistroClienteViewModel());
        }

        // POST: Registro/Index
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Index(RegistroClienteViewModel modelo)
        {
            if (SesionWeb.HayCliente)
                return RedirectToAction("Editar");

            if (!ModelState.IsValid)
                return View(modelo);
            modelo.Nombre = modelo.Nombre.Trim();
            modelo.PrimerApellido = modelo.PrimerApellido.Trim();
            modelo.SegundoApellido = modelo.SegundoApellido.Trim();
            try
            {
                var servicio = new ServicioAutenticacionSoapClient();

                // Usuario y contraseña viajan cifrados.
                // Estado 1 (activo) y tipo 2 (cliente) van fijos y no los ve el usuario.
                var respuesta = servicio.CrearUsuario(
                    modelo.Identificacion,
                    modelo.Nombre,
                    modelo.PrimerApellido,
                    modelo.SegundoApellido,
                    modelo.Correo,
                    CifradoAes.Cifrar(modelo.Usuario),
                    CifradoAes.Cifrar(modelo.Contrasena),
                    EstadoActivo,
                    SesionWeb.TipoCliente);

                if (respuesta != null && respuesta.Resultado)
                {
                    TempData["Exito"] = Textos.MsgRegistroExitoso;
                    return RedirectToAction("Index", "Tienda"); // Regresa a CLIENTE1
                }

                ModelState.AddModelError("",
                    Textos.ErrorProceso(respuesta != null ? respuesta.Mensaje : ""));
            }
            catch (Exception)
            {
                ModelState.AddModelError("", Textos.MsgSinConexion);
            }

            return View(modelo);
        }

        // ---------- Modificación ----------

        // GET: Registro/Editar
        // Solo con sesión de cliente; los datos se buscan con SesionWeb.Id.
        [HttpGet]
        [RequiereCliente]
        public ActionResult Editar()
        {
            try
            {
                var consultas = new ServicioConsultasUsuariosSoapClient();
                var cliente = consultas.ObtenerUsuario(SesionWeb.Id);

                if (cliente == null || cliente.Tipo != SesionWeb.TipoCliente)
                {
                    TempData["Error"] = Textos.ErrorProceso("No se encontraron los datos del cliente.");
                    return RedirectToAction("Index", "Tienda");
                }

                var modelo = new EditarClienteViewModel
                {
                    Identificacion = cliente.Identificacion,
                    Nombre = cliente.Nombre,
                    PrimerApellido = cliente.PrimerApellido,
                    SegundoApellido = cliente.SegundoApellido,
                    Correo = cliente.Correo,
                    // UsuarioDto.Usuario viaja cifrado: se descifra para mostrarlo.
                    Usuario = CifradoAes.Descifrar(cliente.Usuario)
                    // La contraseña nunca se consulta ni se muestra.
                };

                return View(modelo);
            }
            catch (Exception)
            {
                TempData["Error"] = Textos.MsgSinConexion;
                return RedirectToAction("Index", "Tienda");
            }
        }

        // POST: Registro/Editar
        [HttpPost]
        [RequiereCliente]
        [ValidateAntiForgeryToken]
        public ActionResult Editar(EditarClienteViewModel modelo)
        {
            if (modelo == null)
                return RedirectToAction("Editar");

            // La identificación siempre sale de la sesión, nunca del formulario.
            modelo.Identificacion = SesionWeb.Id;
            ModelState.Remove("Identificacion");

            if (!ModelState.IsValid)
                return View(modelo);
            modelo.Nombre = modelo.Nombre.Trim();
            modelo.PrimerApellido = modelo.PrimerApellido.Trim();
            modelo.SegundoApellido = modelo.SegundoApellido.Trim();
            try
            {
                var consultas = new ServicioConsultasUsuariosSoapClient();
                var clienteActual = consultas.ObtenerUsuario(SesionWeb.Id);

                if (clienteActual == null ||
                    clienteActual.Tipo != SesionWeb.TipoCliente ||
                    clienteActual.Estado != EstadoActivo)
                {
                    TempData["Error"] = Textos.ErrorProceso("El cliente no está activo.");
                    return RedirectToAction("Index", "Tienda");
                }

                // Contraseña vacía = null: ModificarUsuario conserva la actual.
                // Nunca se envía "" porque el servicio rechazaría toda la modificación.
                string contrasenaCifrada = string.IsNullOrEmpty(modelo.NuevaContrasena)
                    ? null
                    : CifradoAes.Cifrar(modelo.NuevaContrasena);

                var servicio = new ServicioAutenticacionSoapClient();

                var respuesta = servicio.ModificarUsuario(
                    SesionWeb.Id,
                    modelo.Nombre,
                    modelo.PrimerApellido,
                    modelo.SegundoApellido,
                    modelo.Correo,
                    CifradoAes.Cifrar(modelo.Usuario),
                    contrasenaCifrada);

                if (respuesta != null && respuesta.Resultado)
                {
                    // Actualiza el encabezado (usuario y correo); el carrito no se toca.
                    SesionWeb.Iniciar(SesionWeb.Id, modelo.Usuario, modelo.Correo, SesionWeb.TipoCliente);

                    TempData["Exito"] = Textos.MsgModificacionExitosa;
                    return RedirectToAction("Index", "Tienda"); // Regresa a CLIENTE1
                }

                ModelState.AddModelError("",
                    Textos.ErrorProceso(respuesta != null ? respuesta.Mensaje : ""));
            }
            catch (Exception)
            {
                ModelState.AddModelError("", Textos.MsgSinConexion);
            }

            return View(modelo);
        }
    }
}