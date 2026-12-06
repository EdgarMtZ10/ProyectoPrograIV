namespace WebCliente.Models
{
    // CLIENTE1: datos del pago. 
    public class PagoVista
    {
        public string NumeroTarjeta { get; set; }
        public string FechaVencimiento { get; set; }   // MM/AA
        public string CodigoVerificacion { get; set; }

        // Datos de facturación: solo en la primera compra 
        public bool PedirFacturacion { get; set; }
        public string Pais { get; set; }
        public string Telefono { get; set; }
        public string Direccion { get; set; }
    }
}