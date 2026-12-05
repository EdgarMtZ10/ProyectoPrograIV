using System.Collections.Generic;

namespace WebCliente.Models
{
    // CLIENTE4: una línea del detalle con el nombre del producto 
    public class LineaPedidoVista
    {
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public string Cantidad { get; set; }
    }

    // CLIENTE4: encabezado ya formateado para la vista y sus líneas
    public class DetallePedidoVista
    {
        public string NumeroCompra { get; set; }
        public string Fecha { get; set; }
        public string Total { get; set; }
        public List<LineaPedidoVista> Lineas { get; set; }
    }
}