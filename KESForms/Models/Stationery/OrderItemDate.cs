using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KESForms.Models.Stationery
{
    public class OrderItemDate
    {
        public StationeryRequestItem RequestItem { get; set; }
        public DateTime RequestDate { get; set; }
    }
}