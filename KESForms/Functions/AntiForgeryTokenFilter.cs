using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using System.Net.Mail;
using Microsoft.AspNet.Identity;
using System.Security.Principal;

namespace KESForms.Functions
{
    public class AntiForgeryTokenFilter : FilterAttribute, IExceptionFilter
    {
        public void OnException(ExceptionContext filterContext)
        {
            if (filterContext.HttpContext.Request.AppRelativeCurrentExecutionFilePath.Contains(@"/Account/ExternalLogin"))
            {
                var baseUrl = string.Format("{0}://{1}", filterContext.HttpContext.Request.Url.Scheme, filterContext.HttpContext.Request.Url.Authority);
                filterContext.Result = new RedirectResult(baseUrl + @"/Account/Login");
                filterContext.ExceptionHandled = true;
            }
            else if (filterContext.Exception.GetType() == typeof(HttpAntiForgeryException) && filterContext.HttpContext.Request.AppRelativeCurrentExecutionFilePath.Contains(@"/Account/Login"))
            {
                filterContext.Result = new RedirectResult(filterContext.HttpContext.Request.Url.AbsoluteUri);
                filterContext.ExceptionHandled = true;
            }
            else
            {
                Exception exc = filterContext.Exception;

                var user = filterContext.HttpContext.User;
                var username = "";
                if (user != null)
                {
                    username += user.Identity.GetUserName();
                }

                var to = new MailAddress("jjb@kes.hants.sch.uk", "JJB");
                var from = new MailAddress("kesforms@kesforms.co.uk", "KESForms Error Message");
                var message = new MailMessage(from, to)
                {
                    Subject = "KESForms Error Message"
                };
                message.Body = username + Environment.NewLine
                        + exc.Message + Environment.NewLine
                        + filterContext.HttpContext.Request.Url + Environment.NewLine
                        + filterContext.HttpContext.Request.ServerVariables["PATH_INFO"] + Environment.NewLine
                        + filterContext.HttpContext.Request.ServerVariables["PATH_TRANSLATED"] + Environment.NewLine
                        + Environment.NewLine
                        + exc.StackTrace + Environment.NewLine;
                var error = new SendEmailDKIM().Send(message);
            }
        }
    }
}