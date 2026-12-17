using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.ViewModels.Catering
{
    public class CateringOrdersFinanceViewModel
    {
        public List<RequestTotalViewModel> Requests { get; set; }
        [DisplayName("Start Date & Time")]
        public DateTime StartDateTime { get; set; }
        [DisplayName("End Date & Time")]
        public DateTime EndDateTime { get; set; }
    }
}