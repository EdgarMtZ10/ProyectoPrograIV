
using System.Web;

namespace WebAdmin.Helpers
{
    public static class SesionWeb
    {
        public static string Id
        {
            get { return HttpContext.Current.Session["Id"] as string; }
            set { HttpContext.Current.Session["Id"] = value; }
        }

        public static string Usuario
        {
            get { return HttpContext.Current.Session["Usuario"] as string; }
            set { HttpContext.Current.Session["Usuario"] = value; }
        }

        public static string Correo
        {
            get { return HttpContext.Current.Session["Correo"] as string; }
            set { HttpContext.Current.Session["Correo"] = value; }
        }

        public static string Tipo
        {
            get { return HttpContext.Current.Session["Tipo"] as string; }
            set { HttpContext.Current.Session["Tipo"] = value; }
        }

        public static bool EsAdministrador
        {
            get
            {
                return !string.IsNullOrEmpty(Id)
                    && Tipo == "1";
            }
        }

        public static void CerrarSesion()
        {
            HttpContext.Current.Session.Clear();
            HttpContext.Current.Session.Abandon();
        }
    }
}
