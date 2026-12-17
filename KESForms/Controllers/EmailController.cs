using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KESForms.Models;
using System.Data.Entity;
using System.Net.Mail;
using System.IO;
using KESForms.Functions;
using Microsoft.AspNet.Identity;

namespace KESForms.Controllers
{
    [UserRolesAuthorisation("Admin")]
    public class EmailController : Controller
    {
        private ApplicationDbContext _context;

        public EmailController()
        {
            _context = new ApplicationDbContext();
        }

        protected override void Dispose(bool disposing)
        {
            _context.Dispose();
        }

        // GET: Email
        public ActionResult Index(int? sent)
        {
            var emails = _context.EmailAudits
                .Include(e => e.SubmittedBy)
                .OrderByDescending(e => e.SubmissionDate)
                .ToList();
            if(sent != null)
            {
                ViewBag.Sent = "Sent";
            }
            return View(emails);
        }

        public ActionResult ResendYourself(int id)
        {
            var username = User.Identity.GetUserName();
            var user = _context.ServiceUsers.Single(u => u.Email == username);
            var email = _context.EmailAudits
                .Single(e => e.Id == id);
            var emailCCs = _context.EmailCCAudits
                .Include(c => c.Email)
                .Where(c => c.Email.Id == id)
                .ToList();
            var emailAttachments = _context.EmailAttachmentAudits
                .Include(a => a.Email)
                .Where(a => a.Email.Id == id)
                .ToList();
            var to = new MailAddress(user.Email, user.FullName);
            var from = new MailAddress(email.FromEmail, email.FromName);
            var message = new MailMessage(from, to)
            {
                Subject = email.Subject,
                IsBodyHtml = true
            };
            var preBody = "To: " + email.ToEmail + " (" + email.ToName + ")<br />";
            if(emailCCs.Count() > 0)
            {
                preBody += "CC: ";
            }
            foreach(var address in emailCCs)
            {
                preBody += address.CCEmail + " (" + address.CCName + "), ";
            }
            if (emailCCs.Count() > 0)
            {
                message.Body = preBody.Remove(preBody.Length - 2, 2) + "<br /><br />" + email.Body;
            }
            else
            {
                message.Body = preBody + "<br />" + email.Body;
            }
            foreach (var attachment in emailAttachments)
            {
                if(attachment.ContentID != null)
                {
                    var attach = new Attachment(attachment.Attachment);
                    var body = message.Body.Replace(attachment.ContentID, attach.ContentId);
                    message.Body = body;
                    message.Attachments.Add(attach);
                }
                else
                {
                    var attach = new Attachment(new MemoryStream(attachment.BuildFile), attachment.FileName, "application/pdf");
                    message.Attachments.Add(attach);
                }
            }
            Exception error = new Exception();
            try
            {
                error = new SendEmailDKIM().Send(message);
            }
            catch (Exception e)
            {
                error = e;
            }
            if (error.Message != "Exception of type 'System.Exception' was thrown.")
            {
                throw error;
            }
            return RedirectToAction("Index", new { sent = 0 });
        }

        public ActionResult Resend(int id)
        {
            var email = _context.EmailAudits
                .Single(e => e.Id == id);
            var emailCCs = _context.EmailCCAudits
                .Include(c => c.Email)
                .Where(c => c.Email.Id == id)
                .ToList();
            var emailAttachments = _context.EmailAttachmentAudits
                .Include(a => a.Email)
                .Where(a => a.Email.Id == id)
                .ToList();
            var to = new MailAddress(email.ToEmail, email.ToName);
            var from = new MailAddress(email.FromEmail, email.FromName);
            var message = new MailMessage(from, to)
            {
                Subject = email.Subject,
                IsBodyHtml = true,
                Body = email.Body
            };
            foreach (var address in emailCCs)
            {
                var cc = new MailAddress(address.CCEmail, address.CCName);
                message.CC.Add(cc);
            }
            foreach (var attachment in emailAttachments)
            {
                if (attachment.ContentID != null)
                {
                    var attach = new Attachment(attachment.Attachment);
                    var body = message.Body.Replace(attachment.ContentID, attach.ContentId);
                    message.Body = body;
                    message.Attachments.Add(attach);
                }
                else
                {
                    var attach = new Attachment(new MemoryStream(attachment.BuildFile), attachment.FileName, "application/pdf");
                    message.Attachments.Add(attach);
                }
            }
            Exception error = new Exception();
            try
            {
                error = new SendEmailDKIM().Send(message);
            }
            catch (Exception e)
            {
                error = e;
            }
            if (error.Message != "Exception of type 'System.Exception' was thrown.")
            {
                throw error;
            }
            return RedirectToAction("Index", new { sent = 0 });
        }

    }
}