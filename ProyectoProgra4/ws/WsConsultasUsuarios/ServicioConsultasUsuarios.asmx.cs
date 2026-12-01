
using System.Web.Services;

namespace WsConsultasUsuarios
{
    [WebService(Namespace = "http://novaonline.cr/")]
    [WebServiceBinding(ConformsTo = WsiProfiles.BasicProfile1_1)]
    public class ServicioConsultasUsuarios : WebService
    {
        private readonly Repositorio repositorio = new Repositorio();

        [WebMethod]
        public UsuarioDto[] ListarUsuarios(string filtro)
        {
            return repositorio.ListarUsuarios(filtro);
        }

        [WebMethod]
        public UsuarioDto ObtenerUsuario(string identificacion)
        {
            return repositorio.ObtenerUsuario(identificacion);
        }
    }
}
