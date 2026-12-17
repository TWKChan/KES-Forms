using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using System.IO;
using Microsoft.AspNet.Identity;
using System.Net;
using System.Net.Mail;
using System.Web.Http;
using KESForms.App_Start;
using System.Net.Http.Formatting;
using System.Net.Http.Headers;
using KESForms.Functions;
using KESForms.Controllers;

namespace KESForms
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            GlobalConfiguration.Configuration.Formatters.XmlFormatter.MediaTypeMappings.Add(new QueryStringMapping("type", "xml", new MediaTypeHeaderValue("application/xml")));
            GlobalConfiguration.Configuration.Filters.Add(new LogExceptionFilterAttribute());

            GlobalConfiguration.Configure(WebApiConfig.Register);
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
        }

        void Application_Error(object sender, EventArgs e)
        {
            if (Request.AppRelativeCurrentExecutionFilePath == @"/Account/ExternalLogin" | Request.ServerVariables["PATH_INFO"] == "/Account/ExternalLogin")
            {
                Response.Clear();
                Server.ClearError();
                var routeData = new RouteData();
                routeData.Values["controller"] = "Account";
                routeData.Values["action"] = "Login";
                Response.StatusCode = 500;

                IController controller = new AccountController();
                var rc = new RequestContext(new HttpContextWrapper(Context), routeData);
                controller.Execute(rc);
            }
            else
            {
                Exception exc = Server.GetLastError();

                var user = User;
                var username = "";
                if (user != null)
                {
                    username += user.Identity.GetUserName();
                }

                var to = new MailAddress("twkchan@kes.school", "twkchan");
                var from = new MailAddress("kesforms@kesforms.co.uk", "KESForms Error Message");
                var message = new MailMessage(from, to)
                {
                    Subject = "KESForms Error Message"
                };
                message.Body = username + Environment.NewLine
                        + exc.Message + Environment.NewLine
                        + Request.Url + Environment.NewLine
                        + Request.ServerVariables["PATH_INFO"] + Environment.NewLine
                        + Request.ServerVariables["PATH_TRANSLATED"] + Environment.NewLine
                        + Environment.NewLine
                        + exc.StackTrace + Environment.NewLine;
                // 20261215 Disable for checking
                //var error = new SendEmailDKIM().Send(message);
            }
        }
    }
}
