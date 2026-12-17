using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models;

namespace KESForms.Models.Catering
{
    public class AuditRequest
    {
        public int Id { get; set; }
        public ServiceUser User { get; set; }
        public CateringRequest Request { get; set; }
        public DateTime DateTime { get; set; }
        public string Action { get; set; }
        public string Description { get; set; }
    }
}