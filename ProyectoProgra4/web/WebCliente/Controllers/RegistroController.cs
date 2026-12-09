using System;
using System.ServiceModel;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using WebCliente.Models;
using WebCliente.WsAutenticacionRef;
using WebCliente.WsConsultasUsuariosRef;
using Consultas = WebCliente.WsConsultasVerificadorRef;
using Verificador = WebCliente.WsVerificadorRef;

namespace WebCliente.Controllers
{
    // CLIENTE2 - Registro y modificación de clientes.
    // El menú y el login de WebCliente apuntan a Registro/Index.
    public class RegistroController : Controller
    {
        private const string EstadoActivo = "1";
        private const string TransaccionModificar = "modificar";
        private const int LargoDireccion = 150;

        // Mismas reglas que los datos de facturación de la primera compra (TiendaController)
        private static readonly Regex RxPais = new Regex(@"^[A-Z]{2}$");
        private static readonly Regex RxTelefono = new Regex(@"^(\+?506[ -]?)?[245678]\d{3}[ -]?\d{4}$");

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

                // País, teléfono y dirección viven en MySQL (solo si ya compró)
                string errorFacturacion;
                bool? tieneFacturacion = CargarFacturacion(modelo, out errorFacturacion);
                modelo.TieneFacturacion = tieneFacturacion == true;
                if (tieneFacturacion == null)
                    ViewBag.AvisoFacturacion = "No se pudieron cargar los datos de facturación: " + errorFacturacion;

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

            // Si ya compró, también se validan y guardan sus datos de facturación.
            // No se confía en el campo oculto: se vuelve a consultar MySQL.
            string errorConsulta;
            bool? tieneFacturacion = CargarFacturacion(null, out errorConsulta);
            if (tieneFacturacion == null)
                ModelState.AddModelError("", Textos.ErrorProceso(errorConsulta));
            else
            {
                modelo.TieneFacturacion = tieneFacturacion.Value;
                if (modelo.TieneFacturacion)
                    ValidarFacturacion(modelo);
            }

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

                    // Datos de facturación en MySQL (WS_VERIFICADOR1, transacción modificar)
                    if (modelo.TieneFacturacion)
                    {
                        string errorVerificador = ModificarFacturacion(modelo);
                        if (errorVerificador != null)
                        {
                            ModelState.AddModelError("", Textos.ErrorProceso(
                                "Se guardaron sus datos de usuario, pero no los de facturación. " + errorVerificador));
                            return View(modelo);
                        }
                    }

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

        // ---------- Datos de facturación (MySQL) ----------

        // true: el cliente ya está en MySQL (si modelo no es null, copia país, teléfono y dirección).
        // false: todavía no ha comprado. null: el servicio falló (el detalle va en error).
        private static bool? CargarFacturacion(EditarClienteViewModel modelo, out string error)
        {
            error = null;
            var consultas = new Consultas.ServicioConsultasVerificadorSoapClient();
            try
            {
                Consultas.ClienteDto datos = consultas.ObtenerCliente(SesionWeb.Id);
                consultas.Close();

                if (datos != null && modelo != null)
                {
                    modelo.Pais = datos.SiglasPais;
                    modelo.Telefono = datos.Telefono;
                    modelo.Direccion = datos.Direccion;
                }
                return datos != null;
            }
            catch (FaultException ex)
            {
                consultas.Abort();
                error = ex.Message;
                return null;
            }
            catch (Exception)
            {
                consultas.Abort();
                error = Textos.MsgSinConexion;
                return null;
            }
        }

        private void ValidarFacturacion(EditarClienteViewModel modelo)
        {
            modelo.Pais = (modelo.Pais ?? "").Trim().ToUpperInvariant();
            modelo.Telefono = (modelo.Telefono ?? "").Trim();
            modelo.Direccion = (modelo.Direccion ?? "").Trim();

            if (modelo.Pais.Length == 0)
                ModelState.AddModelError("Pais", Textos.CampoObligatorio("País"));
            else if (!RxPais.IsMatch(modelo.Pais))
                ModelState.AddModelError("Pais", "País: código de 2 letras (por ejemplo CR).");

            if (modelo.Telefono.Length == 0)
                ModelState.AddModelError("Telefono", Textos.CampoObligatorio("Teléfono"));
            else if (!RxTelefono.IsMatch(modelo.Telefono))
                ModelState.AddModelError("Telefono", "Teléfono: 8 dígitos y debe empezar con 2, 4, 5, 6, 7 u 8.");

            if (modelo.Direccion.Length == 0)
                ModelState.AddModelError("Direccion", Textos.CampoObligatorio("Dirección"));
            else if (modelo.Direccion.Length > LargoDireccion)
                ModelState.AddModelError("Direccion", "Dirección: máximo " + LargoDireccion + " caracteres.");
        }

        // Actualiza el cliente en MySQL con los datos nuevos. null = todo bien; si no, el mensaje de error.
        private static string ModificarFacturacion(EditarClienteViewModel modelo)
        {
            var verificador = new Verificador.ServicioVerificadorSoapClient();
            try
            {
                Verificador.Respuesta respuesta = verificador.MantenimientoCliente(
                    SesionWeb.Id, modelo.Pais, modelo.Nombre, modelo.PrimerApellido, modelo.SegundoApellido,
                    modelo.Correo, modelo.Telefono, modelo.Direccion, TransaccionModificar);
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
    }
}