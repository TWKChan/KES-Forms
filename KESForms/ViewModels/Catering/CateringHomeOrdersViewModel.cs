using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models.Facilities;

namespace KESForms.ViewModels.Catering
{
    public class CateringHomeOrdersViewModel
    {
        public List<RequestTotalViewModel> Requests { get; set; }
        public List<FormRequestDate> Dates { get; set; }
    }
}