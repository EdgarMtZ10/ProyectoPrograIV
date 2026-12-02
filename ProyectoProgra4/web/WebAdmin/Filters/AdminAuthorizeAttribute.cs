
using System;
using System.Web;
using System.Web.Mvc;

namespace WebAdmin.Filters
{
    public class AdminAuthorizeAttribute : AuthorizeAttribute
    {
        protected override bool AuthorizeCore(
            HttpContextBase httpContext)
        {
            if (httpContext == null ||
                httpContext.Session == null)
            {
                return false;
            }

            string id = httpContext.Session["Id"] as string;
            string tipo = httpContext.Session["Tipo"] as string;

            return !string.IsNullOrWhiteSpace(id)
                && tipo == "1";
        }

        public override void OnAuthorization(
            AuthorizationContext filterContext)
        {
            if (filterContext == null)
            {
                throw new ArgumentNullException("filterContext");
            }

            // Permitir acciones marcadas con AllowAnonymous.
            bool permitirAnonimo =
                filterContext.ActionDescriptor
                    .IsDefined(typeof(AllowAnonymousAttribute), true)
                ||
                filterContext.ActionDescriptor.ControllerDescriptor
                    .IsDefined(typeof(AllowAnonymousAttribute), true);

            if (permitirAnonimo)
            {
                return;
            }

            // Ejecutar la validación de sesión administrativa.
            base.OnAuthorization(filterContext);
        }

        protected override void HandleUnauthorizedRequest(
            AuthorizationContext filterContext)
        {
            string urlActual =
                filterContext.HttpContext.Request.RawUrl;

            string urlLogin = new UrlHelper(
                filterContext.RequestContext)
                .Action(
                    "Index",
                    "Login",
                    new { returnUrl = urlActual }
                );

            filterContext.Result = new RedirectResult(urlLogin);
        }
    }
}
