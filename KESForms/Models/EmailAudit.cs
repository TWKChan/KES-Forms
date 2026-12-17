using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models
{
    public class EmailAudit
    {
        public int Id { get; set; }
        [DisplayName("Sent Date & Time")]
        public DateTime SubmissionDate { get; set; }
        [DisplayName("Sent By")]
        public ServiceUser SubmittedBy { get; set; }
        [DisplayName("To")]
        public string ToEmail { get; set; }
        public string ToName { get; set; }
        [DisplayName("From")]
        public string FromEmail { get; set; }
        public string FromName { get; set; }
        public string Subject { get; set; }
        public string Body { get; set; }
    }
}