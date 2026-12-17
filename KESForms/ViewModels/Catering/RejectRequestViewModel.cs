using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models.Catering;
using System.ComponentModel;

namespace KESForms.ViewModels
{
    public class RejectRequestViewModel
    {
        public CateringRequest Request { get; set; }
        public List<RequestDate> RequestDates { get; set; }
        [DisplayName("Order Items")]
        public List<RequestItem> RequestItems { get; set; }
        public List<RequestNewItem> RequestNewItems { get; set; }
    }
}