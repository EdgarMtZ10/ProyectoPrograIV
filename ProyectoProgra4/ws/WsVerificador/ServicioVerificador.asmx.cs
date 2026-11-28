using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Web.Services;

namespace WsVerificador
{
    [WebService(Namespace = "http://novaonline.cr/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    public class ServicioVerificador : WebService
    {
        private const string MsgExitoso = "Exitoso";
        private const string PrefijoCliente = "Problemas al incluir la información. ";
        private const string PrefijoCompra = "Problemas al registrar la compra. ";
        // Separador entre errores
        public const string SeparadorErrores = " | ";
        private const string Oculto = "[oculto]";

        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        // Nombres que ve el usuario para cada campo que devuelve el verificador
        private static readonly Dictionary<string, string> NombresCampo = new Dictionary<string, string>
        {
            { "numero_compra", "Número de compra" },
            { "id_cliente", "Identificación del cliente" },
            { "fecha_compra", "Fecha de compra" },
            { "total_compra", "Total de compra" },
            { "num_tarjeta", "Número de tarjeta" },
            { "fecha_vencimiento", "Fecha de vencimiento" },
            { "codigo_verificacion", "Código de verificación" },
            { "productos", "Productos" },
            { "codigo_producto", "código de producto" },
            { "cantidad", "cantidad" },
            { "identificacion", "Identificación" },
            { "pais", "País" },
            { "nombre", "Nombre" },
            { "primer_apellido", "Primer apellido" },
            { "segundo_apellido", "Segundo apellido" },
            { "correo", "Correo electrónico" },
            { "telefono", "Teléfono" },
            { "direccion", "Dirección" },
            { "transaccion", "Tipo de transacción" },
            { "almacen", "Almacén" },
            { "verificador", "Verificador" },
            { "trama", "Trama" }
        };

        [WebMethod]
        public string Ping()
        {
            return "WsVerificador activo";
        }

        // WS_VERIFICADOR1: mantenimiento de clientes
        [WebMethod]
        public Respuesta MantenimientoCliente(string identificacion, string siglasPais, string nombre,
                                              string primerApellido, string segundoApellido, string correo,
                                              string telefono, string direccion, string tipoTransaccion)
        {
            var solicitud = new Dictionary<string, object>
            {
                { "identificacion", identificacion }, { "siglasPais", siglasPais }, { "nombre", nombre },
                { "primerApellido", primerApellido }, { "segundoApellido", segundoApellido }, { "correo", correo },
                { "telefono", telefono }, { "direccion", direccion }, { "tipoTransaccion", tipoTransaccion }
            };

            Respuesta respuesta = Ejecutar(PrefijoCliente, () =>
            {
                //mismo JSON que arma FrmCliente del simulador
                string transaccion = (tipoTransaccion ?? "").Trim().ToLower();

                return "{"
                    + "\"identificacion\": \"" + Esc(identificacion) + "\","
                    + "\"pais\": \"" + Esc(siglasPais) + "\","
                    + "\"nombre\": \"" + Esc(nombre) + "\","
                    + "\"primer_apellido\": \"" + Esc(primerApellido) + "\","
                    + "\"segundo_apellido\": \"" + Esc(segundoApellido) + "\","
                    + "\"correo\": \"" + Esc(correo) + "\","
                    + "\"telefono\": \"" + Esc(telefono) + "\","
                    + "\"direccion\": \"" + Esc(direccion) + "\","
                    + "\"transaccion\": \"" + Esc(transaccion) + "\""
                    + "}";
            }, TraducirCliente);

            Bitacora.Registrar("MantenimientoCliente", solicitud, respuesta);
            return respuesta;
        }

        // WS_VERIFICADOR2: registro de una compra y su pago.

        [WebMethod]
        public Respuesta RegistrarCompraCliente(string numeroCompra, string idCliente, string fechaCompra,
                                                string totalCompra, string numeroTarjeta, string fechaVencimiento,
                                                string codigoVerificacion, List<ProductoCompra> listaProductos)
        {
            // Los datos de la tarjeta nunca se escriben en la bitácora
            var solicitud = new Dictionary<string, object>
            {
                { "numeroCompra", numeroCompra }, { "idCliente", idCliente }, { "fechaCompra", fechaCompra },
                { "totalCompra", totalCompra }, { "numeroTarjeta", Oculto }, { "fechaVencimiento", Oculto },
                { "codigoVerificacion", Oculto }, { "lineasProductos", listaProductos == null ? 0 : listaProductos.Count }
            };

            Respuesta respuesta = Ejecutar(PrefijoCompra, () =>
            {
                // Se revisan TODOS los campos y se informa cada uno que falle
                var errores = new List<string>();

                //se descifran los datos generales
                string compra = Descifrar(numeroCompra, "Número de compra", errores);
                string cliente = Descifrar(idCliente, "Identificación del cliente", errores);
                string fecha = Descifrar(fechaCompra, "Fecha de compra", errores);
                string total = Descifrar(totalCompra, "Total de compra", errores);
                if (total != null) total = total.Replace(',', '.');

                //los datos de la tarjeta solo se revisa el cifrado
                string tarjeta = ValidarCifrado(numeroTarjeta, "Número de tarjeta", errores);
                string vencimiento = ValidarCifrado(fechaVencimiento, "Fecha de vencimiento", errores);
                string codigo = ValidarCifrado(codigoVerificacion, "Código de verificación", errores);

                string productos = ArmarProductosJson(listaProductos, errores);

                if (errores.Count > 0)
                    throw new FormatException(string.Join(SeparadorErrores, errores));

                //mismo JSON que arma FrmCompraVerificador del simulador
                return "{"
                    + "\"transaccion\": \"compra\","
                    + "\"numero_compra\": \"" + Esc(compra) + "\","
                    + "\"id_cliente\": \"" + Esc(cliente) + "\","
                    + "\"fecha_compra\": \"" + Esc(fecha) + "\","
                    + "\"total_compra\": \"" + Esc(total) + "\","
                    + "\"num_tarjeta\": \"" + Esc(tarjeta) + "\","
                    + "\"fecha_vencimiento\": \"" + Esc(vencimiento) + "\","
                    + "\"codigo_verificacion\": \"" + Esc(codigo) + "\","
                    + "\"productos\": " + productos
                    + "}";
            }, TraducirCompra);

            Bitacora.Registrar("RegistrarCompraCliente", solicitud, respuesta);
            return respuesta;
        }

        // Arma la lista de productos en JSON; los errores se anotan con el número de línea
        private static string ArmarProductosJson(List<ProductoCompra> listaProductos, List<string> errores)
        {
            if (listaProductos == null || listaProductos.Count == 0)
            {
                errores.Add("Productos: debe indicar al menos un producto.");
                return "[]";
            }

            StringBuilder sb = new StringBuilder("[");
            int linea = 0;

            foreach (ProductoCompra producto in listaProductos)
            {
                linea++;
                if (producto == null)
                {
                    errores.Add("Producto línea " + linea + ": la línea viene vacía.");
                    continue;
                }

                string codigo = Descifrar(producto.CodigoProducto, "Producto línea " + linea + " - código de producto", errores);
                string cantidad = Descifrar(producto.Cantidad, "Producto línea " + linea + " - cantidad", errores);

                if (sb.Length > 1) sb.Append(",");
                sb.Append("{\"codigo_producto\": \"" + Esc(codigo) + "\", \"cantidad\": \"" + Esc(cantidad) + "\"}");
            }

            sb.Append("]");
            return sb.ToString();
        }

        // Arma el JSON, lo envía al Verificador y traduce la respuesta a Resultado y Mensaje

        private Respuesta Ejecutar(string prefijoError, Func<string> armarJson, Func<string, string> traducirError)
        {
            Respuesta respuesta = new Respuesta();
            try
            {
                string respuestaVerificador = ClienteSocket.EnviarJson(armarJson());
                Dictionary<string, object> datos = LeerRespuesta(respuestaVerificador);
                string status = datos != null && datos.ContainsKey("status") ? Convert.ToString(datos["status"]) : null;

                if (status == "OK")
                {
                    respuesta.Resultado = true;
                    respuesta.Mensaje = MsgExitoso;
                }
                else if (status == null)
                {
                    respuesta.Resultado = false;
                    respuesta.Mensaje = prefijoError + "Respuesta inesperada del verificador.";
                }
                else
                {
                    // Si el verificador indica los campos que fallaron se muestran uno por uno;
                    
                    string detalle = ErroresPorCampo(datos);
                    respuesta.Resultado = false;
                    respuesta.Mensaje = prefijoError + (detalle ?? traducirError(status));
                }
            }
            catch (Exception ex)
            {
                respuesta.Resultado = false;
                respuesta.Mensaje = prefijoError + ex.Message;
            }
            return respuesta;
        }


        private static string Esc(string s)
        {
            return (s ?? "").Trim().Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        //convierte la respuesta JSON del verificador en diccionario, null si no es JSON
        private static Dictionary<string, object> LeerRespuesta(string respuestaJson)
        {
            try
            {
                return Json.Deserialize<Dictionary<string, object>>(respuestaJson ?? "");
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        //arma "Campo: detalle | Campo: detalle" con la lista "errores" que manda el verificador
        private static string ErroresPorCampo(Dictionary<string, object> datos)
        {
            object lista;
            if (!datos.TryGetValue("errores", out lista) || !(lista is IEnumerable))
                return null;

            var mensajes = new List<string>();
            foreach (object item in (IEnumerable)lista)
            {
                var error = item as Dictionary<string, object>;
                if (error == null) continue;
                string campo = error.ContainsKey("campo") ? Convert.ToString(error["campo"]) : "";
                string detalle = error.ContainsKey("detalle") ? Convert.ToString(error["detalle"]) : "";
                mensajes.Add(NombreCampo(campo) + ": " + detalle);
            }
            return mensajes.Count > 0 ? string.Join(SeparadorErrores, mensajes) : null;
        }

        //"productos[2].cantidad" -> "Producto línea 2 - cantidad"; "correo" - "Correo electrónico"
        private static string NombreCampo(string campo)
        {
            Match linea = Regex.Match(campo ?? "", @"^productos\[(\d+)\](?:\.(\w+))?$");
            if (linea.Success)
            {
                string texto = "Producto línea " + linea.Groups[1].Value;
                if (linea.Groups[2].Success)
                    texto += " - " + NombreSimple(linea.Groups[2].Value);
                return texto;
            }
            return NombreSimple(campo);
        }

        private static string NombreSimple(string campo)
        {
            string nombre;
            return NombresCampo.TryGetValue(campo ?? "", out nombre) ? nombre : campo;
        }

        //descifra un dato recibido; si falta o no viene cifrado se anota el error y devuelve null
        private static string Descifrar(string valorCifrado, string nombre, List<string> errores)
        {
            if (string.IsNullOrWhiteSpace(valorCifrado))
            {
                errores.Add(nombre + ": es obligatorio.");
                return null;
            }
            try
            {
                return CifradoAes.Descifrar(valorCifrado.Trim()).Trim();
            }
            catch (Exception ex) when (ex is FormatException || ex is CryptographicException || ex is ArgumentException)
            {
                errores.Add(nombre + ": no viene cifrado correctamente.");
                return null;
            }
        }

        //revisa que el dato se pueda descifrar, pero devuelve el valor cifrado original
        private static string ValidarCifrado(string valorCifrado, string nombre, List<string> errores)
        {
            return Descifrar(valorCifrado, nombre, errores) == null ? null : valorCifrado.Trim();
        }

        //textos de error de VERIFICADOR2 (solo si el verificador no manda la lista de errores)
        private static string TraducirCompra(string status)
        {
            switch (status)
            {
                case "1":
                    return "Los datos de la compra no son válidos (revise número de compra, cliente, fecha del día, total, tarjeta, productos y cantidades).";
                case "2":
                    return "El almacén rechazó la compra (verifique que los productos existan y tengan suficiente inventario).";
                default:
                    return "Respuesta desconocida del verificador (status " + status + ").";
            }
        }

        //textos de error de VERIFICADOR1 
        private static string TraducirCliente(string status)
        {
            if (status.StartsWith("Error: cliente", StringComparison.OrdinalIgnoreCase))
                return "No se puede borrar: el cliente tiene compras registradas.";

            switch (status)
            {
                case "1":
                    return "Los datos del cliente no son válidos (revise identificación, país, nombre, correo, teléfono o dirección).";
                case "2":
                    return "Ya existe un cliente con esa identificación.";
                case "3":
                    return "No existe ningún cliente con esa identificación.";
                case "4":
                    return "Ocurrió un error no controlado al procesar la solicitud.";
                default:
                    return "Respuesta desconocida del verificador (status " + status + ").";
            }
        }
    }
}