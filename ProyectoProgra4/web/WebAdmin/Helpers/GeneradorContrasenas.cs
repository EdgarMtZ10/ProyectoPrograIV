
using System;
using System.Linq;
using System.Security.Cryptography;

namespace WebAdmin.Helpers
{
    public static class GeneradorContrasenas
    {
        private const string Mayusculas = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const string Minusculas = "abcdefghijklmnopqrstuvwxyz";
        private const string Numeros = "0123456789";
        private const string Simbolos = "!@#$%&?";

        public static string Generar()
        {
            const int longitud = 14;

            string todos = Mayusculas + Minusculas + Numeros + Simbolos;

            char[] caracteres = new char[longitud];

            using (var rng = new RNGCryptoServiceProvider())
            {
                caracteres[0] = Mayusculas[NumeroSeguro(rng, Mayusculas.Length)];
                caracteres[1] = Minusculas[NumeroSeguro(rng, Minusculas.Length)];
                caracteres[2] = Numeros[NumeroSeguro(rng, Numeros.Length)];
                caracteres[3] = Simbolos[NumeroSeguro(rng, Simbolos.Length)];

                for (int i = 4; i < longitud; i++)
                {
                    caracteres[i] = todos[NumeroSeguro(rng, todos.Length)];
                }

                for (int i = caracteres.Length - 1; i > 0; i--)
                {
                    int j = NumeroSeguro(rng, i + 1);

                    char temporal = caracteres[i];
                    caracteres[i] = caracteres[j];
                    caracteres[j] = temporal;
                }
            }

            return new string(caracteres);
        }

        private static int NumeroSeguro(RandomNumberGenerator rng, int limite)
        {
            byte[] datos = new byte[4];
            uint rango = (uint)limite;
            ulong espacio = (ulong)uint.MaxValue + 1;
            ulong maximo = espacio - (espacio % rango);

            uint numero;

            do
            {
                rng.GetBytes(datos);
                numero = BitConverter.ToUInt32(datos, 0);
            }
            while ((ulong)numero >= maximo);

            return (int)(numero % rango);
        }
    }
}
