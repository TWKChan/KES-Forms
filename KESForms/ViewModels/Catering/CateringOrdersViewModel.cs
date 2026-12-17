using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models.Catering;
using System.ComponentModel;

namespace KESForms.ViewModels
{
    public class CateringOrdersViewModel
    {
        public List<OrderItemDate> Items { get; set; }
        [DisplayName("Start Date & Time")]
        public DateTime StartDateTime { get; set; }
        [DisplayName("End Date & Time")]
        public DateTime EndDateTime { get; set; }
    }
}