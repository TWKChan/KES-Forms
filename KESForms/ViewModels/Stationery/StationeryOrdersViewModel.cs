using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using KESForms.Models.Stationery;
using System.ComponentModel;

namespace KESForms.ViewModels.Stationery
{
    public class StationeryOrdersViewModel
    {
        public List<OrderItemDate> Items { get; set; }
        [DisplayName("Earliest Order Date & Time")]
        public DateTime StartDateTime { get; set; }
        [DisplayName("Latest Order Date & Time")]
        public DateTime EndDateTime { get; set; }
    }
}