using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KESForms.Models.Stationery
{
    public class StationeryAudit
    {
        public int Id { get; set; }
        public ServiceUser User { get; set; }
        public StationeryRequest Request { get; set; }
        public DateTime DateTime { get; set; }
        public string Action { get; set; }
        public string Description { get; set; }
    }
}