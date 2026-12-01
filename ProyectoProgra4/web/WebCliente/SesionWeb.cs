using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.SessionState;

namespace WebCliente
{
    // Una línea del carrito de compras
    [Serializable]
    public class LineaCarrito
    {
        public string NoProducto { get; set; }
        public string Nombre { get; set; }
        public decimal Precio { get; set; }
        public int Cantidad { get; set; }

        public decimal Subtotal
        {
            get { return Precio * Cantidad; }
        }
    }

    // Acceso a la sesión del sitio del cliente 
    
    public static class SesionWeb
    {
        // Tipo de usuario cliente, fijo en el código 
        public const string TipoCliente = "2";

        private const string ClaveId = "Id";
        private const string ClaveUsuario = "Usuario";
        private const string ClaveCorreo = "Correo";
        private const string ClaveTipo = "Tipo";
        private const string ClaveCarrito = "Carrito";

        private static HttpSessionState Sesion
        {
            get { return HttpContext.Current.Session; }
        }

        // ---------- Usuario validado ----------

        // Identificación del cliente (la que devuelve Autenticar)
        public static string Id
        {
            get { return Sesion[ClaveId] as string; }
        }

        // Nombre de usuario con el que ingresó 
        public static string Usuario
        {
            get { return Sesion[ClaveUsuario] as string; }
        }

        public static string Correo
        {
            get { return Sesion[ClaveCorreo] as string; }
        }

        public static string Tipo
        {
            get { return Sesion[ClaveTipo] as string; }
        }

        // Hay un cliente validado en la sesión
        public static bool HayCliente
        {
            get { return !string.IsNullOrEmpty(Id) && Tipo == TipoCliente; }
        }

        // Se llama cuando el login fue exitoso. El carrito que ya tenía se conserva.
        public static void Iniciar(string id, string usuario, string correo, string tipo)
        {
            Sesion[ClaveId] = (id ?? "").Trim();
            Sesion[ClaveUsuario] = (usuario ?? "").Trim();
            Sesion[ClaveCorreo] = (correo ?? "").Trim();
            Sesion[ClaveTipo] = (tipo ?? "").Trim();
        }

        // Salir: borra todo
        public static void Cerrar()
        {
            Sesion.Clear();
            Sesion.Abandon();
        }

        // ---------- Carrito ----------

        public static List<LineaCarrito> Carrito
        {
            get
            {
                var carrito = Sesion[ClaveCarrito] as List<LineaCarrito>;
                if (carrito == null)
                {
                    carrito = new List<LineaCarrito>();
                    Sesion[ClaveCarrito] = carrito;
                }
                return carrito;
            }
        }

        public static int CantidadArticulos
        {
            get { return Carrito.Sum(l => l.Cantidad); }
        }

        public static decimal TotalCarrito
        {
            get { return Carrito.Sum(l => l.Subtotal); }
        }

        // Si el producto ya está en el carrito, suma la cantidad; si no, agrega la línea
        public static void AgregarAlCarrito(string noProducto, string nombre, decimal precio, int cantidad)
        {
            if (string.IsNullOrWhiteSpace(noProducto) || cantidad <= 0) return;

            LineaCarrito linea = BuscarLinea(noProducto);
            if (linea != null)
            {
                linea.Cantidad += cantidad;
                linea.Precio = precio;
                linea.Nombre = nombre;
            }
            else
            {
                Carrito.Add(new LineaCarrito
                {
                    NoProducto = noProducto.Trim(),
                    Nombre = nombre,
                    Precio = precio,
                    Cantidad = cantidad
                });
            }
        }

        // Cambia la cantidad de una línea con 0 o menos la quita
        public static void CambiarCantidad(string noProducto, int cantidad)
        {
            LineaCarrito linea = BuscarLinea(noProducto);
            if (linea == null) return;

            if (cantidad <= 0) Carrito.Remove(linea);
            else linea.Cantidad = cantidad;
        }

        public static void QuitarDelCarrito(string noProducto)
        {
            LineaCarrito linea = BuscarLinea(noProducto);
            if (linea != null) Carrito.Remove(linea);
        }

        public static void VaciarCarrito()
        {
            Sesion.Remove(ClaveCarrito);
        }

        public static LineaCarrito BuscarLinea(string noProducto)
        {
            string codigo = (noProducto ?? "").Trim();
            return Carrito.FirstOrDefault(l => l.NoProducto == codigo);
        }
    }
}