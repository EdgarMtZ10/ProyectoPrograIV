
using System;
using System.Linq;
using System.Web.Mvc;
using WebAdmin.Helpers;
using WebAdmin.Models;
using WebAdmin.WsAutenticacionRef;
using WebAdmin.WsConsultasUsuariosRef;

namespace WebAdmin.Controllers
{
    public class UsuariosController : Controller
    {
        // ADM5 - Listar y buscar usuarios
        [HttpGet]
        public ActionResult Index(string filtro = "")
        {

            try
            {
                using (var cliente = new ServicioConsultasUsuariosSoapClient())
                {
                    var usuarios = cliente.ListarUsuarios(filtro ?? "");

                    ViewBag.Filtro = filtro;

                    return View(usuarios ?? new UsuarioDto[0]);
                }
            }
            catch (Exception)
            {
                ViewBag.Error = "No se pudo conectar con el servicio de consultas de usuarios.";
                ViewBag.Filtro = filtro;

                return View(new UsuarioDto[0]);
            }
        }

        // ADM5 - Mostrar formulario de registro
        [HttpGet]
        public ActionResult Crear()
        {
            return View(new WebAdmin.Models.CrearUsuarioViewModel());
        }


        // ADM5 - Registrar nuevo administrador
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Crear(CrearUsuarioViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            try
            {
                string contrasenaGenerada = GeneradorContrasenas.Generar();

                string usuarioCifrado = CifradoAes.Cifrar(modelo.Usuario);
                string contrasenaCifrada = CifradoAes.Cifrar(contrasenaGenerada);

                using (var cliente = new ServicioAutenticacionSoapClient())
                {
                    var respuesta = cliente.CrearUsuario(
                        modelo.Identificacion,
                        modelo.Nombre,
                        modelo.PrimerApellido,
                        modelo.SegundoApellido,
                        modelo.Correo,
                        usuarioCifrado,
                        contrasenaCifrada,
                        "1",
                        "1"
                    );


                    if (respuesta != null && respuesta.Resultado)
                    {
                        try
                        {
                            CorreoUsuarios.EnviarContrasena(
                                modelo.Correo,
                                modelo.Usuario,
                                contrasenaGenerada
                            );

                            TempData["Exito"] =
                                "¡Proceso finalizado de forma exitosa!";
                        }
                        catch (Exception)
                        {
                            TempData["Exito"] =
                                "¡Proceso finalizado de forma exitosa!";

                            TempData["Aviso"] =
                                "El usuario fue registrado, pero no se pudo enviar " +
                                "la contraseña al correo electrónico.";
                        }

                        return RedirectToAction("Index");
                    }


                    ModelState.AddModelError(
                        "",
                        respuesta != null
                            ? respuesta.Mensaje
                            : "Error al registrar el usuario."
                    );
                }
            }
            catch (Exception)
            {
                ModelState.AddModelError(
                    "",
                    "No se pudo conectar con el servicio de autenticación."
                );
            }

            return View(modelo);
        }//fin metodo crear


        // ADM5 - Mostrar formulario de modificación
        [HttpGet]
        public ActionResult Editar(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return RedirectToAction("Index");
            }

            try
            {
                using (var cliente = new ServicioConsultasUsuariosSoapClient())
                {
                    var usuario = cliente.ObtenerUsuario(id);

                    if (usuario == null)
                    {
                        TempData["Aviso"] = "No se encontró el usuario solicitado.";
                        return RedirectToAction("Index");
                    }

                    var modelo = new EditarUsuarioViewModel
                    {
                        Identificacion = usuario.Identificacion,
                        Nombre = usuario.Nombre,
                        PrimerApellido = usuario.PrimerApellido,
                        SegundoApellido = usuario.SegundoApellido,
                        Correo = usuario.Correo,
                        Usuario = CifradoAes.Descifrar(usuario.Usuario)
                    };

                    return View(modelo);
                }
            }
            catch (Exception)
            {
                TempData["Aviso"] =
                    "No se pudieron cargar los datos del usuario.";

                return RedirectToAction("Index");
            }
        }//fin del metodo editar
        // ADM5 - Guardar modificación del usuario
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Editar(string id, EditarUsuarioViewModel modelo)
        {

            if (string.IsNullOrWhiteSpace(id) ||
                !string.Equals(id, modelo.Identificacion, StringComparison.Ordinal))
            {
                ModelState.AddModelError(
                    "",
                    "La identificación del usuario no coincide con la solicitud."
                );

                return View(modelo);
            }


            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            try
            {
                using (var consultas = new ServicioConsultasUsuariosSoapClient())
                {
                    var usuarioActual = consultas.ObtenerUsuario(modelo.Identificacion);

                    if (usuarioActual == null)
                    {
                        ModelState.AddModelError("", "El usuario no existe.");
                        return View(modelo);
                    }


                }
                string usuarioCifrado = CifradoAes.Cifrar(modelo.Usuario);

                using (var cliente = new ServicioAutenticacionSoapClient())
                {
                    var respuesta = cliente.ModificarUsuario(
                        modelo.Identificacion,
                        modelo.Nombre,
                        modelo.PrimerApellido,
                        modelo.SegundoApellido,
                        modelo.Correo,
                        usuarioCifrado,
                        null
                    );

                    if (respuesta != null && respuesta.Resultado)
                    {
                        TempData["Exito"] =
                            "¡Modificación finalizada de forma exitosa!";

                        return RedirectToAction("Index");
                    }

                    ModelState.AddModelError(
                        "",
                        respuesta != null
                            ? respuesta.Mensaje
                            : "Error al modificar el usuario."
                    );
                }
            }
            catch (Exception)
            {
                ModelState.AddModelError(
                    "",
                    "No se pudo completar la modificación del usuario."
                );
            }

            return View(modelo);
        }

        // ADM5 - Inactivar usuario
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Inactivar(string identificacion)
        {
            if (string.IsNullOrWhiteSpace(identificacion))
            {
                TempData["Aviso"] = "La identificación es obligatoria.";
                return RedirectToAction("Index");
            }

            // Evitar que el administrador inactive su propia cuenta.
            if (identificacion == SesionWeb.Id)
            {
                TempData["Aviso"] =
                    "No puede inactivar su propia cuenta.";
                return RedirectToAction("Index");
            }

            try
            {
                using (var consultas = new ServicioConsultasUsuariosSoapClient())
                {
                    var usuario = consultas.ObtenerUsuario(identificacion);

                    if (usuario == null)
                    {
                        TempData["Aviso"] = "El usuario no existe.";
                        return RedirectToAction("Index");
                    }

                    if (usuario.Estado != "1")
                    {
                        TempData["Aviso"] = "El usuario ya está inactivo.";
                        return RedirectToAction("Index");
                    }
                }

                using (var cliente = new ServicioAutenticacionSoapClient())
                {
                    var respuesta = cliente.CambiarEstadoUsuario(
                        identificacion,
                        "2"
                    );

                    if (respuesta != null && respuesta.Resultado)
                    {
                        TempData["Exito"] =
                            "¡Proceso finalizado de forma exitosa!";
                    }
                    else
                    {
                        TempData["Aviso"] = respuesta != null
                            ? respuesta.Mensaje
                            : "No se pudo inactivar el usuario.";
                    }
                }
            }
            catch (Exception)
            {
                TempData["Aviso"] =
                    "No se pudo conectar con los servicios de usuarios.";
            }

            return RedirectToAction("Index");
        }//fin del metodo innactivar

        // ADM5 - Reactivar usuario
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Activar(string identificacion)
        {
            if (string.IsNullOrWhiteSpace(identificacion))
            {
                TempData["Aviso"] = "La identificación es obligatoria.";
                return RedirectToAction("Index");
            }

            try
            {
                using (var consultas = new ServicioConsultasUsuariosSoapClient())
                {
                    var usuario = consultas.ObtenerUsuario(identificacion);

                    if (usuario == null)
                    {
                        TempData["Aviso"] = "El usuario no existe.";
                        return RedirectToAction("Index");
                    }

                    if (usuario.Estado == "1")
                    {
                        TempData["Aviso"] = "El usuario ya está activo.";
                        return RedirectToAction("Index");
                    }

                    if (usuario.Estado != "2")
                    {
                        TempData["Aviso"] = "El estado del usuario no es válido.";
                        return RedirectToAction("Index");
                    }
                }

                using (var cliente = new ServicioAutenticacionSoapClient())
                {
                    var respuesta = cliente.CambiarEstadoUsuario(
                        identificacion,
                        "1"
                    );

                    if (respuesta != null && respuesta.Resultado)
                    {
                        TempData["Exito"] =
                            "¡Proceso finalizado de forma exitosa!";
                    }
                    else
                    {
                        TempData["Aviso"] = respuesta != null
                            ? respuesta.Mensaje
                            : "No se pudo activar el usuario.";
                    }
                }
            }
            catch (Exception)
            {
                TempData["Aviso"] =
                    "No se pudo conectar con los servicios de usuarios.";
            }

            return RedirectToAction("Index");
        }



    }
}
