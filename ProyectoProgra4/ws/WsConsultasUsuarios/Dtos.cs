using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace WsConsultasUsuarios
{
    public class UsuarioDto
    {
        public string Identificacion { get; set; }
        public string Nombre { get; set; }
        public string PrimerApellido { get; set; }
        public string SegundoApellido { get; set; }
        public string Correo { get; set; }
        public string Usuario { get; set; }
        public string Estado { get; set; }
        public string Tipo { get; set; }
    }
}