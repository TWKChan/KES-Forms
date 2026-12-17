using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models.Catering;
using System.ComponentModel;

namespace KESForms.ViewModels
{
    public class RequestAuditViewModel
    {
        public CateringRequest Request { get; set; }
        public List<RequestItem> RequestItems { get; set; }
        public List<RequestNewItem> RequestNewItems { get; set; }
        public List<RequestDate> RequestDates { get; set; }
        [DisplayName("Audit Entries")]
        public List<AuditRequest> RequestAudits { get; set; }
    }
}