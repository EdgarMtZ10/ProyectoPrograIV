
using System.Web.Mvc;
using WebAdmin.Filters;

namespace WebAdmin
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            // Mantener el manejo de errores existente.
            filters.Add(new HandleErrorAttribute());

            // ADM1: exigir sesión administrativa en WebAdmin.
            filters.Add(new AdminAuthorizeAttribute());
        }
    }
}
