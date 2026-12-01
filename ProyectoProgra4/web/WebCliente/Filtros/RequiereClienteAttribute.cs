using System;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace WebCliente
{
    // Carrito y Pedidos exigen sesión de cliente.
    // Sin sesión redirige a Login con returnUrl
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class RequiereClienteAttribute : AuthorizeAttribute
    {
        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            return SesionWeb.HayCliente;
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            HttpRequestBase request = filterContext.HttpContext.Request;

         
            string returnUrl = string.Equals(request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase)
                ? request.RawUrl
                : null;

            filterContext.Result = new RedirectToRouteResult(new RouteValueDictionary
            {
                { "controller", "Login" },
                { "action", "Index" },
                { "returnUrl", returnUrl }
            });
        }
    }
}