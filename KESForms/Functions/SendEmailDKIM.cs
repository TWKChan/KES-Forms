using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Net.Mail;
using MimeKit;
using MimeKit.Cryptography;

namespace KESForms.Functions
{
    public class SendEmailDKIM
    {
        public string style =
            "<style>" +
            "table {" +
            "  border: 1px solid #1C6EA4;" +
            "  background-color: #EEEEEE;" +
            "  width: 100%;" +
            "  text-align: left;" +
            "  border-collapse: collapse;" +
            "  table-layout: auto;" +
            "  cellspacing: 0px;" +
            "  cellpadding: 2px;" +
            "  max-width: 650px;" +
            "}" +
            "table td, table th {" +
            "  border: 1px solid #AAAAAA;" +
            "  padding: 5px;" +
            "}" +
            "table tbody td {" +
            "  font-size: 13px;" +
            "}" +
            "table thead {" +
            "  background: #002B49;" +
            "  border-bottom: 2px solid #444444;" +
            "}" +
            "table thead th {" +
            "  font-size: 15px;" +
            "  font-weight: bold;" +
            "  text-align: left;" +
            "  color: #FFFFFF;" +
            "  border-left: 2px solid #D0E4F5;" +
            "}" +
            "table thead th:first-child {" +
            "  border-left: none;" +
            "}" +
            "</style>";

        public Exception Send(MailMessage mailMessage)
        {
            if (mailMessage.IsBodyHtml)
            {
                var body = style;
                body += mailMessage.Body;
                mailMessage.Body = body;
            }
            MimeMessage message = MimeMessage.CreateFromMailMessage(mailMessage);

            string domain = "kesforms.co.uk";
            string selector = "jjb";
            string file = HttpContext.Current.Server.MapPath("~/App_Data/DKIM Private Key.pem");

            var headers = new HeaderId[] { HeaderId.From, HeaderId.Subject, HeaderId.Date };
            var signer = new DkimSigner(file, domain, selector, DkimSignatureAlgorithm.RsaSha256)
            {
                HeaderCanonicalizationAlgorithm = DkimCanonicalizationAlgorithm.Simple,
                BodyCanonicalizationAlgorithm = DkimCanonicalizationAlgorithm.Simple,
                AgentOrUserIdentifier = "@" + domain,
                QueryMethod = "dns/txt",
            };
            message.Prepare(EncodingConstraint.SevenBit);

            signer.Sign(message, headers);

            Exception error = new Exception();
            try
            {
                var host = System.Web.Configuration.WebConfigurationManager.AppSettings["MailHost"];
                using (var client = new MailKit.Net.Smtp.SmtpClient())
                {
                    if (host == "smtp.ionos.co.uk")
                    {
                        var password = System.Web.Configuration.WebConfigurationManager.AppSettings["MailPassword"];
                        client.Connect(host, 587, false);
                        client.Authenticate("kesforms@kesforms.co.uk", password);
                    }
                    else if (host == "smtp.office365.com")
                    {
                        client.Connect(host, 587,
                            MailKit.Security.SecureSocketOptions.StartTls);

                        // Microsoft 365 OAuth authentication will go here.
                        // Requires an Entra ID application registration.
                    }

                    else
                    {
                        client.Connect(host);
                    }
                    client.Send(message);
                    client.Disconnect(true);
                }
            }
            catch (Exception e)
            {
                error = e;
            }

            return error;
        }
    }
}