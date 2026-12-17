using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Http.Filters;
using System.Net.Mail;

namespace KESForms.Functions
{
    public class LogExceptionFilterAttribute : ExceptionFilterAttribute
    {
        public override void OnException(HttpActionExecutedContext context)
        {
            ErrorLogService.LogError(context.Exception);
        }
    }

    public static class ErrorLogService
    {
        public static void LogError(Exception exc)
        {
            var to = new MailAddress("jjb@kes.hants.sch.uk", "JJB");
            var from = new MailAddress("kesforms@kesforms.co.uk", "KESForms Error Message");
            var message = new MailMessage(from, to)
            {
                Subject = "KESForms Error Message"
            };
            message.Body = exc.Message + Environment.NewLine
                    + Environment.NewLine
                    + exc.StackTrace + Environment.NewLine;
            var error = new SendEmailDKIM().Send(message);
        }
    }
}