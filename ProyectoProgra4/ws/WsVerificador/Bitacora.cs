using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Text;
using System.Web.Hosting;
using System.Web.Script.Serialization;

namespace WsVerificador
{
    // Bitácora del servicio
    
    public static class Bitacora
    {
        private static readonly object Candado = new object();
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        private static string Ruta()
        {
            string ruta = ConfigurationManager.AppSettings["RutaBitacora"];
            if (string.IsNullOrWhiteSpace(ruta)) ruta = "~/App_Data/bitacora_verificador.log";
            if (ruta.StartsWith("~")) ruta = HostingEnvironment.MapPath(ruta);
            return ruta;
        }

        public static void Registrar(string operacion, Dictionary<string, object> solicitud, Respuesta respuesta)
        {
            try
            {
                var resultado = new Dictionary<string, object>
                {
                    { "Resultado", respuesta != null && respuesta.Resultado ? "EXITOSO" : "ERROR" },
                    { "Mensaje", respuesta != null ? respuesta.Mensaje : "" }
                };

                string linea = "{\"fecha\":" + Json.Serialize(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
                             + ",\"operacion\":" + Json.Serialize(operacion)
                             + ",\"solicitud\":" + Json.Serialize(solicitud)
                             + ",\"respuesta\":" + Json.Serialize(resultado) + "}";

                string ruta = Ruta();
                string carpeta = Path.GetDirectoryName(ruta);
                if (!string.IsNullOrEmpty(carpeta)) Directory.CreateDirectory(carpeta);

                lock (Candado)
                {
                    File.AppendAllText(ruta, linea + Environment.NewLine, new UTF8Encoding(false));
                }
            }
            catch (Exception ex)
            {
                // La bitácora nunca debe de botar el servicio 
                System.Diagnostics.Trace.WriteLine("No se pudo escribir la bitácora: " + ex.Message);
            }
        }
    }
}