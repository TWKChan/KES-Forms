using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KESForms.Models
{
    public class EmailCCAudit
    {
        public int Id { get; set; }
        public string CCEmail { get; set; }
        public string CCName { get; set; }
        public EmailAudit Email { get; set; }
    }
}