namespace WsConsultasVerificador
{
    // Todos los campos van como string, igual que en WsConsultasAlmacen

    // Cliente registrado en MySQL (tabla CLIENTE)
    public class ClienteDto
    {
        public string Identificacion { get; set; }
        public string SiglasPais { get; set; }
        public string Nombre { get; set; }
        public string PrimerApellido { get; set; }
        public string SegundoApellido { get; set; }
        public string Correo { get; set; }
        public string Telefono { get; set; }
        public string Direccion { get; set; }
    }

    // Una fila de la lista de pedidos (CLIENTE4)
    public class PedidoDto
    {
        public string NumeroCompra { get; set; }
        public string FechaCompra { get; set; }   // formato yyyyMMdd
        public string TotalCompra { get; set; }   // 0.00
    }

    // Una página de pedidos con los datos para la pagina 
    public class PaginaPedidosDto
    {
        public PedidoDto[] Pedidos { get; set; }
        public string Pagina { get; set; }
        public string TotalPaginas { get; set; }
        public string TotalRegistros { get; set; }
    }

    // Una línea del detalle: el nombre del producto lo pone WebCliente con WsConsultasAlmacen
    public class LineaPedidoDto
    {
        public string Codigo { get; set; }
        public string Cantidad { get; set; }
    }

    // Encabezado y líneas de un pedido (CLIENTE4 detalle)
    public class PedidoDetalleDto
    {
        public string NumeroCompra { get; set; }
        public string FechaCompra { get; set; }
        public string TotalCompra { get; set; }
        public LineaPedidoDto[] Lineas { get; set; }
    }
}