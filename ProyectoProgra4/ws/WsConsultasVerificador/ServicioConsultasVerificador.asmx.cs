using System.Web.Services;

namespace WsConsultasVerificador
{
    // Servicio SOAP de consultas de solo lectura sobre la base del verificador 
    [WebService(Namespace = "http://novaonline.cr/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    [System.ComponentModel.ToolboxItem(false)]
    public class ServicioConsultasVerificador : WebService
    {
        private readonly Repositorio repositorio = new Repositorio();

        [WebMethod]
        public string Ping()
        {
            return "WsConsultasVerificador activo";
        }

        // CLIENTE1: datos del cliente en MySQL 
        [WebMethod]
        public ClienteDto ObtenerCliente(string identificacion)
        {
            return repositorio.ObtenerCliente(identificacion);
        }

        // CLIENTE1: siguiente número de compra disponible
        [WebMethod]
        public string SiguienteNumeroCompra()
        {
            return repositorio.SiguienteNumeroCompra();
        }

        // CLIENTE4: pedidos del cliente, más recientes primero, paginados y filtrados
        [WebMethod]
        public PaginaPedidosDto ListarPedidos(string idCliente, string filtro, string pagina)
        {
            return repositorio.ListarPedidos(idCliente, filtro, pagina);
        }

        // CLIENTE4: encabezado y detalle de un pedido del cliente (null si no es suyo o no existe)
        [WebMethod]
        public PedidoDetalleDto ObtenerPedido(string idCliente, string numeroCompra)
        {
            return repositorio.ObtenerPedido(idCliente, numeroCompra);
        }
    }
}