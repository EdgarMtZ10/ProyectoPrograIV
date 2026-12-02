
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace WebAdmin.Helpers
{
    public static class CifradoAes
    {
        // Configuración compatible con WsAutenticacion.
        private static readonly string Clave =
            "12345678901234567890123456789012";

        private static readonly string IV =
            "1234567890123456";

        // Cifrar texto
        public static string Cifrar(string textoPlano)
        {
            if (string.IsNullOrEmpty(textoPlano))
                return textoPlano;

            byte[] datos = Encoding.UTF8.GetBytes(textoPlano);

            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(Clave);
                aes.IV = Encoding.UTF8.GetBytes(IV);

                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(
                        ms,
                        aes.CreateEncryptor(),
                        CryptoStreamMode.Write))
                    {
                        cs.Write(datos, 0, datos.Length);
                        cs.FlushFinalBlock();
                    }

                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        // Descifrar texto
        public static string Descifrar(string textoCifrado)
        {
            if (string.IsNullOrEmpty(textoCifrado))
                return textoCifrado;

            byte[] datos = Convert.FromBase64String(textoCifrado);

            using (Aes aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(Clave);
                aes.IV = Encoding.UTF8.GetBytes(IV);

                using (MemoryStream ms = new MemoryStream(datos))
                using (CryptoStream cs = new CryptoStream(
                    ms,
                    aes.CreateDecryptor(),
                    CryptoStreamMode.Read))
                using (StreamReader lector = new StreamReader(cs, Encoding.UTF8))
                {
                    return lector.ReadToEnd();
                }
            }
        }
    }
}
