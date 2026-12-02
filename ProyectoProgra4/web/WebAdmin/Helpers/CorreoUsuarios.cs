
using System;
using System.Configuration;
using System.Net;
using System.Net.Mail;

namespace WebAdmin.Helpers
{
    public static class CorreoUsuarios
    {
        public static void EnviarContrasena(
            string destinatario,
            string usuario,
            string contrasena)
        {

            string host = ConfigurationManager.AppSettings["SmtpHost"];
            string puerto = ConfigurationManager.AppSettings["SmtpPort"];

            // Credenciales privadas: no se guardan en Web.config.

            string remitente = Environment.GetEnvironmentVariable(
                "NOVA_SMTP_USUARIO",
                EnvironmentVariableTarget.User
            );

            string clave = Environment.GetEnvironmentVariable(
                "NOVA_SMTP_CLAVE",
                EnvironmentVariableTarget.User
            );



            if (string.IsNullOrWhiteSpace(host) ||
                string.IsNullOrWhiteSpace(puerto) ||
                string.IsNullOrWhiteSpace(remitente) ||
                string.IsNullOrWhiteSpace(clave))
            {
                throw new InvalidOperationException(
                    "La configuración SMTP está incompleta.");
            }

            using (var mensaje = new MailMessage())
            {
                mensaje.From = new MailAddress(remitente);
                mensaje.To.Add(destinatario);
                mensaje.Subject = "Nova Online - Acceso de usuario";
                mensaje.Body =
                    "Se ha creado su usuario en Nova Online." +
                    Environment.NewLine +
                    "Usuario: " + usuario +
                    Environment.NewLine +
                    "Contraseña temporal: " + contrasena +
                    Environment.NewLine +
                    "Cambie su contraseña cuando tenga la opción disponible.";

                using (var smtp = new SmtpClient(host, int.Parse(puerto)))
                {
                    smtp.Credentials =
                        new NetworkCredential(remitente, clave);

                    smtp.EnableSsl = true;
                    smtp.Send(mensaje);
                }
            }
        }
    }
}
