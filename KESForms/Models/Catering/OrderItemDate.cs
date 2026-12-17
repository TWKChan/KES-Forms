using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.ComponentModel;

namespace KESForms.Models.Catering
{
    public class OrderItemDate
    {
        public RequestItem RequestItem { get; set; }
        [DisplayName("Event Date")]
        public DateTime RequestDate { get; set; }
    }
}