using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models.Stationery;
using System.ComponentModel;

namespace KESForms.ViewModels.Stationery
{
    public class StationeryRequestRejectViewModel
    {
        public StationeryRequest Request { get; set; }
        [DisplayName("Request Items")]
        public List<FormItems> RequestItems { get; set; }
        public List<FormItems> NewItems { get; set; }
        public List<string> Roles { get; set; }
        [DisplayName("Rejection Reason")]
        public string RejectionReason { get; set; }
    }
}